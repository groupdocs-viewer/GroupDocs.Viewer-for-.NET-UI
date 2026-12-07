using GroupDocs.Viewer.UI;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Core.Configuration;
using GroupDocs.Viewer.UI.Endpoints;
using GroupDocs.Viewer.UI.Handlers;
using GroupDocs.Viewer.UI.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using UIOptions = GroupDocs.Viewer.UI.Configuration.Options;

namespace System.Web.Routing
{
    /// <summary>
    /// Maps the viewer's UI in ASP.NET (System.Web) apps, WebForms and MVC alike.
    /// </summary>
    public static class GroupDocsViewerUIRouteCollectionExtensions
    {
        // NOTE: the data token of the routes that MapGroupDocsViewerApi maps
        private const string ApiRouteDataToken = "GroupDocs.Viewer.UI.Api";

        /// <summary>
        /// Maps the viewer's UI at <see cref="UIOptions.UIPath"/>, e.g. /viewer. Call it in Application_Start.
        /// </summary>
        /// <remarks>
        /// IIS serves URLs that end in a file extension, such as /viewer/main.js, as static files. Add a handler
        /// for the UI's path to web.config, which NuGet adds to packages.config projects:
        /// <code>
        /// &lt;system.webServer&gt;
        ///   &lt;handlers&gt;
        ///     &lt;remove name="GroupDocsViewerUI" /&gt;
        ///     &lt;add name="GroupDocsViewerUI" path="viewer/*" verb="GET,HEAD"
        ///          type="System.Web.Handlers.TransferRequestHandler" preCondition="integratedMode,runtimeVersionv4.0" /&gt;
        ///   &lt;/handlers&gt;
        /// &lt;/system.webServer&gt;
        /// </code>
        /// Or set UIPath to a path that ends in .ashx, such as /viewer.ashx, which needs no handler.
        /// </remarks>
        /// <param name="routes">The app's routes, <see cref="RouteTable.Routes"/>.</param>
        /// <param name="services">The services built after AddGroupDocsViewerUI.</param>
        /// <param name="setupOptions">Sets the UI's options.</param>
        /// <returns>A builder that sets who can open the UI.</returns>
        /// <example>
        /// <code>
        /// RouteTable.Routes.MapGroupDocsViewerUI(services, options =>
        /// {
        ///     options.UIPath = "/viewer";
        ///     options.ApiEndpoint = "/viewer-api";
        /// });
        /// </code>
        /// </example>
        public static GroupDocsViewerUIRouteBuilder MapGroupDocsViewerUI(this RouteCollection routes,
            IServiceProvider services, Action<UIOptions> setupOptions = null)
        {
            if (routes == null)
                throw new ArgumentNullException(nameof(routes));
            if (services == null)
                throw new ArgumentNullException(nameof(services));

            var options = new UIOptions();
            setupOptions?.Invoke(options);

            EnsureValidOptions(options);
            SystemWebHost.EnsureSupported(options.UIPath);

            var config = services.GetRequiredService<IOptions<Config>>().Value;
            var catalog = UIResourceCatalog.Create(
                new UIEmbeddedResourcesReader(typeof(UIResource).Assembly), options, config);

            var endpoint = new ViewerUIEndpoint(catalog, options);
            var route = new ViewerUIRoute(options.UIPath, new ViewerUIRouteHandler(endpoint));

            // NOTE: before the app's routes, e.g. MVC's {controller}/{action}/{id}, which would take the UI's URLs,
            // and after the API's routes, which may be under UIPath
            using (routes.GetWriteLock())
                routes.Insert(CountLeadingApiRoutes(routes), route);

            return new GroupDocsViewerUIRouteBuilder(endpoint.Authorization);
        }

        private static void EnsureValidOptions(UIOptions options)
        {
            if (string.IsNullOrEmpty(options.UIPath) || !options.UIPath.StartsWith("/", StringComparison.Ordinal))
                throw new ArgumentException(
                    "The value for customized path can't be null and need to start with / character.",
                    nameof(UIOptions.UIPath));

            // NOTE: the UI's route takes every URL under UIPath
            if (options.UIPath.Trim('/').Length == 0)
                throw new ArgumentException(
                    "The viewer's UI can't be mapped at the root of the app. Set UIPath to a path such as /viewer.",
                    nameof(UIOptions.UIPath));

            if (string.IsNullOrEmpty(options.ApiEndpoint))
                throw new ArgumentException("The value can't be null or empty.", nameof(UIOptions.ApiEndpoint));
        }

        private static int CountLeadingApiRoutes(RouteCollection routes)
        {
            var count = 0;
            while (count < routes.Count && routes[count] is Route route
                && route.DataTokens != null && route.DataTokens.ContainsKey(ApiRouteDataToken))
            {
                count++;
            }

            return count;
        }
    }
}
