using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Core.Configuration;
using Microsoft.Extensions.Logging;
using ApiConfig = GroupDocs.Viewer.UI.SelfHost.Api.Configuration.Config;
using UIConfig = GroupDocs.Viewer.UI.Core.Configuration.Config;

namespace GroupDocs.Viewer.UI.SelfHost.Api.Validation
{
    /// <summary>
    /// Warns when the UI's rendering mode doesn't match the viewer type of the API. ASP.NET Core apps run it
    /// as a hosted service, ASP.NET (System.Web) apps when they map the API.
    /// </summary>
    internal static class RenderingModeCheck
    {
        public static void Run(ApiConfig apiConfig, UIConfig uiConfig, ILogger logger)
        {
            var expectedRenderingMode = apiConfig.ViewerType.ToRenderingMode();
            var actualRenderingMode = uiConfig.RenderingMode;

            if (expectedRenderingMode != actualRenderingMode)
            {
                logger.LogWarning(
                    "ViewerType is set to {ViewerType} (expects RenderingMode.{ExpectedMode}) but UI RenderingMode is set to {ActualMode}. " +
                    "Set RenderingMode to {CorrectMode} in AddGroupDocsViewerUI() or use viewerType.ToRenderingMode().",
                    apiConfig.ViewerType,
                    GetName(expectedRenderingMode),
                    GetName(actualRenderingMode),
                    GetName(expectedRenderingMode));
            }
        }

        // NOTE: RenderingMode is a class without ToString, so the log would show its type name
        private static string GetName(RenderingMode renderingMode)
        {
            if (renderingMode == RenderingMode.Html)
                return nameof(RenderingMode.Html);
            if (renderingMode == RenderingMode.Image)
                return nameof(RenderingMode.Image);

            return renderingMode?.Value;
        }
    }
}
