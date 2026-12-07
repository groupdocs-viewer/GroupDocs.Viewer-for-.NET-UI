using System.Text;
using System.Web.Routing;
using GroupDocs.Viewer.UI.Api.Configuration;
using GroupDocs.Viewer.UI.Api.Configuration.Implementation;
using GroupDocs.Viewer.UI.Api.Tests.Golden;
using GroupDocs.Viewer.UI.Api.Utils;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Core.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace GroupDocs.Viewer.UI.Api.Tests.SystemWeb
{
    /// <summary>
    /// Sends the golden requests through the routes that MapGroupDocsViewerApi maps and checks that the handler
    /// gives the responses of the ASP.NET Core controller.
    /// </summary>
    /// <remarks>
    /// Headers are read the way ASP.NET writes them. When the handler sets no cache policy, as for the 415,
    /// ASP.NET adds "Cache-Control: private" where ASP.NET Core sends none.
    /// </remarks>
    public class SystemWebGoldenTests
    {
        public static IEnumerable<object[]> Names => GoldenCases.Names;

        [Theory]
        [MemberData(nameof(Names))]
        public async Task Response_ShouldMatchGoldenCase(string name)
        {
            var goldenCase = GoldenCases.Get(name);

            var routes = new RouteCollection();
            routes.MapGroupDocsViewerApi(CreateServices(goldenCase));

            var response = await CreateContext(goldenCase).SendAsync(routes);

            goldenCase.AssertResponse(
                response.StatusCode,
                response.ContentTypeHeader,
                response.Body,
                response.CacheControlHeader,
                response.PragmaHeader,
                response.Headers["Content-Disposition"]);
        }

        // NOTE: the services AddGroupDocsViewerSelfHostApi registers, with the golden documents and storage
        internal static IServiceProvider CreateServices(GoldenCase goldenCase, ILoggerFactory? loggerFactory = null)
        {
            var services = new ServiceCollection();
            if (loggerFactory != null)
                services.AddSingleton(loggerFactory);

            services.AddSingleton<IOptionsProvider, InMemoryOptionsProvider>();
            services.AddTransient<IApiUrlBuilder, ApiUrlBuilder>();
            services.AddSingleton<IFileNameResolver, FilePathFileNameResolver>();
            services.AddSingleton<ISearchTermResolver, SearchTermResolver>();
            services.AddSingleton<IErrorMessageProvider, ExceptionMessageProvider>();
            services.AddSingleton<IViewer, GoldenViewer>();
            services.AddSingleton<IFileStorage, GoldenFileStorage>();
            services.Configure<Config>(config => goldenCase.SetupConfig?.Invoke(config));

            return services.BuildServiceProvider();
        }

        private static FakeHttpContext CreateContext(GoldenCase goldenCase)
        {
            var request = new FakeHttpRequest(goldenCase.Method, "http://localhost/viewer-api/" + goldenCase.Path);

            if (goldenCase.IsForm)
            {
                // NOTE: ASP.NET reads the multipart body into Form and Files
                request.ContentType = "multipart/form-data; boundary=golden";
                foreach (var field in goldenCase.FormFields ?? new Dictionary<string, string>())
                    request.Form.Add(field.Key, field.Value);

                if (goldenCase.FormFile is { } file)
                    request.FakeFiles.Add("file", file.FileName, Encoding.UTF8.GetBytes(file.Content));
            }
            else if (goldenCase.Body != null)
            {
                // NOTE: the Content-Type of StringContent, which the ASP.NET Core golden tests send
                request.ContentType = goldenCase.BodyContentType + "; charset=" + goldenCase.BodyEncoding.WebName;
                request.Body = goldenCase.BodyEncoding.GetBytes(goldenCase.Body);
            }

            return new FakeHttpContext(request);
        }
    }
}
