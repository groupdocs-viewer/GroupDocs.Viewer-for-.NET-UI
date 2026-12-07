using System;
using GroupDocs.Viewer.UI.Api.Infrastructure;
using Microsoft.Extensions.Logging;

namespace GroupDocs.Viewer.UI.Api.Handlers
{
    /// <summary>
    /// What the handlers of one <c>MapGroupDocsViewerApi</c> call share.
    /// </summary>
    internal sealed class ViewerApiEndpoint
    {
        public ViewerApiEndpoint(IServiceProvider services, ILogger logger)
        {
            Services = services ?? throw new ArgumentNullException(nameof(services));
            Logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// The app's services, which the handlers create a scope of for every request.
        /// </summary>
        public IServiceProvider Services { get; }

        public ILogger Logger { get; }

        public AuthorizationRules Authorization { get; } = new AuthorizationRules();
    }
}
