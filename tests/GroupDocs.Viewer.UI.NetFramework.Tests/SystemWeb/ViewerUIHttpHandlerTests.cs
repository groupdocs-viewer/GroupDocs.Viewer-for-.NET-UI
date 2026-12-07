using System.Text.Json;
using System.Text.RegularExpressions;
using System.Web.Routing;
using GroupDocs.Viewer.UI.Handlers;
using GroupDocs.Viewer.UI.Core.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using SystemWebHost = GroupDocs.Viewer.UI.Infrastructure.SystemWebHost;
using UIOptions = GroupDocs.Viewer.UI.Configuration.Options;

namespace GroupDocs.Viewer.UI.Api.Tests.SystemWeb
{
    /// <summary>
    /// The UI's handler: the index page, the app's files, authorization and the checks of <c>MapGroupDocsViewerUI</c>.
    /// </summary>
    public class ViewerUIHttpHandlerTests
    {
        [Theory]
        [InlineData("http://localhost/viewer")]
        [InlineData("http://localhost/viewer/")]
        [InlineData("http://localhost/VIEWER")]
        public async Task IndexPage_ShouldHaveUIPathAndApiEndpoint(string url)
        {
            var response = await FakeHttpContext.Get(url).SendAsync(MapUI());

            Assert.Equal(200, response.StatusCode);
            Assert.Equal("text/html", response.ContentTypeHeader);
            Assert.Equal("no-cache, no-store", response.CacheControlHeader);
            Assert.Equal("no-cache", response.PragmaHeader);
            Assert.Contains("<base href=\"/viewer/\">", response.BodyText);
            Assert.Equal("/viewer-api", GetApiEndpoint(response.BodyText));
        }

        [Fact]
        public async Task IndexPage_InVirtualDirectory_ShouldHaveEscapedAppPath()
        {
            var response = await FakeHttpContext.Get("http://localhost/my%20app/viewer", "/my app").SendAsync(MapUI());

            Assert.Contains("<base href=\"/my%20app/viewer/\">", response.BodyText);
            Assert.Equal("/my%20app/viewer-api", GetApiEndpoint(response.BodyText));
        }

        [Fact]
        public async Task IndexPage_WithRouteParameters_ShouldHaveTheirValues()
        {
            var routes = MapUI(options =>
            {
                options.UIPath = "/{tenant}/viewer";
                options.ApiEndpoint = "/{tenant}/viewer-api";
            });

            var response = await FakeHttpContext.Get("http://localhost/acme/viewer").SendAsync(routes);

            Assert.Contains("<base href=\"/acme/viewer/\">", response.BodyText);
            Assert.Equal("/acme/viewer-api", GetApiEndpoint(response.BodyText));
            Assert.Null(GetMissingFilesHelp(response.BodyText));
        }

        [Theory]
        [InlineData("/viewer", "viewer/*")]
        [InlineData("/docs/viewer/", "docs/viewer/*")]
        public async Task IndexPage_ShouldShowHandlerWhenMainScriptDoesNotLoad(string uiPath, string handlerPath)
        {
            var response = await FakeHttpContext.Get("http://localhost" + uiPath).SendAsync(MapUI(options => options.UIPath = uiPath));

            var help = GetMissingFilesHelp(response.BodyText);

            Assert.NotNull(help);
            Assert.Contains($"<add name=\"GroupDocsViewerUI\" path=\"{handlerPath}\" verb=\"GET,HEAD\" " +
                "type=\"System.Web.Handlers.TransferRequestHandler\" preCondition=\"integratedMode,runtimeVersionv4.0\" />", help);
            Assert.Contains("<remove name=\"GroupDocsViewerUI\" />", help);
        }

        [Theory]
        [InlineData("main.js", "text/javascript")]
        [InlineData("MAIN.JS", "text/javascript")]
        [InlineData("styles.css", "text/css")]
        [InlineData("assets/i18n/en.json", "application/json")]
        [InlineData("media/inter-regular.woff2", "font/woff2")]
        public async Task File_ShouldBeServedWithContentType(string filePath, string contentType)
        {
            var response = await FakeHttpContext.Get("http://localhost/viewer/" + filePath).SendAsync(MapUI());

            Assert.Equal(200, response.StatusCode);
            Assert.Equal(contentType, response.ContentTypeHeader);
            Assert.NotEmpty(response.Body);
        }

        // NOTE: a URL under the UI's handler in web.config that no route takes ends in a 500 error from IIS
        [Theory]
        [InlineData("http://localhost/viewer/missing.js")]
        [InlineData("http://localhost/viewer/assets/missing/file.json")]
        public async Task UnknownFile_ShouldBeAnswered404ByUI(string url)
        {
            var response = await FakeHttpContext.Get(url).SendAsync(MapUI());

            Assert.Equal(404, response.StatusCode);
            Assert.Empty(response.Body);
        }

        [Fact]
        public async Task AshxPath_ShouldServeFilesAsPathInfo()
        {
            var routes = MapUI(options => options.UIPath = "/viewer.ashx");

            var index = await FakeHttpContext.Get("http://localhost/viewer.ashx").SendAsync(routes);
            var script = await new FakeHttpContext(new FakeHttpRequest("GET", "http://localhost/viewer.ashx/main.js", pathInfo: "/main.js"))
                .SendAsync(routes);

            Assert.Contains("<base href=\"/viewer.ashx/\">", index.BodyText);
            Assert.Null(GetMissingFilesHelp(index.BodyText));
            Assert.Equal(200, script.StatusCode);
            Assert.Equal("text/javascript", script.ContentTypeHeader);
        }

        [Fact]
        public async Task CustomStylesheetAndScript_ShouldBeServed()
        {
            var folder = Path.Combine(Path.GetTempPath(), "viewer_ui_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllText(Path.Combine(folder, "branding.css"), "body { color: red; }");
                File.WriteAllText(Path.Combine(folder, "behavior.js"), "console.log(1);");

                var routes = MapUI(options => options
                    .AddCustomStylesheet(Path.Combine(folder, "branding.css"))
                    .AddCustomScript(Path.Combine(folder, "behavior.js")));

                var stylesheet = await FakeHttpContext.Get("http://localhost/viewer/css/branding.css").SendAsync(routes);
                var script = await FakeHttpContext.Get("http://localhost/viewer/js/behavior.js").SendAsync(routes);

                Assert.Equal("text/css", stylesheet.ContentTypeHeader);
                Assert.Equal("body { color: red; }", stylesheet.BodyText);
                Assert.Equal("application/javascript", script.ContentTypeHeader);
                Assert.Equal("console.log(1);", script.BodyText);
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Fact]
        public async Task Request_WithOtherHttpMethod_ShouldAnswer405()
        {
            var context = new FakeHttpContext(new FakeHttpRequest("POST", "http://localhost/viewer/main.js"));

            var response = await context.SendAsync(MapUI());

            Assert.Equal(405, response.StatusCode);
            Assert.Equal("GET, HEAD", response.Headers["Allow"]);
        }

        [Fact]
        public async Task Request_WithHead_ShouldBeAnswered()
        {
            var context = new FakeHttpContext(new FakeHttpRequest("HEAD", "http://localhost/viewer/main.js"));

            var response = await context.SendAsync(MapUI());

            Assert.Equal(200, response.StatusCode);
        }

        // NOTE: forms authentication turns the 401 into a redirect to its login page
        [Fact]
        public async Task RequireAuthorization_WhenAnonymous_ShouldAnswer401()
        {
            var response = await FakeHttpContext.Get("http://localhost/viewer").SendAsync(MapUI(authorize: ui => ui.RequireAuthorization()));

            Assert.Equal(401, response.StatusCode);
            Assert.False(response.SuppressFormsAuthenticationRedirect);
            Assert.Empty(response.Body);
        }

        [Theory]
        [InlineData("Editors", 200)]
        [InlineData("Readers", 403)]
        public async Task RequireAuthorizationWithRoles_ShouldLetUsersInRolesIn(string userRole, int expectedStatus)
        {
            var context = FakeHttpContext.Get("http://localhost/viewer/main.js");
            context.SignIn("alice", userRole);

            var response = await context.SendAsync(MapUI(authorize: ui => ui.RequireAuthorization("Editors")));

            Assert.Equal(expectedStatus, response.StatusCode);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("viewer")]
        [InlineData("/")]
        [InlineData("//")]
        public void MapGroupDocsViewerUI_WithInvalidUIPath_ShouldThrow(string? uiPath)
        {
            var exception = Assert.Throws<ArgumentException>(() => MapUI(options => options.UIPath = uiPath!));

            Assert.Equal(nameof(UIOptions.UIPath), exception.ParamName);
        }

        [Fact]
        public void MapGroupDocsViewerUI_WithoutApiEndpoint_ShouldThrow()
        {
            var exception = Assert.Throws<ArgumentException>(() => MapUI(options => options.ApiEndpoint = ""));

            Assert.Equal(nameof(UIOptions.ApiEndpoint), exception.ParamName);
        }

        [Fact]
        public void EnsureNotOnDisk_WithFolderOrFileAtUIPath_ShouldThrow()
        {
            var folder = Path.Combine(Path.GetTempPath(), "viewer_ui_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllText(folder + ".ashx", "");

                Assert.Throws<InvalidOperationException>(() => SystemWebHost.EnsureNotOnDisk("/viewer", folder));
                Assert.Throws<InvalidOperationException>(() => SystemWebHost.EnsureNotOnDisk("/viewer.ashx", folder + ".ashx"));
                SystemWebHost.EnsureNotOnDisk("/viewer", Path.Combine(folder, "missing"));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
                File.Delete(folder + ".ashx");
            }
        }

        [Fact]
        public void EnsureSupported_InClassicPipeline_ShouldThrow()
        {
            Assert.Throws<PlatformNotSupportedException>(() => SystemWebHost.EnsureSupported(false));
        }

        [Theory]
        [InlineData("/app", "/app")]
        [InlineData("/my app", "/my%20app")]
        [InlineData("/Ünï", "/%C3%9Cn%C3%AF")]
        [InlineData("/a%20b", "/a%20b")]
        [InlineData("/50%", "/50%25")]
        [InlineData("/a#b?c", "/a%23b%3Fc")]
        [InlineData("/a+b(c)", "/a+b(c)")]
        public void EscapePath_ShouldEscapeLikePathString(string path, string expected)
        {
            Assert.Equal(expected, ViewerUIHttpHandler.EscapePath(path));
        }

        private static RouteCollection MapUI(Action<UIOptions>? setupOptions = null,
            Action<GroupDocsViewerUIRouteBuilder>? authorize = null, Action<Config>? setupConfig = null)
        {
            var services = new ServiceCollection();
            services.AddGroupDocsViewerUI(setupConfig);

            var routes = new RouteCollection();
            var ui = routes.MapGroupDocsViewerUI(services.BuildServiceProvider(), setupOptions);
            authorize?.Invoke(ui);

            return routes;
        }

        private static string? GetApiEndpoint(string html)
        {
            const string configStart = "window.groupdocs.viewer = ";
            var start = html.IndexOf(configStart, StringComparison.Ordinal) + configStart.Length;
            var end = html.IndexOf("</script>", start, StringComparison.Ordinal);

            using var config = JsonDocument.Parse(html.Substring(start, end - start).Trim().TrimEnd(';'));
            return config.RootElement.GetProperty("apiEndpoint").GetString();
        }

        private static string? GetMissingFilesHelp(string html)
        {
            var match = Regex.Match(html, "var help=(\"[^\"]*\");");
            return match.Success ? JsonSerializer.Deserialize<string>(match.Groups[1].Value) : null;
        }
    }
}
