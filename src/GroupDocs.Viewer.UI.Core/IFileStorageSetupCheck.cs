namespace GroupDocs.Viewer.UI.Core
{
    /// <summary>
    /// Implemented by an <see cref="IFileStorage"/> to report a mistake in its setup that stops the viewer from working,
    /// such as a storage folder that doesn't exist. When the app starts, the problem is logged as a warning: by
    /// <c>MapGroupDocsViewerApi</c> in ASP.NET (System.Web) apps, and by a hosted service in ASP.NET Core apps. Both ask
    /// the storage that requests get, so a storage replaced by a later registration isn't checked.
    /// </summary>
    internal interface IFileStorageSetupCheck
    {
        /// <returns>What is wrong and how to fix it, for the app's developer, or <c>null</c> when nothing is.</returns>
        string FindProblem();
    }
}
