using System.Text;
using System.Text.Json;
using GroupDocs.Viewer.UI.Api.Models;
using GroupDocs.Viewer.UI.Api.Services;
using GroupDocs.Viewer.UI.Api.Utils;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Core.Configuration;
using GroupDocs.Viewer.UI.Core.Entities;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace GroupDocs.Viewer.UI.Api.Tests.Services
{
    /// <summary>
    /// The API logic that the ASP.NET Core controller and the ASP.NET (System.Web) handler share.
    /// These tests use no web framework types, so they also run on .NET Framework.
    /// </summary>
    public class ViewerApiServiceTests
    {
        private readonly Mock<IViewer> _viewer = new Mock<IViewer>();
        private readonly Mock<IFileStorage> _storage = new Mock<IFileStorage>();
        private readonly FakeUrlFileDownloader _downloader = new FakeUrlFileDownloader();
        private readonly Mock<IApiUrlBuilder> _urls = new Mock<IApiUrlBuilder>();
        private readonly ListLogger _logger = new ListLogger();
        private readonly List<string> _errorContextApiMethods = new List<string>();
        private readonly Config _config = new Config();

        public ViewerApiServiceTests()
        {
            _viewer.Setup(viewer => viewer.PageExtension).Returns(".html");
            _viewer.Setup(viewer => viewer.ThumbExtension).Returns(".png");
            _viewer
                .Setup(viewer => viewer.GetDocumentInfoAsync(It.IsAny<FileCredentials>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DocumentInfo
                {
                    FileType = "docx",
                    PrintAllowed = true,
                    Pages = new[]
                    {
                        new PageInfo { Number = 1, Width = 800, Height = 600 },
                        new PageInfo { Number = 2, Width = 600, Height = 800 },
                    }
                });
            _viewer
                .Setup(viewer => viewer.GetPagesAsync(It.IsAny<FileCredentials>(), It.IsAny<int[]>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Pages());

            _urls.Setup(urls => urls.BuildPageUrl(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>()))
                .Returns((string _, int page, string _) => $"page-{page}");
            _urls.Setup(urls => urls.BuildThumbUrl(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>()))
                .Returns((string _, int page, string _) => $"thumb-{page}");
            _urls.Setup(urls => urls.BuildPdfUrl(It.IsAny<string>()))
                .Returns((string file) => $"pdf-{file}");
        }

        [Fact]
        public async Task ListDirAsync_WhenBrowsingIsDisabled_ShouldReturnErrorWithoutListingFiles()
        {
            _config.EnableFileBrowser = false;

            var result = await CreateService().ListDirAsync(new ListDirRequest(), CancellationToken.None);

            AssertText(result, 500, "Browsing files is disabled.");
            _storage.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task ListDirAsync_WithoutRequestBody_ShouldReturnBadRequest()
        {
            var result = await CreateService().ListDirAsync(null!, CancellationToken.None);

            AssertText(result, 400, "Request body is missing or is not valid JSON.");
        }

        [Fact]
        public async Task ListDirAsync_ShouldListFolderWithRequestCancellationToken()
        {
            using var cancellation = new CancellationTokenSource();
            _storage
                .Setup(storage => storage.ListDirsAndFilesAsync("sub", cancellation.Token))
                .ReturnsAsync(new[] { FileSystemEntry.File("a.docx", "sub/a.docx", 3) });

            var result = await CreateService().ListDirAsync(new ListDirRequest { Path = "sub" }, cancellation.Token);

            Assert.Equal("""[{"path":"sub/a.docx","name":"sub/a.docx","isDir":false,"size":3}]""", AssertJson(result, 200));
        }

        [Fact]
        public async Task ListDirAsync_WhenStorageFails_ShouldLogAndReturnErrorMessage()
        {
            _storage
                .Setup(storage => storage.ListDirsAndFilesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new UnauthorizedAccessException("Access to the path 'C:\\srv\\Files' is denied."));

            var result = await CreateService().ListDirAsync(new ListDirRequest(), CancellationToken.None);

            AssertText(result, 500, "Access to the file or folder is denied.");
            Assert.Equal(new[] { ApiNames.API_METHOD_LIST_DIR }, _errorContextApiMethods);
            Assert.Equal("Failed to load file tree.", Assert.Single(_logger.Errors));
        }

        [Theory]
        [InlineData(null, "Password Required")]
        [InlineData("", "Password Required")]
        [InlineData("wrong", "Incorrect Password")]
        public async Task ViewDataAsync_WhenPasswordIsWrong_ShouldReturnForbiddenJson(string? password, string message)
        {
            _viewer
                .Setup(viewer => viewer.GetDocumentInfoAsync(It.IsAny<FileCredentials>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Password is required to open the document."));

            var result = await CreateService().ViewDataAsync(
                new ViewDataRequest { File = "protected.docx", Password = password! }, CancellationToken.None);

            Assert.Equal($$"""{"error":"{{message}}"}""", AssertJson(result, 403));
            Assert.Empty(_logger.Errors);
        }

        // A missing file whose name mentions a password is not a password-protected file
        [Fact]
        public async Task ViewDataAsync_WhenFileIsNotFound_ShouldReturnFileNameOnly()
        {
            var serverFilePath = Path.GetFullPath(Path.Combine("srv", "Files", "password-report.docx"));
            _viewer
                .Setup(viewer => viewer.GetDocumentInfoAsync(It.IsAny<FileCredentials>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new FileNotFoundException($"Could not find file '{serverFilePath}'.", serverFilePath));

            var result = await CreateService().ViewDataAsync(new ViewDataRequest { File = "password-report.docx" }, CancellationToken.None);

            AssertText(result, 500, "File 'password-report.docx' was not found.");
            Assert.Equal(new[] { ApiNames.API_METHOD_VIEW_DATA }, _errorContextApiMethods);
            Assert.Equal("Failed to read document description.", Assert.Single(_logger.Errors));
        }

        [Fact]
        public async Task ViewDataAsync_WithoutFile_ShouldReturnBadRequestWithoutOpeningFile()
        {
            var result = await CreateService().ViewDataAsync(new ViewDataRequest(), CancellationToken.None);

            AssertText(result, 400, "File is required.");
            _viewer.Verify(viewer => viewer.GetDocumentInfoAsync(It.IsAny<FileCredentials>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ViewDataAsync_ShouldCreatePreloadedPagesAndDescribeTheOthers()
        {
            _config.PreloadPages = 1;

            var result = await CreateService().ViewDataAsync(
                new ViewDataRequest { File = "docs/report.docx", FileType = "docx", Password = "secret" }, CancellationToken.None);

            Assert.Equal(
                """{"file":"docs/report.docx","fileType":"docx","fileName":"report.docx","canPrint":true,"searchTerm":"term","pages":[{"number":1,"width":800,"height":600,"pageUrl":"page-1","thumbUrl":"thumb-1"},{"number":2,"width":600,"height":800,"pageUrl":null,"thumbUrl":null}]}""",
                AssertJson(result, 200));
            _viewer.Verify(viewer => viewer.GetPagesAsync(
                It.Is<FileCredentials>(file => file.FilePath == "docs/report.docx" && file.FileType == "docx" && file.Password == "secret"),
                new[] { 1 }, It.IsAny<CancellationToken>()));
        }

        [Fact]
        public async Task ViewDataAsync_InImageMode_ShouldNotLinkThumbnails()
        {
            _config.RenderingMode = RenderingMode.Image;

            var result = await CreateService().ViewDataAsync(new ViewDataRequest { File = "report.docx" }, CancellationToken.None);

            var response = Assert.IsType<ViewDataResponse>(result.Value);
            Assert.All(response.Pages, page => Assert.Null(page.ThumbUrl));
        }

        [Fact]
        public async Task CreatePagesAsync_ShouldReturnRequestedPagesOnly()
        {
            var result = await CreateService().CreatePagesAsync(
                new CreatePagesRequest { File = "report.docx", Pages = new[] { 2 } }, CancellationToken.None);

            Assert.Equal("""[{"number":2,"width":600,"height":800,"pageUrl":"page-2","thumbUrl":"thumb-2"}]""", AssertJson(result, 200));
        }

        [Fact]
        public async Task CreatePdfAsync_ShouldReturnPdfUrl()
        {
            var result = await CreateService().CreatePdfAsync(new CreatePdfRequest { File = "report.docx" }, CancellationToken.None);

            Assert.Equal("""{"pdfUrl":"pdf-report.docx"}""", AssertJson(result, 200));
        }

        [Fact]
        public async Task CreatePdfAsync_WhenPdfAndPrintAreDisabled_ShouldReturnError()
        {
            _config.EnableDownloadPdf = false;
            _config.EnablePrint = false;

            var result = await CreateService().CreatePdfAsync(new CreatePdfRequest { File = "report.docx" }, CancellationToken.None);

            AssertText(result, 500, "Creating PDF files is disabled.");
        }

        [Fact]
        public async Task GetPageAsync_ShouldReturnPageWithItsContentType()
        {
            var pageData = Encoding.UTF8.GetBytes("<p>Page 2</p>");
            _viewer
                .Setup(viewer => viewer.GetPageAsync(It.Is<FileCredentials>(file => file.FilePath == "report.docx"), 2, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HtmlPage(2, pageData));

            var result = await CreateService().GetPageAsync(new GetPageRequest { File = "report.docx", Page = 2 }, CancellationToken.None);

            AssertFile(result, pageData, "text/html", null);
        }

        [Fact]
        public async Task GetPdfAsync_ShouldReturnPdfToDownload()
        {
            var pdf = Encoding.ASCII.GetBytes("%PDF");
            _viewer
                .Setup(viewer => viewer.GetPdfAsync(It.IsAny<FileCredentials>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(pdf);

            var result = await CreateService().GetPdfAsync(new GetPdfRequest { File = "docs/report.docx" }, CancellationToken.None);

            AssertFile(result, pdf, "application/pdf", "report.pdf");
        }

        [Theory]
        [InlineData("")]
        [InlineData("../style.css")]
        [InlineData("sub\\style.css")]
        public async Task GetResourceAsync_WithPathInResourceName_ShouldReturnNotFoundWithoutOpeningFile(string resource)
        {
            var result = await CreateService().GetResourceAsync(
                new GetResourceRequest { File = "report.docx", Page = 1, Resource = resource }, CancellationToken.None);

            AssertText(result, 404, "Resource was not found");
            _viewer.Verify(viewer => viewer.GetPageResourceAsync(
                It.IsAny<FileCredentials>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetResourceAsync_WhenResourceIsEmpty_ShouldReturnNotFound()
        {
            _viewer
                .Setup(viewer => viewer.GetPageResourceAsync(It.IsAny<FileCredentials>(), 1, "font.woff", It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<byte>());

            var result = await CreateService().GetResourceAsync(
                new GetResourceRequest { File = "report.docx", Page = 1, Resource = "font.woff" }, CancellationToken.None);

            AssertText(result, 404, "Resource font.woff was not found");
        }

        [Fact]
        public async Task GetResourceAsync_ShouldReturnResourceWithContentTypeFromItsName()
        {
            var css = Encoding.UTF8.GetBytes("p { color: red; }");
            _viewer
                .Setup(viewer => viewer.GetPageResourceAsync(It.IsAny<FileCredentials>(), 1, "style.css", It.IsAny<CancellationToken>()))
                .ReturnsAsync(css);

            var result = await CreateService().GetResourceAsync(
                new GetResourceRequest { File = "report.docx", Page = 1, Resource = "style.css" }, CancellationToken.None);

            AssertFile(result, css, "text/css", null);
        }

        [Fact]
        public async Task UploadFileAsync_WhenUploadIsDisabled_ShouldNotReadRequest()
        {
            _config.EnableFileUpload = false;
            var inputRead = false;

            var result = await CreateService().UploadFileAsync(_ =>
            {
                inputRead = true;
                return Task.FromResult(new UploadFileInput());
            }, CancellationToken.None);

            AssertText(result, 500, "Uploading files is disabled.");
            Assert.False(inputRead);
        }

        // E.g. System.Web throws "Maximum request length exceeded." when the form is read
        [Fact]
        public async Task UploadFileAsync_WhenRequestCannotBeRead_ShouldLogAndReturnErrorMessage()
        {
            var result = await CreateService().UploadFileAsync(
                _ => throw new InvalidOperationException("Maximum request length exceeded."), CancellationToken.None);

            AssertText(result, 500, "Maximum request length exceeded.");
            Assert.Equal(new[] { ApiNames.API_METHOD_UPLOAD_FILE }, _errorContextApiMethods);
            Assert.Equal("Failed to upload document.", Assert.Single(_logger.Errors));
            _storage.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task UploadFileAsync_WithFile_ShouldSaveFileUnderItsNameWithoutPath()
        {
            var bytes = Encoding.UTF8.GetBytes("hello");
            _storage
                .Setup(storage => storage.WriteFileAsync("evil.txt", bytes, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync("evil.txt");

            var result = await CreateService().UploadFileAsync(_ => Task.FromResult(new UploadFileInput
            {
                Rewrite = true,
                ReadFileAsync = _ => Task.FromResult(("../../evil.txt", bytes))
            }), CancellationToken.None);

            Assert.Equal("""{"file":"evil.txt"}""", AssertJson(result, 200));
            Assert.Empty(_downloader.Downloads);
        }

        [Fact]
        public async Task UploadFileAsync_WithUrl_ShouldDownloadFileNoLargerThanRequestLimit()
        {
            var bytes = Encoding.UTF8.GetBytes("pdf");
            _downloader.File = ("doc.pdf", bytes);
            _storage
                .Setup(storage => storage.WriteFileAsync("doc.pdf", bytes, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync("doc (1).pdf");

            var result = await CreateService().UploadFileAsync(_ => Task.FromResult(new UploadFileInput
            {
                Url = "https://example.com/doc.pdf",
                MaxFileSize = 1024,
                ReadFileAsync = _ => throw new InvalidOperationException("The uploaded file must not be read.")
            }), CancellationToken.None);

            Assert.Equal("""{"file":"doc (1).pdf"}""", AssertJson(result, 200));
            Assert.Equal(new[] { ("https://example.com/doc.pdf", (long?)1024) }, _downloader.Downloads);
        }

        private ViewerApiService CreateService()
        {
            var searchTerms = new Mock<ISearchTermResolver>();
            searchTerms.Setup(resolver => resolver.ResolveSearchTermAsync(It.IsAny<string>())).ReturnsAsync("term");

            return new ViewerApiService(
                _viewer.Object,
                _storage.Object,
                new FilePathFileNameResolver(),
                searchTerms.Object,
                new ExceptionMessageProvider(),
                _config,
                _urls.Object,
                _downloader,
                apiMethod =>
                {
                    _errorContextApiMethods.Add(apiMethod);
                    return null!;
                },
                _logger);
        }

        private static void AssertText(ViewerApiResult result, int statusCode, string message)
        {
            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(ViewerApiResultKind.Text, result.Kind);
            Assert.Equal(message, result.Value);
        }

        private static string AssertJson(ViewerApiResult result, int statusCode)
        {
            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(ViewerApiResultKind.Json, result.Kind);

            return JsonSerializer.Serialize(result.Value);
        }

        private static void AssertFile(ViewerApiResult result, byte[] contents, string contentType, string? fileDownloadName)
        {
            Assert.Equal(200, result.StatusCode);
            Assert.Equal(ViewerApiResultKind.File, result.Kind);
            Assert.Equal(contents, result.FileContents);
            Assert.Equal(contentType, result.ContentType);
            Assert.Equal(fileDownloadName, result.FileDownloadName);
        }

        // NOTE: a fake, as Moq can't create a proxy of an internal interface
        private sealed class FakeUrlFileDownloader : IUrlFileDownloader
        {
            public List<(string Url, long? MaxFileSize)> Downloads { get; } = new List<(string Url, long? MaxFileSize)>();

            public (string FileName, byte[] Bytes) File { get; set; }

            public Task<(string FileName, byte[] Bytes)> DownloadAsync(string url, long? maxFileSize, CancellationToken cancellationToken)
            {
                Downloads.Add((url, maxFileSize));
                return Task.FromResult(File);
            }
        }

        private sealed class ListLogger : ILogger
        {
            public List<string> Errors { get; } = new List<string>();

            // NOTE: explicit, as the constraint on TState differs between the versions of the interface
            IDisposable ILogger.BeginScope<TState>(TState state) => NullScope.Instance;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (logLevel == LogLevel.Error)
                    Errors.Add(formatter(state, exception));
            }

            private sealed class NullScope : IDisposable
            {
                public static readonly NullScope Instance = new NullScope();

                public void Dispose()
                {
                }
            }
        }
    }
}
