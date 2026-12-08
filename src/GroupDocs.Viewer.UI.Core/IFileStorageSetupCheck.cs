namespace GroupDocs.Viewer.UI.Core
{
    /// <summary>
    /// Implemented by an <see cref="IFileStorage"/> to report a mistake in its setup that stops the viewer from working,
    /// such as a storage folder that doesn't exist. When the app starts, <c>MapGroupDocsViewerApi</c> throws on a problem
    /// in ASP.NET (System.Web) apps, and a hosted service logs it as a warning in ASP.NET Core apps. Both ask the storage
    /// that requests get, so a storage replaced by a later registration isn't checked.
    /// </summary>
    internal interface IFileStorageSetupCheck
    {
        /// <returns>What is wrong and how to fix it, for the app's developer, or <c>null</c> when nothing is.</returns>
        string FindProblem();
    }
}
