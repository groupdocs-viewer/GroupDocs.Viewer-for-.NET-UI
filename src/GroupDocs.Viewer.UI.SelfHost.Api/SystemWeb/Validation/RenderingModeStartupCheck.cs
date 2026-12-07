using System;
using GroupDocs.Viewer.UI.Api.Infrastructure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ApiConfig = GroupDocs.Viewer.UI.SelfHost.Api.Configuration.Config;
using UIConfig = GroupDocs.Viewer.UI.Core.Configuration.Config;

namespace GroupDocs.Viewer.UI.SelfHost.Api.Validation
{
    /// <summary>
    /// The check of <c>ConfigurationValidator</c> in ASP.NET Core apps, which <c>MapGroupDocsViewerApi</c> runs
    /// in ASP.NET (System.Web) apps.
    /// </summary>
    internal sealed class RenderingModeStartupCheck : IViewerApiStartupCheck
    {
        private readonly IOptions<ApiConfig> _apiConfig;
        private readonly IOptions<UIConfig> _uiConfig;

        public RenderingModeStartupCheck(IOptions<ApiConfig> apiConfig, IOptions<UIConfig> uiConfig)
        {
            _apiConfig = apiConfig ?? throw new ArgumentNullException(nameof(apiConfig));
            _uiConfig = uiConfig ?? throw new ArgumentNullException(nameof(uiConfig));
        }

        public void Run(ILogger logger) =>
            RenderingModeCheck.Run(_apiConfig.Value, _uiConfig.Value, logger);
    }
}
