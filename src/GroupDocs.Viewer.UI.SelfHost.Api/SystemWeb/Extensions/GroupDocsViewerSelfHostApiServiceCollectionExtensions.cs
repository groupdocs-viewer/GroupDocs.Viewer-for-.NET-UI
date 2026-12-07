using System;
using GroupDocs.Viewer.UI.Api.Infrastructure;
using GroupDocs.Viewer.UI.SelfHost.Api.Configuration;
using GroupDocs.Viewer.UI.SelfHost.Api.Validation;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection
{
    /// <summary>
    /// Registers the viewer's API in ASP.NET (System.Web) apps, WebForms and MVC alike.
    /// </summary>
    public static class GroupDocsViewerSelfHostApiServiceCollectionExtensions
    {
        /// <summary>
        /// Registers the services of the viewer's API, which renders documents with GroupDocs.Viewer in the app.
        /// Add a storage provider after it, e.g. <c>.AddLocalStorage(Server.MapPath("~/App_Data/Files"))</c>,
        /// and map the API with <c>RouteTable.Routes.MapGroupDocsViewerApi</c>.
        /// </summary>
        /// <param name="services">The app's services, which <c>MapGroupDocsViewerApi</c> gets once they are built.</param>
        /// <param name="setupConfig">Sets the API's configuration, e.g. the viewer type and the license.</param>
        /// <returns>A builder to add the storage and cache providers to.</returns>
        public static GroupDocsViewerUIApiBuilder AddGroupDocsViewerSelfHostApi(this IServiceCollection services,
            Action<Config> setupConfig = null)
        {
            if (services == null)
                throw new ArgumentNullException(nameof(services));

            services.AddGroupDocsViewerSelfHostApiServices(setupConfig);
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IViewerApiStartupCheck, RenderingModeStartupCheck>());

            return new GroupDocsViewerUIApiBuilder(services);
        }
    }
}
