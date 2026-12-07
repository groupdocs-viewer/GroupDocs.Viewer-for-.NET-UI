using Microsoft.Extensions.Logging;

namespace GroupDocs.Viewer.UI.Api.Infrastructure
{
    /// <summary>
    /// A check of the app's setup that <c>MapGroupDocsViewerApi</c> runs, for a mistake that doesn't stop the API
    /// from working, such as a rendering mode that doesn't match the viewer type. The API packages register their checks;
    /// in ASP.NET Core apps the same checks run as hosted services.
    /// </summary>
    internal interface IViewerApiStartupCheck
    {
        void Run(ILogger logger);
    }
}
