using System;
using GroupDocs.Viewer.UI.Api;
using GroupDocs.Viewer.UI.Api.Configuration;
using GroupDocs.Viewer.UI.Api.Configuration.Implementation;
using GroupDocs.Viewer.UI.Api.Utils;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Core.Caching;
using GroupDocs.Viewer.UI.Core.Caching.Implementation;
using GroupDocs.Viewer.UI.Core.FileCaching;
using GroupDocs.Viewer.UI.Core.PageFormatting;
using GroupDocs.Viewer.UI.SelfHost.Api;
using GroupDocs.Viewer.UI.SelfHost.Api.Configuration;
using GroupDocs.Viewer.UI.SelfHost.Api.InternalCaching;
using GroupDocs.Viewer.UI.SelfHost.Api.Licensing;
using GroupDocs.Viewer.UI.SelfHost.Api.Viewers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection
{
    /// <summary>
    /// Registers the services of the self-hosted API that don't depend on the web framework.
    /// <c>AddGroupDocsViewerSelfHostApi</c> adds the framework's own services around them.
    /// </summary>
    internal static class SelfHostApiServiceCollectionExtensions
    {
        internal static IServiceCollection AddGroupDocsViewerSelfHostApiServices(this IServiceCollection services,
            Action<Config> setupConfig)
        {
            var config = new Config();
            setupConfig?.Invoke(config);

            // NOTE: settings are read from IConfiguration when the app registers it, which ASP.NET Core apps always do
            services
                .AddOptions<Config>()
                .Configure<IServiceProvider>((settings, serviceProvider) =>
                {
                    serviceProvider.GetService<IConfiguration>()?.BindSelfHostApiSettings(settings);
                    setupConfig?.Invoke(settings);
                });

            services.AddSingleton<IOptionsProvider, InMemoryOptionsProvider>();
            services.AddTransient<IApiUrlBuilder, ApiUrlBuilder>();
            services.AddSingleton<IViewerLicenseManager, ViewerLicenseManager>();
            services.AddTransient<IFileCache, NoopFileCache>();
            services.AddTransient<IAsyncLock, AsyncDuplicateLock>();
            services.TryAddSingleton<IFileNameResolver, FilePathFileNameResolver>();
            services.TryAddSingleton<IFileTypeResolver, FileExtensionFileTypeResolver>();
            services.TryAddSingleton<IPageFormatter, NoopPageFormatter>();
            services.TryAddSingleton<ISearchTermResolver, SearchTermResolver>();
            services.TryAddSingleton<IErrorMessageProvider, ExceptionMessageProvider>();

            if (config.InternalCacheOptions.IsCacheEnabled)
            {
                services.TryAddSingleton<IMemoryCache, MemoryCache>();
                services.AddOptions<InternalCacheOptions>();
                services.TryAddSingleton<IInternalCache>(factory =>
                {
                    var memoryCache = factory.GetRequiredService<IMemoryCache>();
                    return new InMemoryInternalCache(memoryCache, config.InternalCacheOptions);
                });
            }
            else
            {
                services.TryAddSingleton<IInternalCache, NoopInternalCache>();
            }

            services.AddTransient<HtmlWithEmbeddedResourcesViewer>();
            services.AddTransient<HtmlWithExternalResourcesViewer>();
            services.AddTransient<PngViewer>();
            services.AddTransient<JpgViewer>();
            services.AddTransient<IViewer>(factory =>
            {
                IViewer viewer;
                switch (config.ViewerType)
                {
                    case ViewerType.HtmlWithExternalResources:
                        viewer = factory.GetRequiredService<HtmlWithExternalResourcesViewer>();
                        break;
                    case ViewerType.Png:
                        viewer = factory.GetRequiredService<PngViewer>();
                        break;
                    case ViewerType.Jpg:
                        viewer = factory.GetRequiredService<JpgViewer>();
                        break;
                    default:
                        viewer = factory.GetRequiredService<HtmlWithEmbeddedResourcesViewer>();
                        break;
                }

                return new CachingViewer(
                    viewer,
                    factory.GetRequiredService<IFileCache>(),
                    factory.GetRequiredService<IAsyncLock>()
                );
            });

            return services;
        }
    }
}
