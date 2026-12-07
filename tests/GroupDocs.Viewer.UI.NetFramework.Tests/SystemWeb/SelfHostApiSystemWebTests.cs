using System.Text.Json;
using System.Web.Routing;
using GroupDocs.Viewer.UI.Api.Infrastructure;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Core.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace GroupDocs.Viewer.UI.Api.Tests.SystemWeb
{
    /// <summary>
    /// The API as an ASP.NET (System.Web) app sets it up, with GroupDocs.Viewer rendering the documents.
    /// </summary>
    public sealed class SelfHostApiSystemWebTests : IDisposable
    {
        private const string ProtectedFile = "password-is-12345.docx";
        private const string Spreadsheet = "cost-analysis.xlsx";

        private readonly string _filesFolder;

        public SelfHostApiSystemWebTests()
        {
            _filesFolder = Path.Combine(Path.GetTempPath(), "viewer_selfhost_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_filesFolder);

            foreach (var fileName in new[] { ProtectedFile, Spreadsheet })
                File.Copy(Path.Combine(AppContext.BaseDirectory, "TestFiles", fileName), Path.Combine(_filesFolder, fileName));
        }

        public void Dispose() => Directory.Delete(_filesFolder, recursive: true);

        [Fact]
        public async Task ListDir_ShouldListFilesOfStorage()
        {
            var response = await FakeHttpContext
                .Post("http://localhost/viewer-api/list-dir", "application/json", "{\"path\":\"\"}")
                .SendAsync(MapApi());

            Assert.Equal(200, response.StatusCode);
            Assert.Contains("\"name\":\"password-is-12345.docx\"", response.BodyText);
            Assert.Contains("\"name\":\"cost-analysis.xlsx\"", response.BodyText);
        }

        [Fact]
        public async Task ViewData_OfProtectedDocumentWithoutPassword_ShouldAskForPassword()
        {
            var response = await FakeHttpContext
                .Post("http://localhost/viewer-api/view-data", "application/json", $"{{\"file\":\"{ProtectedFile}\"}}")
                .SendAsync(MapApi());

            Assert.Equal(403, response.StatusCode);
            Assert.Equal("application/json; charset=utf-8", response.ContentTypeHeader);
            Assert.Equal("{\"error\":\"Password Required\"}", response.BodyText);
            Assert.True(response.TrySkipIisCustomErrors);
        }

        [Fact]
        public async Task ViewData_OfProtectedDocumentWithPassword_ShouldDescribePages()
        {
            var response = await FakeHttpContext
                .Post("http://localhost/viewer-api/view-data", "application/json",
                    $"{{\"file\":\"{ProtectedFile}\",\"password\":\"12345\"}}")
                .SendAsync(MapApi());

            Assert.Equal(200, response.StatusCode);
            using var viewData = JsonDocument.Parse(response.BodyText);
            Assert.Equal("docx", viewData.RootElement.GetProperty("fileType").GetString());
            Assert.NotEqual(0, viewData.RootElement.GetProperty("pages").GetArrayLength());
        }

        [Fact]
        public async Task GetPageAndGetThumb_ShouldBeRenderedByEngine()
        {
            var routes = MapApi();

            var page = await FakeHttpContext.Get($"http://localhost/viewer-api/get-page?file={Spreadsheet}&page=1").SendAsync(routes);
            var thumb = await FakeHttpContext.Get($"http://localhost/viewer-api/get-thumb?file={Spreadsheet}&page=1").SendAsync(routes);

            Assert.Equal(200, page.StatusCode);
            Assert.Equal("text/html", page.ContentTypeHeader);
            Assert.Contains("<html", page.BodyText, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(200, thumb.StatusCode);
            Assert.StartsWith("image/", thumb.ContentTypeHeader);
            Assert.NotEmpty(thumb.Body);
        }

        [Fact]
        public void MapGroupDocsViewerApi_WhenRenderingModesDiffer_ShouldLogWarning()
        {
            var loggerFactory = new ListLoggerFactory();

            MapApi(config => config.RenderingMode = RenderingMode.Image, loggerFactory);

            var entry = Assert.Single(loggerFactory.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Equal(
                "ViewerType is set to HtmlWithEmbeddedResources (expects RenderingMode.Html) but UI RenderingMode is set to Image. " +
                "Set RenderingMode to Html in AddGroupDocsViewerUI() or use viewerType.ToRenderingMode().",
                entry.Message);
        }

        [Fact]
        public void MapGroupDocsViewerApi_WhenRenderingModesMatch_ShouldLogNothing()
        {
            var loggerFactory = new ListLoggerFactory();

            MapApi(loggerFactory: loggerFactory);

            Assert.Empty(loggerFactory.Entries);
        }

        [Fact]
        public void AddGroupDocsViewerSelfHostApi_CalledTwice_ShouldRegisterCheckOnce()
        {
            var services = new ServiceCollection();

            services.AddGroupDocsViewerSelfHostApi();
            services.AddGroupDocsViewerSelfHostApi();

            Assert.Single(services, service => service.ServiceType == typeof(IViewerApiStartupCheck));
        }

        [Fact]
        public void AddGroupDocsViewerSelfHostApi_WithoutStorage_ShouldFailAtMap()
        {
            var services = new ServiceCollection();
            services.AddGroupDocsViewerUI();
            services.AddGroupDocsViewerSelfHostApi();

            var exception = Assert.Throws<InvalidOperationException>(() =>
                new RouteCollection().MapGroupDocsViewerApi(services.BuildServiceProvider()));

            Assert.Contains(".AddLocalStorage(Server.MapPath(\"~/App_Data/Files\"))", exception.Message);
        }

        // NOTE: what Global.asax of an app does
        private RouteCollection MapApi(Action<Config>? setupUIConfig = null, ILoggerFactory? loggerFactory = null)
        {
            var services = new ServiceCollection();
            if (loggerFactory != null)
                services.AddSingleton(loggerFactory);

            services.AddGroupDocsViewerUI(setupUIConfig);
            // NOTE: the internal cache keeps the engine's viewers, and the files they read, open for 5 minutes;
            // without it the request's scope disposes them, and the test can delete the files
            services.AddGroupDocsViewerSelfHostApi(config => config.ConfigureInternalCaching(options => options.DisableInternalCache()))
                .AddLocalStorage(_filesFolder);

            var routes = new RouteCollection();
            routes.MapGroupDocsViewerApi(services.BuildServiceProvider());

            return routes;
        }
    }
}
