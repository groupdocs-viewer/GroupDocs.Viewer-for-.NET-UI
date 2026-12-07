using System.Text;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Core.Entities;

namespace GroupDocs.Viewer.UI.Api.Tests.Golden
{
    /// <summary>
    /// The documents of the golden cases. <see cref="ProtectedFile"/> opens with the password "secret",
    /// <see cref="MissingFile"/> doesn't exist, every other file has two pages.
    /// </summary>
    public sealed class GoldenViewer : IViewer
    {
        public const string ProtectedFile = "protected.docx";
        public const string MissingFile = "missing.docx";

        public string PageExtension => ".html";

        public string ThumbExtension => ".png";

        public Page CreatePage(int pageNumber, byte[] data) => new HtmlPage(pageNumber, data);

        public Thumb CreateThumb(int pageNumber, byte[] data) => new GoldenThumb(pageNumber, data);

        public Task<DocumentInfo> GetDocumentInfoAsync(FileCredentials fileCredentials, CancellationToken cancellationToken = default)
        {
            Open(fileCredentials);

            return Task.FromResult(new DocumentInfo
            {
                FileType = "docx",
                PrintAllowed = true,
                Pages = new[]
                {
                    new PageInfo { Number = 1, Width = 800, Height = 600 },
                    new PageInfo { Number = 2, Width = 600, Height = 800 },
                }
            });
        }

        public Task<Page> GetPageAsync(FileCredentials fileCredentials, int pageNumber, CancellationToken cancellationToken = default)
        {
            Open(fileCredentials);

            return Task.FromResult(CreatePage(pageNumber, Encoding.UTF8.GetBytes($"<p>Page {pageNumber} &amp; Ünïcödé</p>")));
        }

        public Task<Thumb> GetThumbAsync(FileCredentials fileCredentials, int pageNumber, CancellationToken cancellationToken = default)
        {
            Open(fileCredentials);

            return Task.FromResult(CreateThumb(pageNumber, Encoding.ASCII.GetBytes($"PNG thumb {pageNumber}")));
        }

        public async Task<Pages> GetPagesAsync(FileCredentials fileCredentials, int[] pageNumbers, CancellationToken cancellationToken = default)
        {
            var pages = new Pages();
            foreach (var pageNumber in pageNumbers)
                pages.Add(await GetPageAsync(fileCredentials, pageNumber, cancellationToken));

            return pages;
        }

        public async Task<Thumbs> GetThumbsAsync(FileCredentials fileCredentials, int[] pageNumbers, CancellationToken cancellationToken = default)
        {
            var thumbs = new Thumbs();
            foreach (var pageNumber in pageNumbers)
                thumbs.Add(await GetThumbAsync(fileCredentials, pageNumber, cancellationToken));

            return thumbs;
        }

        public Task<byte[]> GetPdfAsync(FileCredentials fileCredentials, CancellationToken cancellationToken = default)
        {
            Open(fileCredentials);

            return Task.FromResult(Encoding.ASCII.GetBytes("%PDF-1.7 golden"));
        }

        public Task<byte[]> GetPageResourceAsync(FileCredentials fileCredentials, int pageNumber, string resourceName, CancellationToken cancellationToken = default)
        {
            Open(fileCredentials);

            return Task.FromResult(resourceName == "style.css"
                ? Encoding.UTF8.GetBytes("p { color: red; }")
                : Array.Empty<byte>());
        }

        private static void Open(FileCredentials fileCredentials)
        {
            switch (fileCredentials.FilePath)
            {
                case ProtectedFile when string.IsNullOrEmpty(fileCredentials.Password):
                    throw new Exception("Password is required to open the document.");
                case ProtectedFile when fileCredentials.Password != "secret":
                    throw new Exception("Specified password is incorrect.");
                case MissingFile:
                    var serverPath = Path.Combine(Path.GetTempPath(), "Files", MissingFile);
                    throw new FileNotFoundException($"Could not find file '{serverPath}'.", serverPath);
            }
        }

        private sealed class GoldenThumb : Thumb
        {
            public GoldenThumb(int pageNumber, byte[] thumbData) : base(pageNumber, thumbData)
            {
            }

            public override string Extension => ".png";

            public override string ContentType => "image/png";
        }
    }

    /// <summary>
    /// The storage of the golden cases. It lists a folder and a file whose names need escaping in URLs and HTML,
    /// and it saves a file without replacing the existing one by adding " (1)" to its name.
    /// </summary>
    public sealed class GoldenFileStorage : IFileStorage
    {
        public Task<IEnumerable<FileSystemEntry>> ListDirsAndFilesAsync(string dirPath, CancellationToken cancellationToken = default) =>
            Task.FromResult<IEnumerable<FileSystemEntry>>(new[]
            {
                FileSystemEntry.Directory("Ünïcödé 文件", "Ünïcödé 文件", 0),
                FileSystemEntry.File("a+b & c <d>.docx", "a+b & c <d>.docx", 3),
            });

        public Task<byte[]> ReadFileAsync(string filePath, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Stream> ReadFileStreamAsync(string filePath, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<string> WriteFileAsync(string fileName, byte[] bytes, bool rewrite, CancellationToken cancellationToken = default) =>
            Task.FromResult(rewrite
                ? fileName
                : $"{Path.GetFileNameWithoutExtension(fileName)} (1){Path.GetExtension(fileName)}");
    }
}
