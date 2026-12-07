using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GroupDocs.Viewer.UI.Configuration;
using GroupDocs.Viewer.UI.Core.Configuration;
using GroupDocs.Viewer.UI.Core.Extensions;

namespace GroupDocs.Viewer.UI.Core
{
    /// <summary>
    /// The files the UI serves under <see cref="Options.UIPath"/>, independent of the web framework:
    /// the app's embedded files with the logo replacements applied, the custom stylesheets and scripts,
    /// and the index page that passes the settings to the app.
    /// </summary>
    internal class UIResourceCatalog
    {
        private static readonly byte[] EmptySvg =
            Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"/>");

        private readonly Options _options;
        private readonly Config _config;

        private UIResourceCatalog(Options options, Config config, IReadOnlyList<UIResource> resources,
            UIResource indexPage, ICollection<UIStylesheet> stylesheets, ICollection<UIScript> scripts)
        {
            _options = options;
            _config = config;
            Resources = resources;
            IndexPage = indexPage;
            Stylesheets = stylesheets;
            Scripts = scripts;
        }

        /// <summary>
        /// The app's files, served at <c>{UIPath}/{FileName}</c>.
        /// </summary>
        public IReadOnlyList<UIResource> Resources { get; }

        /// <summary>
        /// The index page template, served at <see cref="Options.UIPath"/> by <see cref="RenderIndexPage"/>.
        /// </summary>
        public UIResource IndexPage { get; }

        /// <summary>
        /// The custom stylesheets, served at <see cref="UIStylesheet.ResourcePath"/>.
        /// </summary>
        public ICollection<UIStylesheet> Stylesheets { get; }

        /// <summary>
        /// The custom scripts, served at <see cref="UIScript.ResourcePath"/>.
        /// </summary>
        public ICollection<UIScript> Scripts { get; }

        /// <summary>
        /// Reads the app's files and the custom files that <paramref name="options"/> set,
        /// and links the custom stylesheets and scripts in the index page.
        /// </summary>
        public static UIResourceCatalog Create(IUIResourcesReader reader, Options options, Config config)
        {
            if (reader == null)
                throw new ArgumentNullException(nameof(reader));

            var resources = reader.UIResources.ToList();
            var indexPage = resources.GetIndexPage();
            var stylesheets = indexPage.GetCustomStylesheets(options);
            var scripts = indexPage.GetCustomScripts(options);

            ReplaceLogoResources(resources, options);

            return new UIResourceCatalog(options, config, resources, indexPage, stylesheets, scripts);
        }

        /// <summary>
        /// Returns the index page with the UI path, the title and the settings in place.
        /// </summary>
        /// <param name="pathBase">The path the app is hosted at, escaped for a URL, e.g. "/app"; empty at the site root.</param>
        /// <param name="routeValues">The values of the request's route, which replace placeholders
        /// such as <c>{tenant}</c> in <see cref="Options.UIPath"/> and <see cref="Options.ApiEndpoint"/>.</param>
        public string RenderIndexPage(string pathBase, Dictionary<string, string> routeValues) =>
            IndexPage.GetIndexPageHtml(_options, _config, pathBase, routeValues);

        private static void ReplaceLogoResources(List<UIResource> resources, Options options)
        {
            if (options.IsLogoImageHidden)
                ReplaceResourceContent(resources, "assets/ui/logo-image.svg", EmptySvg);
            else if (options.CustomLogoImagePath != null)
                ReplaceResourceContent(resources, "assets/ui/logo-image.svg", File.ReadAllBytes(options.CustomLogoImagePath));

            if (options.IsLogoTextHidden)
                ReplaceResourceContent(resources, "assets/ui/logo-text.svg", EmptySvg);
            else if (options.CustomLogoTextPath != null)
                ReplaceResourceContent(resources, "assets/ui/logo-text.svg", File.ReadAllBytes(options.CustomLogoTextPath));
        }

        private static void ReplaceResourceContent(List<UIResource> resources, string resourceFileName, byte[] content)
        {
            var resource = resources.Find(r => r.FileName == resourceFileName);
            if (resource != null)
            {
                resource.Content = content;
            }
        }
    }
}
