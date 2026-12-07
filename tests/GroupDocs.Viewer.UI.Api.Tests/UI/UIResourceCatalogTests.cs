using System.Text;
using System.Text.Json;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Core.Configuration;
using Xunit;
using UIOptions = GroupDocs.Viewer.UI.Configuration.Options;

namespace GroupDocs.Viewer.UI.Api.Tests.UI
{
    /// <summary>
    /// The files the UI serves, which the ASP.NET Core endpoints and the ASP.NET (System.Web) handler share.
    /// These tests use no web framework types, so they also run on .NET Framework.
    /// </summary>
    public class UIResourceCatalogTests : IDisposable
    {
        private readonly string _tempDir;

        public UIResourceCatalogTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), $"viewer-ui-catalog-tests-{Guid.NewGuid():N}");
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }

        [Fact]
        public void RenderIndexPage_AtSiteRoot_ShouldPointUIAndApiAtTheirPaths()
        {
            var catalog = CreateCatalog(new UIOptions());

            var html = catalog.RenderIndexPage(string.Empty, new Dictionary<string, string>());

            Assert.Contains("<base href=\"/viewer/\">", html);
            Assert.Equal("/viewer-api", GetApiEndpoint(html));
        }

        // NOTE: the path base is where the app is hosted, e.g. an IIS virtual directory
        [Fact]
        public void RenderIndexPage_WithPathBaseAndRouteValues_ShouldPointUIAndApiAtThem()
        {
            var catalog = CreateCatalog(new UIOptions
            {
                UIPath = "/{tenant}/viewer",
                ApiEndpoint = "/{tenant}/viewer-api/"
            });

            var html = catalog.RenderIndexPage("/app", new Dictionary<string, string> { ["tenant"] = "acme" });

            Assert.Contains("<base href=\"/app/acme/viewer/\">", html);
            Assert.Equal("/app/acme/viewer-api", GetApiEndpoint(html));
            Assert.DoesNotMatch("#(uiTitle|uiPath|uiConfig|customCSS|customJS)#", html);
        }

        [Fact]
        public void Resources_ShouldContainAppFilesWithTheirContentTypes()
        {
            var resources = CreateCatalog(new UIOptions()).Resources.ToDictionary(resource => resource.FileName);

            Assert.Equal("text/javascript", resources["main.js"].ContentType);
            Assert.Equal("text/css", resources["styles.css"].ContentType);
            Assert.Equal("application/json", resources["assets/i18n/en.json"].ContentType);
            Assert.Equal("font/woff2", resources["media/inter-regular.woff2"].ContentType);
            Assert.Equal("image/svg+xml", resources["assets/ui/logo-image.svg"].ContentType);
        }

        [Fact]
        public void Create_WithHiddenLogo_ShouldServeEmptyImages()
        {
            var catalog = CreateCatalog(new UIOptions().HideLogoImage().HideLogoText());

            var emptySvg = "<svg xmlns=\"http://www.w3.org/2000/svg\"/>";
            Assert.Equal(emptySvg, GetResourceText(catalog, "assets/ui/logo-image.svg"));
            Assert.Equal(emptySvg, GetResourceText(catalog, "assets/ui/logo-text.svg"));
        }

        [Fact]
        public void Create_WithCustomLogo_ShouldServeCustomImage()
        {
            var logo = CreateTempFile("logo.svg", "<svg id='custom'/>");

            var catalog = CreateCatalog(new UIOptions().SetLogoImage(logo));

            Assert.Equal("<svg id='custom'/>", GetResourceText(catalog, "assets/ui/logo-image.svg"));
        }

        [Fact]
        public void Create_WithCustomStylesheetAndScript_ShouldServeThemUnderUIPathAndLinkThem()
        {
            var stylesheet = CreateTempFile("branding.css", ":root { --c-bg-brand: #0d9488; }");
            var script = CreateTempFile("behavior.js", "console.log('custom');");

            var catalog = CreateCatalog(new UIOptions { UIPath = "/docs/" }
                .AddCustomStylesheet(stylesheet)
                .AddCustomScript(script));

            var customStylesheet = Assert.Single(catalog.Stylesheets);
            Assert.Equal("/docs/css/branding.css", customStylesheet.ResourcePath);
            Assert.Equal(":root { --c-bg-brand: #0d9488; }", Encoding.UTF8.GetString(customStylesheet.Content));

            var customScript = Assert.Single(catalog.Scripts);
            Assert.Equal("/docs/js/behavior.js", customScript.ResourcePath);

            var html = catalog.RenderIndexPage(string.Empty, new Dictionary<string, string>());
            Assert.Contains("href='css/branding.css'", html);
            Assert.Contains("src='js/behavior.js'", html);
        }

        private static UIResourceCatalog CreateCatalog(UIOptions options) =>
            UIResourceCatalog.Create(new UIEmbeddedResourcesReader(typeof(UIOptions).Assembly), options, new Config());

        private static string GetResourceText(UIResourceCatalog catalog, string fileName) =>
            Encoding.UTF8.GetString(catalog.Resources.Single(resource => resource.FileName == fileName).Content);

        private static string? GetApiEndpoint(string html)
        {
            const string configStart = "window.groupdocs.viewer = ";
            var start = html.IndexOf(configStart, StringComparison.Ordinal) + configStart.Length;
            var end = html.IndexOf("</script>", start, StringComparison.Ordinal);

            using var config = JsonDocument.Parse(html.Substring(start, end - start).Trim().TrimEnd(';'));
            return config.RootElement.GetProperty("apiEndpoint").GetString();
        }

        private string CreateTempFile(string fileName, string content)
        {
            var filePath = Path.Combine(_tempDir, fileName);
            File.WriteAllText(filePath, content);
            return filePath;
        }
    }
}
