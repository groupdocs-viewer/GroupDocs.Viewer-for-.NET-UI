using GroupDocs.Viewer.UI.Core.Configuration;
using Microsoft.Extensions.Configuration;
using System;

namespace Microsoft.Extensions.DependencyInjection
{
    public static class ServiceCollectionExtensions
    {
        public static GroupDocsViewerUIBuilder AddGroupDocsViewerUI(this IServiceCollection services,
            Action<Config> setupConfig = null)
        {
            // NOTE: settings are read from IConfiguration when the app registers it, which ASP.NET Core apps always do
            services
                .AddOptions<Config>()
                .Configure<IServiceProvider>((config, serviceProvider) =>
                {
                    serviceProvider.GetService<IConfiguration>()?.BindUISettings(config);
                    setupConfig?.Invoke(config);
                });

            return new GroupDocsViewerUIBuilder(services);
        }
    }
}