using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ApiConfig = GroupDocs.Viewer.UI.SelfHost.Api.Configuration.Config;
using UIConfig = GroupDocs.Viewer.UI.Core.Configuration.Config;

namespace GroupDocs.Viewer.UI.SelfHost.Api.Validation
{
    public class ConfigurationValidator : IHostedService
    {
        private readonly IOptions<ApiConfig> _apiConfig;
        private readonly IOptions<UIConfig> _uiConfig;
        private readonly ILogger<ConfigurationValidator> _logger;

        public ConfigurationValidator(
            IOptions<ApiConfig> apiConfig,
            IOptions<UIConfig> uiConfig,
            ILogger<ConfigurationValidator> logger)
        {
            _apiConfig = apiConfig;
            _uiConfig = uiConfig;
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            RenderingModeCheck.Run(_apiConfig.Value, _uiConfig.Value, _logger);

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
