using System;
using System.IO;
using System.Web;
using System.Web.Hosting;

namespace GroupDocs.Viewer.UI.Infrastructure
{
    /// <summary>
    /// Checks that the ASP.NET app can serve the viewer's UI, so a setup that can never work fails at startup.
    /// </summary>
    internal static class SystemWebHost
    {
        public static void EnsureSupported(string uiPath)
        {
            // NOTE: outside ASP.NET, e.g. in tests, there is no pipeline or site to check
            if (!HostingEnvironment.IsHosted)
                return;

            EnsureSupported(HttpRuntime.UsingIntegratedPipeline);

            // NOTE: a path with route parameters, e.g. /{tenant}/viewer, has no single folder to look for
            if (uiPath.IndexOf('{') < 0)
                EnsureNotOnDisk(uiPath, HostingEnvironment.MapPath("~" + uiPath.TrimEnd('/')));
        }

        internal static void EnsureSupported(bool usingIntegratedPipeline)
        {
            if (!usingIntegratedPipeline)
                throw new PlatformNotSupportedException(
                    "The viewer's UI runs in the integrated pipeline of IIS only. " +
                    "Set managedPipelineMode=\"Integrated\" in the application pool of the app.");
        }

        // NOTE: ASP.NET doesn't route the URLs of files and folders that exist, and IIS answers the URLs under
        // the path of the UI's handler in web.config that no route takes with a 500 error
        internal static void EnsureNotOnDisk(string uiPath, string physicalPath)
        {
            if (Directory.Exists(physicalPath) || File.Exists(physicalPath))
                throw new InvalidOperationException(
                    $"The app has a folder or file at {uiPath}, the UIPath of the viewer's UI, so the UI's URLs " +
                    "wouldn't reach it. Rename the folder or file, or set UIPath to another path.");
        }
    }
}
