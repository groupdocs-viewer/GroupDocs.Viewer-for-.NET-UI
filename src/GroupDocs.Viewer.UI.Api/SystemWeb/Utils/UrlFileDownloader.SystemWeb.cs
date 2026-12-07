using System;
using System.Threading;
using System.Threading.Tasks;

namespace GroupDocs.Viewer.UI.Api.Utils
{
    internal static partial class UrlFileDownloader
    {
        /// <summary>
        /// Not supported on .NET Framework. Its HttpClient can't check the address that a connection goes to,
        /// so a client could reach internal services through the server, e.g. with a host name that resolves to one.
        /// </summary>
        public static Task<(string FileName, byte[] Bytes)> DownloadAsync(
            string url, long? maxFileSize, CancellationToken cancellationToken) =>
            Task.FromException<(string FileName, byte[] Bytes)>(
                new NotSupportedException("Uploading files by URL is not supported on .NET Framework."));
    }
}
