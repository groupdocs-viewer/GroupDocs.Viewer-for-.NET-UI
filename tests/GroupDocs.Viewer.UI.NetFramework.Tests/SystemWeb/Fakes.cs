using System.Collections.Specialized;
using System.Security.Principal;
using System.Text;
using System.Web;
using System.Web.Routing;
using GroupDocs.Viewer.UI.Api.Handlers;
using GroupDocs.Viewer.UI.Handlers;

namespace GroupDocs.Viewer.UI.Api.Tests.SystemWeb
{
    /// <summary>
    /// A request as ASP.NET gives it to a handler, with the response the handler writes.
    /// </summary>
    internal sealed class FakeHttpContext : HttpContextBase
    {
        public FakeHttpContext(FakeHttpRequest request)
        {
            Request = request;
        }

        public override HttpRequestBase Request { get; }

        public override HttpResponseBase Response { get; } = new FakeHttpResponse();

        public FakeHttpResponse FakeResponse => (FakeHttpResponse)Response;

        public override IPrincipal? User { get; set; }

        // NOTE: no configuration sections outside ASP.NET
        public override object? GetSection(string sectionName) => null;

        public static FakeHttpContext Get(string url, string applicationPath = "/") =>
            new FakeHttpContext(new FakeHttpRequest("GET", url, applicationPath));

        public static FakeHttpContext Post(string url, string contentType, string body, string applicationPath = "/") =>
            new FakeHttpContext(new FakeHttpRequest("POST", url, applicationPath)
            {
                ContentType = contentType,
                Body = Encoding.UTF8.GetBytes(body)
            });

        public void SignIn(string name, params string[] roles) =>
            User = new GenericPrincipal(new GenericIdentity(name), roles);

        /// <summary>
        /// Routes the request with <paramref name="routes"/> and runs the handler of the route, as ASP.NET does.
        /// </summary>
        public async Task<FakeHttpResponse> SendAsync(RouteCollection routes)
        {
            var routeData = routes.GetRouteData(this)
                ?? throw new InvalidOperationException($"No route takes {Request.Url}.");

            // NOTE: the handlers' overloads that take HttpContextBase, which the public ones call with the real context
            switch (routeData.RouteHandler.GetHttpHandler(new RequestContext(this, routeData)))
            {
                case ViewerApiHttpHandler apiHandler:
                    await apiHandler.ProcessRequestAsync(this);
                    break;
                case ViewerUIHttpHandler uiHandler:
                    uiHandler.ProcessRequest(this);
                    break;
                case var handler:
                    throw new InvalidOperationException($"The route of {Request.Url} has an unexpected handler {handler}.");
            }

            return FakeResponse;
        }
    }

    internal sealed class FakeHttpRequest : HttpRequestBase
    {
        private readonly string _pathInfo;

        /// <param name="httpMethod">GET, POST and so on.</param>
        /// <param name="url">The URL of the request, e.g. http://localhost/app/viewer-api/view-data.</param>
        /// <param name="applicationPath">The path of the app, "/" at the root of the site.</param>
        /// <param name="pathInfo">The part of the path after the handler's file, e.g. "/main.js" in /viewer.ashx/main.js.</param>
        public FakeHttpRequest(string httpMethod, string url, string applicationPath = "/", string pathInfo = "")
        {
            HttpMethod = httpMethod;
            Url = new Uri(url);
            ApplicationPath = applicationPath;
            _pathInfo = pathInfo;
            QueryString = HttpUtility.ParseQueryString(Url.Query);
        }

        public override string HttpMethod { get; }

        public override Uri Url { get; }

        public override string ApplicationPath { get; }

        public override string Path => Uri.UnescapeDataString(Url.AbsolutePath);

        public override string PathInfo => _pathInfo;

        public override string AppRelativeCurrentExecutionFilePath
        {
            get
            {
                var filePath = Path.Substring(0, Path.Length - _pathInfo.Length);
                return "~" + filePath.Substring(ApplicationPath.TrimEnd('/').Length);
            }
        }

        public override string? ContentType { get; set; }

        public byte[] Body { get; set; } = Array.Empty<byte>();

        public Exception? BodyException { get; set; }

        public override Stream InputStream =>
            BodyException == null ? new MemoryStream(Body) : throw BodyException;

        public override NameValueCollection QueryString { get; }

        public override NameValueCollection Form { get; } = new NameValueCollection();

        public FakeHttpFileCollection FakeFiles { get; } = new FakeHttpFileCollection();

        public override HttpFileCollectionBase Files => FakeFiles;

        public override UnvalidatedRequestValuesBase Unvalidated => new FakeUnvalidatedRequestValues(this);
    }

    internal sealed class FakeUnvalidatedRequestValues : UnvalidatedRequestValuesBase
    {
        private readonly FakeHttpRequest _request;

        public FakeUnvalidatedRequestValues(FakeHttpRequest request)
        {
            _request = request;
        }

        public override NameValueCollection QueryString => _request.QueryString;

        public override NameValueCollection Form => _request.Form;

        public override HttpFileCollectionBase Files => _request.Files;
    }

    internal sealed class FakeHttpFileCollection : HttpFileCollectionBase
    {
        private readonly List<(string Name, HttpPostedFileBase File)> _files = new List<(string, HttpPostedFileBase)>();

        public void Add(string name, string fileName, byte[] content) =>
            _files.Add((name, new FakeHttpPostedFile(fileName, content)));

        public override int Count => _files.Count;

        public override string[] AllKeys => _files.Select(file => file.Name).ToArray();

        public override HttpPostedFileBase this[int index] => _files[index].File;

        public override HttpPostedFileBase? this[string name] =>
            _files.FirstOrDefault(file => file.Name == name).File;

        public override HttpPostedFileBase Get(int index) => this[index];
    }

    internal sealed class FakeHttpPostedFile : HttpPostedFileBase
    {
        private readonly byte[] _content;

        public FakeHttpPostedFile(string fileName, byte[] content)
        {
            FileName = fileName;
            _content = content;
        }

        public override string FileName { get; }

        public override int ContentLength => _content.Length;

        public override string ContentType => "application/octet-stream";

        public override Stream InputStream => new MemoryStream(_content);
    }

    internal sealed class FakeHttpResponse : HttpResponseBase
    {
        private readonly MemoryStream _body = new MemoryStream();
        private readonly FakeHttpCachePolicy _cache = new FakeHttpCachePolicy();
        private string? _charset;

        public override int StatusCode { get; set; } = 200;

        // NOTE: the default of ASP.NET
        public override string? ContentType { get; set; } = "text/html";

        public override string? Charset
        {
            get => _charset;
            set => _charset = value;
        }

        public override Stream OutputStream => _body;

        public override HttpCachePolicyBase Cache => _cache;

        public override NameValueCollection Headers { get; } = new NameValueCollection();

        public override bool TrySkipIisCustomErrors { get; set; }

        public override bool SuppressFormsAuthenticationRedirect { get; set; }

        public CancellationTokenSource ClientDisconnected { get; } = new CancellationTokenSource();

        public override CancellationToken ClientDisconnectedToken => ClientDisconnected.Token;

        public override void AppendHeader(string name, string value) => Headers.Add(name, value);

        public override void AddHeader(string name, string value) => Headers.Add(name, value);

        public override string ApplyAppPathModifier(string virtualPath) => virtualPath;

        public byte[] Body => _body.ToArray();

        public string BodyText => Encoding.UTF8.GetString(Body);

        /// <summary>
        /// The Content-Type header as ASP.NET writes it: with the charset when the handler set one.
        /// </summary>
        public string? ContentTypeHeader =>
            ContentType == null ? null : _charset == null ? ContentType : $"{ContentType}; charset={_charset}";

        /// <summary>
        /// The Cache-Control header as ASP.NET writes it from <see cref="HttpResponseBase.Cache"/>,
        /// or <c>null</c> when the handler set no cache policy, for which ASP.NET writes "private".
        /// </summary>
        public string? CacheControlHeader => _cache.CacheControl;

        /// <summary>
        /// The Pragma header: ASP.NET writes "no-cache" for <see cref="HttpCacheability.NoCache"/>.
        /// </summary>
        public string? PragmaHeader
        {
            get
            {
                var values = new List<string>();
                if (_cache.Cacheability == HttpCacheability.NoCache)
                    values.Add("no-cache");
                values.AddRange(Headers.GetValues("Pragma") ?? Array.Empty<string>());

                return values.Count == 0 ? null : string.Join(", ", values);
            }
        }
    }

    internal sealed class FakeHttpCachePolicy : HttpCachePolicyBase
    {
        private bool _noStore;
        private TimeSpan? _maxAge;

        public HttpCacheability? Cacheability { get; private set; }

        public override void SetCacheability(HttpCacheability cacheability) => Cacheability = cacheability;

        public override void SetNoStore() => _noStore = true;

        public override void SetMaxAge(TimeSpan delta) => _maxAge = delta;

        public override void SetOmitVaryStar(bool omit)
        {
        }

        public string? CacheControl
        {
            get
            {
                if (Cacheability == null)
                    return null;

                var directives = new List<string> { Cacheability == HttpCacheability.Public ? "public" : "no-cache" };
                if (_noStore)
                    directives.Add("no-store");
                if (_maxAge != null)
                    directives.Add($"max-age={(int)_maxAge.Value.TotalSeconds}");

                return string.Join(", ", directives);
            }
        }
    }

    internal sealed class ListLoggerFactory : Microsoft.Extensions.Logging.ILoggerFactory
    {
        public List<(string Category, Microsoft.Extensions.Logging.LogLevel Level, string Message)> Entries { get; } =
            new List<(string, Microsoft.Extensions.Logging.LogLevel, string)>();

        public Microsoft.Extensions.Logging.ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);

        public void AddProvider(Microsoft.Extensions.Logging.ILoggerProvider provider)
        {
        }

        public void Dispose()
        {
        }

        private sealed class Logger : Microsoft.Extensions.Logging.ILogger
        {
            private readonly ListLoggerFactory _factory;
            private readonly string _category;

            public Logger(ListLoggerFactory factory, string category)
            {
                _factory = factory;
                _category = category;
            }

            IDisposable Microsoft.Extensions.Logging.ILogger.BeginScope<TState>(TState state) => NullScope.Instance;

            public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => true;

            public void Log<TState>(Microsoft.Extensions.Logging.LogLevel logLevel, Microsoft.Extensions.Logging.EventId eventId,
                TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                _factory.Entries.Add((_category, logLevel, formatter(state, exception)));
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new NullScope();

            public void Dispose()
            {
            }
        }
    }
}
