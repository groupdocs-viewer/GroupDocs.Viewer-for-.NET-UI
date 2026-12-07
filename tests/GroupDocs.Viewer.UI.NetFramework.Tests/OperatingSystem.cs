namespace GroupDocs.Viewer.UI.Api.Tests
{
    /// <summary>
    /// The linked tests call <c>OperatingSystem.IsWindows()</c>, which .NET Framework doesn't have.
    /// Their namespaces are inside this one, so this class takes precedence over <see cref="System.OperatingSystem"/>.
    /// </summary>
    internal static class OperatingSystem
    {
        public static bool IsWindows() => System.Environment.OSVersion.Platform == System.PlatformID.Win32NT;
    }
}
