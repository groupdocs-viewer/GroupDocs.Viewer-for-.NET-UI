using System.Threading;
using System.Threading.Tasks;

namespace GroupDocs.Viewer.UI.Api.Utils
{
    /// <summary>
    /// Downloads the file of an "upload by URL" request.
    /// </summary>
    internal interface IUrlFileDownloader
    {
        /// <summary>
        /// Downloads a file from a URL that the client sent.
        /// </summary>
        /// <param name="url">The URL to download the file from.</param>
        /// <param name="maxFileSize">The maximum file size in bytes, <c>null</c> for no limit.</param>
        /// <param name="cancellationToken">A token to cancel the download.</param>
        /// <returns>The file name taken from the URL and the file bytes.</returns>
        Task<(string FileName, byte[] Bytes)> DownloadAsync(string url, long? maxFileSize, CancellationToken cancellationToken);
    }
}
