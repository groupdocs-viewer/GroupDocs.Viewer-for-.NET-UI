using System.Text;
using System.Web;
using System.Web.Routing;
using GroupDocs.Viewer.UI.Api.Tests.Golden;
using GroupDocs.Viewer.UI.Core.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;
using ApiOptions = GroupDocs.Viewer.UI.Api.Configuration.Options;
using SystemWebHost = GroupDocs.Viewer.UI.Api.Infrastructure.SystemWebHost;

namespace GroupDocs.Viewer.UI.Api.Tests.SystemWeb
{
    /// <summary>
    /// What the API's handler does beyond the golden cases: HTTP methods, content types, authorization
    /// and the checks of <c>MapGroupDocsViewerApi</c>.
    /// </summary>
    public class ViewerApiHttpHandlerTests
    {
        private const string ViewDataBody = "{\"file\":\"sample.docx\"}";

        [Theory]
        [InlineData("GET", "list-dir", "POST")]
        [InlineData("PUT", "view-data", "POST")]
        [InlineData("GET", "upload-file", "POST")]
        [InlineData("POST", "get-page?file=sample.docx&page=1", "GET")]
        [InlineData("HEAD", "get-pdf?file=sample.docx", "GET")]
        public async Task Request_WithOtherHttpMethod_ShouldAnswer405(string httpMethod, string path, string allowedMethod)
        {
            var context = new FakeHttpContext(new FakeHttpRequest(httpMethod, "http://localhost/viewer-api/" + path));

            var response = await context.SendAsync(MapApi());

            Assert.Equal(405, response.StatusCode);
            Assert.Equal(allowedMethod, response.Headers["Allow"]);
            Assert.Null(response.ContentTypeHeader);
            Assert.Empty(response.Body);
            Assert.True(response.TrySkipIisCustomErrors);
        }

        [Fact]
        public async Task Request_WithMethodInOtherCase_ShouldReachMethod()
        {
            var response = await FakeHttpContext
                .Post("http://localhost/viewer-api/VIEW-DATA", "application/json", ViewDataBody)
                .SendAsync(MapApi());

            Assert.Equal(200, response.StatusCode);
            Assert.Contains("\"fileName\":\"sample.docx\"", response.BodyText);
        }

        [Theory]
        [InlineData("http://localhost/viewer-api/unknown")]
        [InlineData("http://localhost/viewer-api/view-data/more")]
        [InlineData("http://localhost/viewer-api")]
        [InlineData("http://localhost/other-api/view-data")]
        public void Request_ToOtherUrl_ShouldFallThroughToRoutesOfApp(string url)
        {
            Assert.Null(MapApi().GetRouteData(FakeHttpContext.Get(url)));
        }

        [Theory]
        [InlineData("/")]
        [InlineData("/api/viewer/")]
        public async Task Request_UnderApiPath_ShouldReachMethod(string apiPath)
        {
            var url = "http://localhost" + apiPath.TrimEnd('/') + "/view-data";

            var response = await FakeHttpContext
                .Post(url, "application/json", ViewDataBody)
                .SendAsync(MapApi(setupOptions: options => options.ApiPath = apiPath));

            Assert.Equal(200, response.StatusCode);
        }

        [Theory]
        [InlineData("application/json")]
        [InlineData("application/json; charset=UTF-8")]
        [InlineData("text/json")]
        [InlineData("application/problem+json")]
        [InlineData("APPLICATION/JSON")]
        public async Task Request_WithJsonContentType_ShouldReadBody(string contentType)
        {
            var response = await FakeHttpContext
                .Post("http://localhost/viewer-api/view-data", contentType, ViewDataBody)
                .SendAsync(MapApi());

            Assert.Equal(200, response.StatusCode);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("text/plain")]
        [InlineData("application/x-www-form-urlencoded")]
        [InlineData("application/*")]
        public async Task Request_WithOtherContentType_ShouldAnswer415(string? contentType)
        {
            var response = await FakeHttpContext
                .Post("http://localhost/viewer-api/view-data", contentType!, ViewDataBody)
                .SendAsync(MapApi());

            Assert.Equal(415, response.StatusCode);
            Assert.Null(response.ContentTypeHeader);
            Assert.Null(response.CacheControlHeader);
            Assert.Empty(response.Body);
        }

        [Fact]
        public async Task Request_InUtf16_ShouldReadBody()
        {
            var context = FakeHttpContext.Post("http://localhost/viewer-api/view-data", "application/json; charset=utf-16", "");
            ((FakeHttpRequest)context.Request).Body = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(ViewDataBody)).ToArray();

            var response = await context.SendAsync(MapApi());

            Assert.Equal(200, response.StatusCode);
        }

        [Fact]
        public async Task Request_WithUtf8ByteOrderMark_ShouldReadBody()
        {
            var context = FakeHttpContext.Post("http://localhost/viewer-api/view-data", "application/json", "");
            ((FakeHttpRequest)context.Request).Body = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(ViewDataBody)).ToArray();

            var response = await context.SendAsync(MapApi());

            Assert.Equal(200, response.StatusCode);
        }

        // NOTE: ASP.NET Core MVC reads JSON in UTF-8 and UTF-16 only, by the canonical name of the charset
        [Theory]
        [InlineData("UTF-8", 200)]
        [InlineData("unicode", 200)]
        [InlineData("utf-16BE", 415)]
        [InlineData("windows-1252", 415)]
        [InlineData("no-such-charset", 415)]
        public async Task Request_WithCharset_ShouldBeReadInUtf8AndUtf16Only(string charset, int expectedStatus)
        {
            var encoding = expectedStatus == 200 ? Encoding.GetEncoding(charset) : Encoding.UTF8;
            var context = FakeHttpContext.Post("http://localhost/viewer-api/view-data", "application/json; charset=" + charset, "");
            ((FakeHttpRequest)context.Request).Body = encoding.GetBytes(ViewDataBody);

            var response = await context.SendAsync(MapApi());

            Assert.Equal(expectedStatus, response.StatusCode);
        }

        [Fact]
        public async Task UploadFile_WithoutForm_ShouldAnswerErrorOfAspNetCore()
        {
            var response = await FakeHttpContext
                .Post("http://localhost/viewer-api/upload-file", "application/json", "{}")
                .SendAsync(MapApi());

            Assert.Equal(500, response.StatusCode);
            Assert.Equal("Incorrect Content-Type: application/json", response.BodyText);
        }

        // NOTE: a file input left empty sends a file without a name
        [Fact]
        public async Task UploadFile_WithEmptyFileInput_ShouldAnswerThatThereIsNoFile()
        {
            var context = FakeHttpContext.Post("http://localhost/viewer-api/upload-file", "multipart/form-data; boundary=x", "");
            ((FakeHttpRequest)context.Request).FakeFiles.Add("file", "", Array.Empty<byte>());

            var response = await context.SendAsync(MapApi());

            Assert.Equal(500, response.StatusCode);
            Assert.Equal("Sequence contains no elements", response.BodyText);
        }

        [Fact]
        public async Task Request_WhenClientDisconnects_ShouldAnswer499AndLogInformation()
        {
            var loggerFactory = new ListLoggerFactory();
            var context = FakeHttpContext.Post("http://localhost/viewer-api/view-data", "application/json", ViewDataBody);
            ((FakeHttpRequest)context.Request).BodyException = new HttpException("The remote host closed the connection.");
            context.FakeResponse.ClientDisconnected.Cancel();

            var response = await context.SendAsync(MapApi(loggerFactory: loggerFactory));

            Assert.Equal(499, response.StatusCode);
            var entry = Assert.Single(loggerFactory.Entries);
            Assert.Equal(LogLevel.Information, entry.Level);
            Assert.Equal("Request POST /viewer-api/view-data was cancelled by the client.", entry.Message);
        }

        [Fact]
        public async Task Request_WhenReadingBodyFailsForConnectedClient_ShouldThrow()
        {
            var context = FakeHttpContext.Post("http://localhost/viewer-api/view-data", "application/json", ViewDataBody);
            ((FakeHttpRequest)context.Request).BodyException = new HttpException("Maximum request length exceeded.");

            await Assert.ThrowsAsync<HttpException>(() => context.SendAsync(MapApi()));
        }

        [Fact]
        public async Task ViewData_WithAbsoluteUrlsInVirtualDirectory_ShouldBuildUrlsFromRequest()
        {
            var response = await FakeHttpContext
                .Post("https://example.com:8443/app/viewer-api/view-data", "application/json", ViewDataBody, "/app")
                .SendAsync(MapApi(setupOptions: options => options.UseAbsoluteUrls = true));

            Assert.Equal(200, response.StatusCode);
            Assert.Contains("\"pageUrl\":\"https://example.com:8443/app/viewer-api/get-page?file=sample.docx&page=1\"", response.BodyText);
        }

        [Fact]
        public async Task RequireAuthorization_WhenAnonymous_ShouldAnswer401WithoutLoginRedirect()
        {
            var context = FakeHttpContext.Post("http://localhost/viewer-api/view-data", "application/json", ViewDataBody);

            var response = await context.SendAsync(MapApi(authorize: api => api.RequireAuthorization()));

            Assert.Equal(401, response.StatusCode);
            Assert.True(response.SuppressFormsAuthenticationRedirect);
            Assert.True(response.TrySkipIisCustomErrors);
            Assert.Empty(response.Body);
        }

        [Fact]
        public async Task RequireAuthorization_WhenSignedIn_ShouldAnswer()
        {
            var context = FakeHttpContext.Post("http://localhost/viewer-api/view-data", "application/json", ViewDataBody);
            context.SignIn("alice");

            var response = await context.SendAsync(MapApi(authorize: api => api.RequireAuthorization()));

            Assert.Equal(200, response.StatusCode);
        }

        [Theory]
        [InlineData(new string[0], 403)]
        [InlineData(new[] { "Readers" }, 403)]
        [InlineData(new[] { "Editors" }, 200)]
        [InlineData(new[] { "Readers", "Admins" }, 200)]
        public async Task RequireAuthorizationWithRoles_ShouldLetUsersInRolesIn(string[] userRoles, int expectedStatus)
        {
            var context = FakeHttpContext.Post("http://localhost/viewer-api/view-data", "application/json", ViewDataBody);
            context.SignIn("alice", userRoles);

            var response = await context.SendAsync(MapApi(authorize: api => api.RequireAuthorization("Editors", "Admins")));

            Assert.Equal(expectedStatus, response.StatusCode);
        }

        [Theory]
        [InlineData(false, false, 401)]
        [InlineData(true, false, 403)]
        [InlineData(false, true, 200)]
        public async Task RequireAuthorizationWithPredicate_ShouldDecide(bool signedIn, bool allowed, int expectedStatus)
        {
            var context = FakeHttpContext.Post("http://localhost/viewer-api/view-data", "application/json", ViewDataBody);
            if (signedIn)
                context.SignIn("alice");

            var response = await context.SendAsync(MapApi(authorize: api => api.RequireAuthorization(_ => allowed)));

            Assert.Equal(expectedStatus, response.StatusCode);
        }

        [Fact]
        public async Task RequireAuthorization_WithSeveralRules_ShouldNeedAll()
        {
            var context = FakeHttpContext.Post("http://localhost/viewer-api/view-data", "application/json", ViewDataBody);
            context.SignIn("alice", "Editors");

            var response = await context.SendAsync(MapApi(authorize: api => api
                .RequireAuthorization("Editors")
                .RequireAuthorization(request => request.User.Identity.Name == "bob")));

            Assert.Equal(403, response.StatusCode);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("viewer-api")]
        public void MapGroupDocsViewerApi_WithInvalidApiPath_ShouldThrow(string? apiPath)
        {
            var exception = Assert.Throws<ArgumentException>(() => MapApi(setupOptions: options => options.ApiPath = apiPath!));

            Assert.Equal(nameof(ApiOptions.ApiPath), exception.ParamName);
        }

        [Fact]
        public void MapGroupDocsViewerApi_WithoutFileStorage_ShouldThrow()
        {
            var services = new ServiceCollection().BuildServiceProvider();

            var exception = Assert.Throws<InvalidOperationException>(() => new RouteCollection().MapGroupDocsViewerApi(services));

            Assert.Contains("No IFileStorage implementation is registered", exception.Message);
        }

        [Fact]
        public void MapGroupDocsViewerApi_WithMissingStorageFolder_ShouldLogWarningWithFolder()
        {
            var folder = Path.Combine(Path.GetTempPath(), $"viewer_missing_{Guid.NewGuid():N}");
            var loggerFactory = new ListLoggerFactory();
            var services = new ServiceCollection().AddSingleton<ILoggerFactory>(loggerFactory);
            new GroupDocsViewerUIApiBuilder(services).AddLocalStorage(folder);

            new RouteCollection().MapGroupDocsViewerApi(services.BuildServiceProvider());

            var entry = Assert.Single(loggerFactory.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Contains($"'{folder}'", entry.Message);
        }

        [Fact]
        public void MapGroupDocsViewerApi_WithStorageReplaced_ShouldCheckOnlyStorageInUse()
        {
            var loggerFactory = new ListLoggerFactory();
            var services = new ServiceCollection().AddSingleton<ILoggerFactory>(loggerFactory);
            new GroupDocsViewerUIApiBuilder(services)
                .AddLocalStorage(Path.Combine(Path.GetTempPath(), $"viewer_missing_{Guid.NewGuid():N}"))
                .AddLocalStorage(Path.GetTempPath());

            new RouteCollection().MapGroupDocsViewerApi(services.BuildServiceProvider());

            Assert.Empty(loggerFactory.Entries);
        }

        [Fact]
        public void MapGroupDocsViewerApi_ShouldPutRouteBeforeRoutesOfApp()
        {
            var routes = new RouteCollection();
            routes.Add(new Route("{controller}/{action}", new StopRoutingHandler()));

            routes.MapGroupDocsViewerApi(SystemWebGoldenTests.CreateServices(new GoldenCase()));

            Assert.IsNotType<StopRoutingHandler>(routes.GetRouteData(FakeHttpContext.Get("http://localhost/viewer-api/list-dir"))!.RouteHandler);
        }

        [Fact]
        public void EnsureSupported_InClassicPipeline_ShouldThrow()
        {
            var exception = Assert.Throws<PlatformNotSupportedException>(() => SystemWebHost.EnsureSupported(false, true));

            Assert.Contains("integrated pipeline", exception.Message);
        }

        [Fact]
        public void EnsureSupported_WithSynchronizationContextBeforeAspNet45_ShouldThrow()
        {
            var exception = Assert.Throws<InvalidOperationException>(() => SystemWebHost.EnsureSupported(true, false));

            Assert.Contains("<httpRuntime targetFramework=\"4.6.2\" />", exception.Message);
        }

        [Fact]
        public void EnsureSupported_InIntegratedPipelineWithAspNet45_ShouldPass()
        {
            SystemWebHost.EnsureSupported(true, true);
        }

        private static RouteCollection MapApi(
            Action<GroupDocsViewerApiRouteBuilder>? authorize = null,
            Action<ApiOptions>? setupOptions = null,
            ILoggerFactory? loggerFactory = null)
        {
            var services = SystemWebGoldenTests.CreateServices(new GoldenCase(), loggerFactory);

            var routes = new RouteCollection();
            var api = routes.MapGroupDocsViewerApi(services, setupOptions);
            authorize?.Invoke(api);

            return routes;
        }
    }
}
