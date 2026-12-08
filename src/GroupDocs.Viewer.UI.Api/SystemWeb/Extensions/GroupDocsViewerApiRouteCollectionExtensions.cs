using GroupDocs.Viewer.UI.Api;
using GroupDocs.Viewer.UI.Api.Configuration;
using GroupDocs.Viewer.UI.Api.Endpoints;
using GroupDocs.Viewer.UI.Api.Handlers;
using GroupDocs.Viewer.UI.Api.Infrastructure;
using GroupDocs.Viewer.UI.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ApiOptions = GroupDocs.Viewer.UI.Api.Configuration.Options;

namespace System.Web.Routing
{
    /// <summary>
    /// Maps the viewer's API in ASP.NET (System.Web) apps, WebForms and MVC alike.
    /// </summary>
    public static class GroupDocsViewerApiRouteCollectionExtensions
    {
        /// <summary>
        /// Maps the viewer's API at <see cref="ApiOptions.ApiPath"/>, e.g. /viewer-api/view-data.
        /// Call it in Application_Start.
        /// </summary>
        /// <param name="routes">The app's routes, <see cref="RouteTable.Routes"/>.</param>
        /// <param name="services">The services built after AddGroupDocsViewerSelfHostApi and a storage provider.</param>
        /// <param name="setupOptions">Sets the API's options.</param>
        /// <returns>A builder that sets who can use the API.</returns>
        /// <example>
        /// <code>
        /// RouteTable.Routes.MapGroupDocsViewerApi(services, options => options.ApiPath = "/viewer-api");
        /// </code>
        /// </example>
        public static GroupDocsViewerApiRouteBuilder MapGroupDocsViewerApi(this RouteCollection routes,
            IServiceProvider services, Action<ApiOptions> setupOptions = null)
        {
            if (routes == null)
                throw new ArgumentNullException(nameof(routes));
            if (services == null)
                throw new ArgumentNullException(nameof(services));

            var options = new ApiOptions();
            setupOptions?.Invoke(options);

            EnsureValidApiOptions(options);
            SystemWebHost.EnsureSupported();
            EnsureFileStorageIsRegistered(services);
            EnsureFileStorageIsSetUp(services);

            // NOTE: like MapGroupDocsViewerApi in ASP.NET Core apps, which gives the options to the URL builder
            services.GetService<IOptionsProvider>()?.SetOptions(options);

            var logger = services.GetService<ILoggerFactory>()?.CreateLogger(typeof(ViewerApiHttpHandler).FullName)
                ?? NullLogger.Instance;

            foreach (var check in services.GetServices<IViewerApiStartupCheck>())
                check.Run(logger);

            var endpoint = new ViewerApiEndpoint(services, logger);
            var route = new ViewerApiRoute(options.ApiPath, new ViewerApiRouteHandler(endpoint));

            // NOTE: first, so that the app's routes, e.g. MVC's {controller}/{action}/{id}, don't take the API's URLs
            using (routes.GetWriteLock())
                routes.Insert(0, route);

            return new GroupDocsViewerApiRouteBuilder(endpoint.Authorization);
        }

        private static void EnsureValidApiOptions(ApiOptions options)
        {
            if (string.IsNullOrEmpty(options.ApiPath) || !options.ApiPath.StartsWith("/", StringComparison.Ordinal))
                throw new ArgumentException(
                    "The value for customized path can't be null and need to start with / character.",
                    nameof(ApiOptions.ApiPath));
        }

        // NOTE: ASP.NET Core apps get a warning from a hosted service; here the API would fail every request
        private static void EnsureFileStorageIsRegistered(IServiceProvider services)
        {
            bool isRegistered;

            var serviceInfo = services.GetService<IServiceProviderIsService>();
            if (serviceInfo != null)
            {
                isRegistered = serviceInfo.IsService(typeof(IFileStorage));
            }
            else
            {
                using (var scope = services.CreateScope())
                    isRegistered = scope.ServiceProvider.GetService<IFileStorage>() != null;
            }

            if (!isRegistered)
                throw new InvalidOperationException(
                    "No IFileStorage implementation is registered. Add a storage provider after " +
                    "AddGroupDocsViewerSelfHostApi(), e.g. .AddLocalStorage(Server.MapPath(\"~/App_Data/Files\")).");
        }

        // NOTE: ASP.NET Core apps get a warning from a hosted service. Here an exception shows the problem to the
        // developer even when the app doesn't log, and a missing folder fails the listing and uploads anyway.
        private static void EnsureFileStorageIsSetUp(IServiceProvider services)
        {
            using (var scope = services.CreateScope())
            {
                if (scope.ServiceProvider.GetService<IFileStorage>() is not IFileStorageSetupCheck check)
                    return;

                var problem = check.FindProblem();
                if (problem != null)
                    // NOTE: ASP.NET answers every request with this error until the app restarts, the fix made or not
                    throw new InvalidOperationException(problem + " Then restart the app.");
            }
        }
    }
}
