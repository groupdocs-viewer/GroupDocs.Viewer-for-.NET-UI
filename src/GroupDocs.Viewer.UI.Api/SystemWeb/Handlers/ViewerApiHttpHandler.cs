using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Configuration;
using GroupDocs.Viewer.UI.Api.Endpoints;
using GroupDocs.Viewer.UI.Api.Infrastructure;
using GroupDocs.Viewer.UI.Api.Models;
using GroupDocs.Viewer.UI.Api.Services;
using GroupDocs.Viewer.UI.Api.Utils;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Core.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GroupDocs.Viewer.UI.Api.Handlers
{
    /// <summary>
    /// Answers the requests to one method of the viewer's API in ASP.NET (System.Web) apps,
    /// with the responses that <c>ViewerController</c> gives in ASP.NET Core apps.
    /// </summary>
    internal sealed class ViewerApiHttpHandler : HttpTaskAsyncHandler
    {
        // NOTE: the options ASP.NET Core MVC reads and writes JSON with
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private static readonly byte[] Utf8Bom = { 0xEF, 0xBB, 0xBF };

        private readonly ViewerApiEndpoint _endpoint;
        private readonly string _apiMethod;

        /// <param name="endpoint">What the handlers of the API share.</param>
        /// <param name="apiMethod">The API method, in lower case, e.g. "view-data".</param>
        public ViewerApiHttpHandler(ViewerApiEndpoint endpoint, string apiMethod)
        {
            _endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
            _apiMethod = apiMethod ?? throw new ArgumentNullException(nameof(apiMethod));
        }

        public override bool IsReusable => false;

        public override Task ProcessRequestAsync(HttpContext context) =>
            ProcessRequestAsync(new HttpContextWrapper(context));

        internal async Task ProcessRequestAsync(HttpContextBase context)
        {
            // NOTE: ApiUrlBuilder reads the request from here, also after an await that leaves the request's
            // synchronization context, where HttpContext.Current is null
            AsyncHttpContext.Current = context;

            var request = context.Request;
            var response = context.Response;
            var cancellationToken = GetClientDisconnectedToken(response);

            try
            {
                if (!_endpoint.Authorization.Authorize(context))
                    return;

                var httpMethod = ViewerApiRoute.GetHttpMethod(_apiMethod);
                if (!string.Equals(request.HttpMethod, httpMethod, StringComparison.OrdinalIgnoreCase))
                {
                    WriteEmptyResponse(response, 405);
                    response.AppendHeader("Allow", httpMethod);
                    return;
                }

                // NOTE: ASP.NET Core MVC answers 415, before the action and its filters run, when a JSON body isn't JSON
                // or is in another charset than UTF-8 and UTF-16
                if (httpMethod == "POST" && _apiMethod != ApiNames.API_METHOD_UPLOAD_FILE
                    && (!IsJsonContentType(request.ContentType) || GetJsonEncoding(request.ContentType) == null))
                {
                    WriteEmptyResponse(response, 415);
                    return;
                }

                // NOTE: a scope for every request, like ASP.NET Core has, which disposes the viewer it creates
                using (var scope = _endpoint.Services.CreateScope())
                {
                    var services = scope.ServiceProvider;
                    var config = services.GetRequiredService<IOptions<Config>>().Value;

                    var result = await InvokeAsync(CreateService(services, config, context), context, cancellationToken);

                    WriteResult(response, result, httpMethod == "GET" ? config.ResponseCacheDurationSeconds : 0);
                }
            }
            // NOTE: like HandleClientDisconnectAttribute in ASP.NET Core apps: reading the body of a request that the
            // client gave up on fails with an HttpException, which is no error of the app
            catch (Exception ex) when ((ex is OperationCanceledException || ex is HttpException)
                && cancellationToken.IsCancellationRequested)
            {
                _endpoint.Logger.LogInformation(
                    "Request {Method} {Path} was cancelled by the client.", request.HttpMethod, request.Path);

                WriteEmptyResponse(response, 499);
            }
        }

        private ViewerApiService CreateService(IServiceProvider services, Config config, HttpContextBase context) =>
            new ViewerApiService(
                services.GetRequiredService<IViewer>(),
                services.GetRequiredService<IFileStorage>(),
                services.GetRequiredService<IFileNameResolver>(),
                services.GetRequiredService<ISearchTermResolver>(),
                services.GetRequiredService<IErrorMessageProvider>(),
                config,
                services.GetRequiredService<IApiUrlBuilder>(),
                UrlFileDownloader.Default,
                apiMethod => new ErrorContext(apiMethod, context),
                _endpoint.Logger);

        private Task<ViewerApiResult> InvokeAsync(ViewerApiService service, HttpContextBase context,
            CancellationToken cancellationToken)
        {
            var request = context.Request;

            switch (_apiMethod)
            {
                case ApiNames.API_METHOD_LIST_DIR:
                    return service.ListDirAsync(ReadJsonBody<ListDirRequest>(request), cancellationToken);
                case ApiNames.API_METHOD_UPLOAD_FILE:
                    // NOTE: the service reads the form, so it logs and answers an error such as a too large request
                    return service.UploadFileAsync(_ => Task.FromResult(ReadUploadFileInput(context)), cancellationToken);
                case ApiNames.API_METHOD_VIEW_DATA:
                    return service.ViewDataAsync(ReadJsonBody<ViewDataRequest>(request), cancellationToken);
                case ApiNames.API_METHOD_CREATE_PAGES:
                    return service.CreatePagesAsync(ReadJsonBody<CreatePagesRequest>(request), cancellationToken);
                case ApiNames.API_METHOD_CREATE_PDF:
                    return service.CreatePdfAsync(ReadJsonBody<CreatePdfRequest>(request), cancellationToken);
                case ApiNames.API_METHOD_GET_PAGE:
                    return service.GetPageAsync(new GetPageRequest
                    {
                        File = GetQueryValue(request, "file"),
                        Page = GetQueryNumber(request, "page")
                    }, cancellationToken);
                case ApiNames.API_METHOD_GET_THUMB:
                    return service.GetThumbAsync(new GetThumbRequest
                    {
                        File = GetQueryValue(request, "file"),
                        Page = GetQueryNumber(request, "page")
                    }, cancellationToken);
                case ApiNames.API_METHOD_GET_PDF:
                    return service.GetPdfAsync(new GetPdfRequest
                    {
                        File = GetQueryValue(request, "file")
                    }, cancellationToken);
                case ApiNames.API_METHOD_GET_RESOURCE:
                    return service.GetResourceAsync(new GetResourceRequest
                    {
                        File = GetQueryValue(request, "file"),
                        Page = GetQueryNumber(request, "page"),
                        Resource = GetQueryValue(request, "resource")
                    }, cancellationToken);
                default:
                    throw new InvalidOperationException($"The viewer's API has no method '{_apiMethod}'.");
            }
        }

        // NOTE: like ASP.NET Core MVC, a body that is empty or isn't valid JSON gives null, which the service
        // answers with 400. A charset other than UTF-8 and UTF-16 is answered 415 before.
        private static T ReadJsonBody<T>(HttpRequestBase request) where T : class
        {
            var encoding = GetJsonEncoding(request.ContentType);
            if (encoding == null)
                return null;

            var body = ReadAllBytes(request.InputStream);
            if (body.Length == 0)
                return null;

            try
            {
                if (encoding.CodePage != Encoding.UTF8.CodePage)
                    return JsonSerializer.Deserialize<T>(encoding.GetString(body).TrimStart('\uFEFF'), JsonOptions);

                var json = new ReadOnlySpan<byte>(body);
                return json.StartsWith(Utf8Bom)
                    ? JsonSerializer.Deserialize<T>(json.Slice(Utf8Bom.Length), JsonOptions)
                    : JsonSerializer.Deserialize<T>(json, JsonOptions);
            }
            catch (Exception ex) when (ex is JsonException || ex is FormatException || ex is OverflowException)
            {
                return null;
            }
        }

        private static UploadFileInput ReadUploadFileInput(HttpContextBase context)
        {
            var request = context.Request;

            // NOTE: the error ASP.NET Core gives when the request has no form
            if (!IsFormContentType(request.ContentType))
                throw new InvalidOperationException($"Incorrect Content-Type: {request.ContentType}");

            // NOTE: unvalidated, so that request validation doesn't refuse a file name such as "a&#1.docx"
            var form = request.Unvalidated.Form;
            var files = request.Unvalidated.Files;
            bool.TryParse(form["rewrite"], out var rewrite);

            return new UploadFileInput
            {
                Url = form["url"] ?? string.Empty,
                Rewrite = rewrite,
                MaxFileSize = GetMaxRequestLength(context),
                ReadFileAsync = _ =>
                {
                    // NOTE: First() for the error ASP.NET Core gives when there is no file. A file input left empty
                    // sends a file without a name, which ASP.NET Core reads as a form field.
                    var file = Enumerable.Range(0, files.Count)
                        .Select(index => files[index])
                        .Where(postedFile => !string.IsNullOrEmpty(postedFile?.FileName))
                        .First();

                    return Task.FromResult((file.FileName, ReadAllBytes(file.InputStream)));
                }
            };
        }

        // NOTE: maxRequestLength is in kilobytes. A file uploaded by URL can't be larger than a file uploaded directly.
        private static long? GetMaxRequestLength(HttpContextBase context) =>
            context.GetSection("system.web/httpRuntime") is HttpRuntimeSection section
                ? section.MaxRequestLength * 1024L
                : (long?)null;

        // NOTE: like the model binding of ASP.NET Core: the first value, and 0 for a number that isn't one
        private static string GetQueryValue(HttpRequestBase request, string name) =>
            request.Unvalidated.QueryString.GetValues(name)?.FirstOrDefault();

        private static int GetQueryNumber(HttpRequestBase request, string name) =>
            int.TryParse(GetQueryValue(request, name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? value
                : 0;

        private static void WriteResult(HttpResponseBase response, ViewerApiResult result, int cacheDurationSeconds)
        {
            response.StatusCode = result.StatusCode;

            // NOTE: otherwise IIS replaces an error, e.g. the 403 that the UI asks for a password on, with its own page
            if (result.StatusCode >= 400)
                response.TrySkipIisCustomErrors = true;

            SetCacheHeaders(response, cacheDurationSeconds);

            switch (result.Kind)
            {
                case ViewerApiResultKind.Json:
                    var value = result.Value;
                    WriteBody(response, "application/json", "utf-8",
                        JsonSerializer.SerializeToUtf8Bytes(value, value?.GetType() ?? typeof(object), JsonOptions));
                    break;
                case ViewerApiResultKind.Text:
                    WriteBody(response, "text/plain", "utf-8", Encoding.UTF8.GetBytes(result.Value as string ?? string.Empty));
                    break;
                default:
                    if (result.FileDownloadName != null)
                        response.AppendHeader("Content-Disposition", ContentDispositionHeader.Attachment(result.FileDownloadName));

                    WriteBody(response, result.ContentType, null, result.FileContents);
                    break;
            }
        }

        // NOTE: what ASP.NET Core sends: no caching, or Cache-Control: public, max-age=N for the GET methods when
        // ResponseCacheDurationSeconds is set, errors included. Pragma: no-cache stays in both cases.
        private static void SetCacheHeaders(HttpResponseBase response, int cacheDurationSeconds)
        {
            var cache = response.Cache;

            if (cacheDurationSeconds > 0)
            {
                cache.SetCacheability(HttpCacheability.Public);
                cache.SetMaxAge(TimeSpan.FromSeconds(cacheDurationSeconds));
                cache.SetOmitVaryStar(true);
                response.AppendHeader("Pragma", "no-cache");
            }
            else
            {
                // NOTE: Cache-Control: no-cache, no-store and Pragma: no-cache
                cache.SetCacheability(HttpCacheability.NoCache);
                cache.SetNoStore();
            }
        }

        private static void WriteBody(HttpResponseBase response, string contentType, string charset, byte[] body)
        {
            response.ContentType = contentType;
            if (charset != null)
                response.Charset = charset;

            response.OutputStream.Write(body, 0, body.Length);
        }

        private static void WriteEmptyResponse(HttpResponseBase response, int statusCode)
        {
            response.StatusCode = statusCode;
            // NOTE: no Content-Type without a body, like ASP.NET Core
            response.ContentType = null;
            response.TrySkipIisCustomErrors = true;
        }

        private static CancellationToken GetClientDisconnectedToken(HttpResponseBase response)
        {
            try
            {
                return response.ClientDisconnectedToken;
            }
            catch (PlatformNotSupportedException)
            {
                // NOTE: before IIS 7.5 and in the classic pipeline
                return CancellationToken.None;
            }
        }

        private static byte[] ReadAllBytes(Stream stream)
        {
            if (stream.CanSeek)
                stream.Position = 0;

            using (var buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                return buffer.ToArray();
            }
        }

        private static string GetMediaType(string contentType)
        {
            if (string.IsNullOrEmpty(contentType))
                return string.Empty;

            var separator = contentType.IndexOf(';');
            var mediaType = separator < 0 ? contentType : contentType.Substring(0, separator);

            return mediaType.Trim().ToLowerInvariant();
        }

        // NOTE: the media types ASP.NET Core MVC reads JSON from
        private static bool IsJsonContentType(string contentType)
        {
            var mediaType = GetMediaType(contentType);

            return mediaType == "application/json" || mediaType == "text/json"
                || (mediaType.StartsWith("application/", StringComparison.Ordinal)
                    && mediaType.EndsWith("+json", StringComparison.Ordinal));
        }

        private static bool IsFormContentType(string contentType)
        {
            var mediaType = GetMediaType(contentType);

            return mediaType == "application/x-www-form-urlencoded" || mediaType == "multipart/form-data";
        }

        // NOTE: what TextInputFormatter.SelectCharacterEncoding of ASP.NET Core MVC picks: UTF-8 without a charset,
        // and null for a charset that isn't UTF-8 or UTF-16
        private static Encoding GetJsonEncoding(string contentType)
        {
            var charset = GetContentTypeParameter(contentType, "charset");
            if (string.IsNullOrEmpty(charset))
                return Encoding.UTF8;

            try
            {
                switch (Encoding.GetEncoding(charset).WebName)
                {
                    case "utf-8":
                        return Encoding.UTF8;
                    case "utf-16":
                        return Encoding.Unicode;
                    default:
                        return null;
                }
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static string GetContentTypeParameter(string contentType, string name)
        {
            if (string.IsNullOrEmpty(contentType))
                return null;

            foreach (var parameter in contentType.Split(';').Skip(1))
            {
                var separator = parameter.IndexOf('=');
                if (separator > 0 && string.Equals(parameter.Substring(0, separator).Trim(), name, StringComparison.OrdinalIgnoreCase))
                    return parameter.Substring(separator + 1).Trim().Trim('"');
            }

            return null;
        }
    }
}
