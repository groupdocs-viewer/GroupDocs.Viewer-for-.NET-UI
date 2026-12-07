using System;
using System.Web;
using System.Web.Configuration;
using System.Web.Hosting;

namespace GroupDocs.Viewer.UI.Api.Infrastructure
{
    /// <summary>
    /// Checks that the ASP.NET app can run the viewer's API, so a setup that can never work fails at startup.
    /// </summary>
    internal static class SystemWebHost
    {
        private const string TaskFriendlySynchronizationContextSetting = "aspnet:UseTaskFriendlySynchronizationContext";

        public static void EnsureSupported()
        {
            // NOTE: outside ASP.NET, e.g. in tests, there is no pipeline to check
            if (!HostingEnvironment.IsHosted)
                return;

            EnsureSupported(HttpRuntime.UsingIntegratedPipeline, UsesTaskFriendlySynchronizationContext());
        }

        internal static void EnsureSupported(bool usingIntegratedPipeline, bool usesTaskFriendlySynchronizationContext)
        {
            if (!usingIntegratedPipeline)
                throw new PlatformNotSupportedException(
                    "The viewer's API runs in the integrated pipeline of IIS only. " +
                    "Set managedPipelineMode=\"Integrated\" in the application pool of the app.");

            if (!usesTaskFriendlySynchronizationContext)
                throw new InvalidOperationException(
                    "The viewer's API handles requests asynchronously, which needs the request handling of ASP.NET 4.5 or later. " +
                    "Set <httpRuntime targetFramework=\"4.6.2\" />, or the version the app targets, in web.config, " +
                    $"and remove the {TaskFriendlySynchronizationContextSetting} setting from appSettings if it is false.");
        }

        // NOTE: how ASP.NET picks its synchronization context: the setting when present, otherwise the target framework
        private static bool UsesTaskFriendlySynchronizationContext() =>
            bool.TryParse(WebConfigurationManager.AppSettings[TaskFriendlySynchronizationContextSetting], out var value)
                ? value
                : HttpRuntime.TargetFramework >= new Version(4, 5);
    }
}
