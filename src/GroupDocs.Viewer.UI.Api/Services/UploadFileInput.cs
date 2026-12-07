using System;
using System.Threading;
using System.Threading.Tasks;

namespace GroupDocs.Viewer.UI.Api.Services
{
    /// <summary>
    /// The form of an upload-file request, read by the web framework that received the request.
    /// </summary>
    internal sealed class UploadFileInput
    {
        /// <summary>
        /// The URL to download the file from, or empty to save the uploaded file.
        /// </summary>
        public string Url { get; set; }

        /// <summary>
        /// Whether to replace a file of the same name.
        /// </summary>
        public bool Rewrite { get; set; }

        /// <summary>
        /// The largest request body the server accepts, in bytes, or <c>null</c> for no limit.
        /// A file uploaded by URL can't be larger than a file uploaded directly.
        /// </summary>
        public long? MaxFileSize { get; set; }

        /// <summary>
        /// Reads the uploaded file: its name as the client sent it, which may contain a path, and its bytes.
        /// </summary>
        public Func<CancellationToken, Task<(string FileName, byte[] Bytes)>> ReadFileAsync { get; set; }
    }
}
