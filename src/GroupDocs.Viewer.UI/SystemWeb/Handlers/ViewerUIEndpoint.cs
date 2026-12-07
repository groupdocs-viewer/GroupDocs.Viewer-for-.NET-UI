using System;
using System.Collections.Generic;
using System.Text.Json;
using GroupDocs.Viewer.UI.Configuration;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Infrastructure;

namespace GroupDocs.Viewer.UI.Handlers
{
    /// <summary>
    /// What the handlers of one <c>MapGroupDocsViewerUI</c> call share: the UI's files and its index page.
    /// </summary>
    internal sealed class ViewerUIEndpoint
    {
        // NOTE: shows what to add to web.config when the browser can't load main.js. IIS serves the URLs that end in
        // a file extension as static files unless web.config passes them to ASP.NET, and the page stays blank.
        private const string MissingFilesHelpScript =
            @"<script>(function(){var help=#help#;window.addEventListener('error',function(e){var t=e.target;" +
            @"if(help&&t&&t.tagName==='SCRIPT'&&/(^|\/)main\.js$/.test(t.getAttribute('src')||'')){" +
            @"var p=document.createElement('pre');p.style.cssText='margin:16px;white-space:pre-wrap;font:13px/1.5 monospace';" +
            @"p.textContent=help;help=null;document.body.insertBefore(p,document.body.firstChild);}},true);})();</script>";

        private readonly UIResourceCatalog _catalog;
        private readonly string _missingFilesHelp;

        public ViewerUIEndpoint(UIResourceCatalog catalog, Options options)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            Files = CreateFiles(catalog);
            _missingFilesHelp = CreateMissingFilesHelp(options.UIPath);
        }

        public AuthorizationRules Authorization { get; } = new AuthorizationRules();

        /// <summary>
        /// The UI's files by their path under UIPath, e.g. "main.js" or "css/custom.css".
        /// </summary>
        public IReadOnlyDictionary<string, (byte[] Content, string ContentType)> Files { get; }

        public string IndexPageContentType => _catalog.IndexPage.ContentType;

        public string RenderIndexPage(string pathBase, Dictionary<string, string> routeValues)
        {
            var html = _catalog.RenderIndexPage(pathBase, routeValues);
            if (_missingFilesHelp == null)
                return html;

            var headEnd = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
            return headEnd < 0 ? html : html.Insert(headEnd, _missingFilesHelp);
        }

        // NOTE: the files and content types of the endpoints that MapGroupDocsViewerUI maps in ASP.NET Core apps,
        // whose routes don't depend on case either
        private static Dictionary<string, (byte[] Content, string ContentType)> CreateFiles(UIResourceCatalog catalog)
        {
            var files = new Dictionary<string, (byte[] Content, string ContentType)>(StringComparer.OrdinalIgnoreCase);

            foreach (var resource in catalog.Resources)
                files[resource.FileName] = (resource.Content, resource.ContentType);

            foreach (var stylesheet in catalog.Stylesheets)
                files[stylesheet.ResourceRelativePath] = (stylesheet.Content, "text/css");

            foreach (var script in catalog.Scripts)
                files[script.ResourceRelativePath] = (script.Content, "application/javascript");

            return files;
        }

        // NOTE: a path that ends in .ashx needs no handler in web.config, and a path with route parameters,
        // e.g. /{tenant}/viewer, has no single handler path to show
        private static string CreateMissingFilesHelp(string uiPath)
        {
            if (uiPath.EndsWith(".ashx", StringComparison.OrdinalIgnoreCase) || uiPath.IndexOf('{') >= 0)
                return null;

            var help =
                $"The viewer's files under {uiPath.TrimEnd('/')}/ didn't load. IIS serves URLs that end in " +
                "a file extension, such as main.js, as static files, so they don't reach the viewer.\n\n" +
                "Add this handler to the <system.webServer> section of web.config:\n\n" +
                "<handlers>\n" +
                "  <remove name=\"GroupDocsViewerUI\" />\n" +
                $"  <add name=\"GroupDocsViewerUI\" path=\"{uiPath.Trim('/')}/*\" verb=\"GET,HEAD\" " +
                "type=\"System.Web.Handlers.TransferRequestHandler\" preCondition=\"integratedMode,runtimeVersionv4.0\" />\n" +
                "</handlers>\n\n" +
                "Or set UIPath to a path that ends in .ashx, such as /viewer.ashx, which needs no change to web.config.";

            // NOTE: a JSON string is a JavaScript string, and the default encoder escapes <, > and & for HTML
            return MissingFilesHelpScript.Replace("#help#", JsonSerializer.Serialize(help));
        }
    }
}
