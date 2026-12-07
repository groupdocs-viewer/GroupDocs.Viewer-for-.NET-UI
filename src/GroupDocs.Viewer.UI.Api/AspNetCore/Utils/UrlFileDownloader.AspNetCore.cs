using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace GroupDocs.Viewer.UI.Api.Utils
{
    internal static partial class UrlFileDownloader
    {
        private static readonly HttpClient HttpClient = CreateHttpClient();

        /// <summary>
        /// Downloads a file from an absolute HTTP or HTTPS URL.
        /// </summary>
        /// <param name="url">The URL to download the file from.</param>
        /// <param name="maxFileSize">The maximum file size in bytes, <c>null</c> for no limit.</param>
        /// <param name="cancellationToken">A token to cancel the download.</param>
        public static async Task<(string FileName, byte[] Bytes)> DownloadAsync(
            string url, long? maxFileSize, CancellationToken cancellationToken)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("Only absolute HTTP and HTTPS URLs can be uploaded.");

            using var response = await HttpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            if (response.Content.Headers.ContentLength > maxFileSize)
                throw CreateFileTooLargeException();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var bytes = await ReadAllBytesAsync(stream, maxFileSize, cancellationToken);

            return (Path.GetFileName(uri.LocalPath), bytes);
        }

        private static HttpClient CreateHttpClient()
        {
            var handler = new SocketsHttpHandler
            {
                // NOTE: through a proxy the connection goes to the proxy, so the target address couldn't be checked
                UseProxy = false,
                MaxAutomaticRedirections = 5,
                PooledConnectionLifetime = TimeSpan.FromMinutes(1),
                // NOTE: every connection, including the ones made for redirects, goes through this check
                ConnectCallback = ConnectToPublicAddressAsync
            };

            var httpClient = new HttpClient(handler);
            httpClient.DefaultRequestHeaders.Add("User-Agent", "Other");

            return httpClient;
        }

        // Resolves the host and connects to the addresses that passed the check,
        // so DNS can't return a different, internal, address for the actual connection
        private static async ValueTask<Stream> ConnectToPublicAddressAsync(
            SocketsHttpConnectionContext context, CancellationToken cancellationToken)
        {
            var host = context.DnsEndPoint.Host;
            var addresses = IPAddress.TryParse(host, out var address)
                ? new[] { address }
                : await Dns.GetHostAddressesAsync(host, cancellationToken);
            var publicAddresses = addresses.Where(IsPublicAddress).ToArray();

            if (publicAddresses.Length == 0)
                throw new HttpRequestException("Uploading files from internal network addresses is not allowed.");

            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(publicAddresses, context.DnsEndPoint.Port, cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }
    }
}
