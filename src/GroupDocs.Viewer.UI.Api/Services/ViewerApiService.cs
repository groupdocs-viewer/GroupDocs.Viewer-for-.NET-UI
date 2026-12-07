using GroupDocs.Viewer.UI.Api.Models;
using GroupDocs.Viewer.UI.Api.Utils;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Core.Configuration;
using GroupDocs.Viewer.UI.Core.Entities;
using GroupDocs.Viewer.UI.Core.Extensions;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace GroupDocs.Viewer.UI.Api.Services
{
    /// <summary>
    /// The API methods, independent of the web framework. The ASP.NET Core controller and the
    /// ASP.NET (System.Web) handler read the request, call a method and write the <see cref="ViewerApiResult"/>.
    /// </summary>
    /// <remarks>
    /// Not registered in DI: each of them creates the service from the services it already gets,
    /// so the controller's constructor, which <c>AddGroupDocsViewerCloudApi</c> provides for, doesn't change.
    /// </remarks>
    internal sealed class ViewerApiService
    {
        private readonly IViewer _viewer;
        private readonly IFileStorage _fileStorage;
        private readonly IFileNameResolver _fileNameResolver;
        private readonly ISearchTermResolver _searchTermResolver;
        private readonly IErrorMessageProvider _errorMessageProvider;
        private readonly IApiUrlBuilder _apiUrlBuilder;
        private readonly IUrlFileDownloader _urlFileDownloader;
        private readonly Func<string, ErrorContext> _createErrorContext;
        private readonly ILogger _logger;
        private readonly Config _config;

        /// <param name="createErrorContext">Creates the context for <see cref="IErrorMessageProvider"/>
        /// from the API method name. Called only when a request fails.</param>
        public ViewerApiService(
            IViewer viewer,
            IFileStorage fileStorage,
            IFileNameResolver fileNameResolver,
            ISearchTermResolver searchTermResolver,
            IErrorMessageProvider errorMessageProvider,
            Config config,
            IApiUrlBuilder apiUrlBuilder,
            IUrlFileDownloader urlFileDownloader,
            Func<string, ErrorContext> createErrorContext,
            ILogger logger)
        {
            _viewer = viewer;
            _fileStorage = fileStorage;
            _fileNameResolver = fileNameResolver;
            _searchTermResolver = searchTermResolver;
            _errorMessageProvider = errorMessageProvider;
            _config = config;
            _apiUrlBuilder = apiUrlBuilder;
            _urlFileDownloader = urlFileDownloader;
            _createErrorContext = createErrorContext;
            _logger = logger;
        }

        public async Task<ViewerApiResult> ListDirAsync(ListDirRequest request, CancellationToken cancellationToken)
        {
            if (!_config.EnableFileBrowser)
                return ViewerApiResult.Error("Browsing files is disabled.");

            if (request == null)
                return InvalidRequestBodyResult();

            try
            {
                var files =
                    await _fileStorage.ListDirsAndFilesAsync(request.Path, cancellationToken);

                var result = files
                    .Select(entity => new FileSystemItem(entity.FilePath, entity.FilePath, entity.IsDirectory, entity.Size))
                    .ToList();

                return ViewerApiResult.Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load file tree.");

                return ErrorResult(ex, ApiNames.API_METHOD_LIST_DIR);
            }
        }

        /// <param name="readInputAsync">Reads the form of the request. It's called inside the error handling,
        /// so a request that can't be read gets the same response as any other failure.</param>
        public async Task<ViewerApiResult> UploadFileAsync(
            Func<CancellationToken, Task<UploadFileInput>> readInputAsync, CancellationToken cancellationToken)
        {
            if (!_config.EnableFileUpload)
                return ViewerApiResult.Error("Uploading files is disabled.");

            try
            {
                var input = await readInputAsync(cancellationToken);

                var (fileName, bytes) = string.IsNullOrEmpty(input.Url)
                    ? await ReadUploadedFileAsync(input, cancellationToken)
                    : await _urlFileDownloader.DownloadAsync(input.Url, input.MaxFileSize, cancellationToken);

                var filePath = await _fileStorage.WriteFileAsync(fileName, bytes, input.Rewrite, cancellationToken);

                var result = new UploadFileResponse(filePath);

                return ViewerApiResult.Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to upload document.");

                return ErrorResult(ex, ApiNames.API_METHOD_UPLOAD_FILE);
            }
        }

        public async Task<ViewerApiResult> ViewDataAsync(ViewDataRequest request, CancellationToken cancellationToken)
        {
            if (request == null)
                return InvalidRequestBodyResult();

            if (string.IsNullOrEmpty(request.File))
                return FileRequiredResult();

            try
            {
                var file = new FileCredentials(request.File, request.FileType, request.Password);

                var docInfo = await _viewer.GetDocumentInfoAsync(file, cancellationToken);
                var pagesToCreate = GetPagesToCreate(docInfo.TotalPagesCount, _config.PreloadPages);

                var pages = await CreateViewDataPages(file, docInfo, pagesToCreate, cancellationToken);

                var searchTerm = await _searchTermResolver.ResolveSearchTermAsync(request.File);
                var fileName = await _fileNameResolver.ResolveFileNameAsync(request.File);
                var response = new ViewDataResponse
                {
                    File = request.File,
                    FileType = docInfo.FileType,
                    FileName = string.IsNullOrEmpty(fileName)
                        ? Path.GetFileName(request.File)
                        : fileName,
                    CanPrint = docInfo.PrintAllowed,
                    SearchTerm = searchTerm,
                    Pages = pages
                };

                return ViewerApiResult.Ok(response);
            }
            catch (Exception ex)
            {
                if (IsPasswordError(ex))
                    return PasswordErrorResult(request.Password);

                _logger.LogError(ex, "Failed to read document description.");

                return ErrorResult(ex, ApiNames.API_METHOD_VIEW_DATA);
            }
        }

        public async Task<ViewerApiResult> CreatePagesAsync(CreatePagesRequest request, CancellationToken cancellationToken)
        {
            if (request == null)
                return InvalidRequestBodyResult();

            if (string.IsNullOrEmpty(request.File))
                return FileRequiredResult();

            try
            {
                var file = new FileCredentials(request.File, request.FileType, request.Password);
                var docInfo = await _viewer.GetDocumentInfoAsync(file, cancellationToken);

                var pages = await CreatePages(file, docInfo, request.Pages, cancellationToken);

                return ViewerApiResult.Ok(pages);
            }
            catch (Exception ex)
            {
                if (IsPasswordError(ex))
                    return PasswordErrorResult(request.Password);

                _logger.LogError(ex, "Failed to retrieve document pages.");

                return ErrorResult(ex, ApiNames.API_METHOD_CREATE_PAGES);
            }
        }

        public async Task<ViewerApiResult> CreatePdfAsync(CreatePdfRequest request, CancellationToken cancellationToken)
        {
            if (!_config.EnableDownloadPdf && !_config.EnablePrint)
                return ViewerApiResult.Error("Creating PDF files is disabled.");

            if (request == null)
                return InvalidRequestBodyResult();

            if (string.IsNullOrEmpty(request.File))
                return FileRequiredResult();

            try
            {
                var fileCredentials = new FileCredentials(request.File, request.FileType, request.Password);

                await _viewer.GetPdfAsync(fileCredentials, cancellationToken);

                var response = new CreatePdfResponse
                {
                    PdfUrl = _apiUrlBuilder.BuildPdfUrl(request.File)
                };

                return ViewerApiResult.Ok(response);
            }
            catch (Exception ex)
            {
                if (IsPasswordError(ex))
                    return PasswordErrorResult(request.Password);

                _logger.LogError(ex, "Failed to create PDF file.");

                return ErrorResult(ex, ApiNames.API_METHOD_CREATE_PDF);
            }
        }

        public async Task<ViewerApiResult> GetPageAsync(GetPageRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(request.File))
                return FileRequiredResult();

            try
            {
                var fileCredentials = new FileCredentials(request.File);
                var page = await _viewer.GetPageAsync(fileCredentials, request.Page, cancellationToken);

                return ViewerApiResult.File(page.PageData, page.ContentType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve document page.");

                return ErrorResult(ex, ApiNames.API_METHOD_GET_PAGE);
            }
        }

        public async Task<ViewerApiResult> GetThumbAsync(GetThumbRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(request.File))
                return FileRequiredResult();

            try
            {
                var file = new FileCredentials(request.File);
                var thumb = await _viewer.GetThumbAsync(file, request.Page, cancellationToken);

                return ViewerApiResult.File(thumb.ThumbData, thumb.ContentType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve document thumb.");

                return ErrorResult(ex, ApiNames.API_METHOD_GET_THUMB);
            }
        }

        public async Task<ViewerApiResult> GetPdfAsync(GetPdfRequest request, CancellationToken cancellationToken)
        {
            if (!_config.EnableDownloadPdf && !_config.EnablePrint)
                return ViewerApiResult.Error("Creating PDF files is disabled.");

            if (string.IsNullOrEmpty(request.File))
                return FileRequiredResult();

            try
            {
                var fileCredentials = new FileCredentials(request.File);

                var fileName = await _fileNameResolver.ResolveFileNameAsync(request.File);
                var pdfFileName = Path.ChangeExtension(fileName, ".pdf");
                var pdfFileBytes = await _viewer.GetPdfAsync(fileCredentials, cancellationToken);

                return ViewerApiResult.File(pdfFileBytes, "application/pdf", pdfFileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve PDF file.");

                return ErrorResult(ex, ApiNames.API_METHOD_GET_PDF);
            }
        }

        public async Task<ViewerApiResult> GetResourceAsync(GetResourceRequest request, CancellationToken cancellationToken)
        {
            if (_config.RenderingMode != RenderingMode.Html)
                return ViewerApiResult.Error("Loading page resources is disabled in image mode.");

            if (string.IsNullOrEmpty(request.File))
                return FileRequiredResult();

            // NOTE: resource names are plain file names, a path here is never a page resource
            if (string.IsNullOrEmpty(request.Resource) || request.Resource.IndexOfAny(new[] { '/', '\\' }) >= 0)
                return ViewerApiResult.NotFound("Resource was not found");

            try
            {
                var fileCredentials = new FileCredentials(request.File);
                var bytes =
                    await _viewer.GetPageResourceAsync(fileCredentials, request.Page, request.Resource, cancellationToken);

                if (bytes.Length == 0)
                    return ViewerApiResult.NotFound($"Resource {request.Resource} was not found");

                var contentType = request.Resource.ContentTypeFromFileName();

                return ViewerApiResult.File(bytes, contentType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load document page resource.");

                return ErrorResult(ex, ApiNames.API_METHOD_GET_RESOURCE);
            }
        }

        // NOTE: This method returns all of the pages including created and not
        private async Task<List<PageData>> CreateViewDataPages(FileCredentials file, DocumentInfo docInfo, int[] pagesToCreate, CancellationToken cancellationToken)
        {
            await _viewer.GetPagesAsync(file, pagesToCreate, cancellationToken);

            var pages = new List<PageData>();
            foreach (PageInfo page in docInfo.Pages)
            {
                var isPageCreated = pagesToCreate.Contains(page.Number);
                pages.Add(isPageCreated
                    ? CreatePageData(file, page)
                    : new PageData(page.Number, page.Width, page.Height));
            }

            return pages;
        }

        // NOTE: This method returns only created pages
        private async Task<List<PageData>> CreatePages(FileCredentials file, DocumentInfo docInfo, int[] pagesToCreate, CancellationToken cancellationToken)
        {
            await _viewer.GetPagesAsync(file, pagesToCreate, cancellationToken);

            var pages = new List<PageData>();
            foreach (int pageNumber in pagesToCreate)
            {
                var page = docInfo.Pages.First(p => p.Number == pageNumber);
                pages.Add(CreatePageData(file, page));
            }

            return pages;
        }

        // NOTE: Thumbnails aren't rendered with the pages. The browser requests each thumbnail URL,
        // and GetThumb renders the thumbnail then, so a page doesn't wait for its thumbnail.
        private PageData CreatePageData(FileCredentials file, PageInfo page)
        {
            var pageUrl = _apiUrlBuilder.BuildPageUrl(file.FilePath, page.Number, _viewer.PageExtension);

            if (!_config.EnableThumbnails || _config.RenderingMode != RenderingMode.Html)
                return new PageData(page.Number, page.Width, page.Height, pageUrl);

            var thumbUrl = _apiUrlBuilder.BuildThumbUrl(file.FilePath, page.Number, _viewer.ThumbExtension);
            return new PageData(page.Number, page.Width, page.Height, pageUrl, thumbUrl);
        }

        private static int[] GetPagesToCreate(int totalPageCount, int preloadPageCount)
        {
            if (preloadPageCount == 0)
                return Enumerable.Range(1, totalPageCount).ToArray();

            var pageCount =
                Math.Min(totalPageCount, preloadPageCount);

            return Enumerable.Range(1, pageCount).ToArray();
        }

        private static async Task<(string, byte[])> ReadUploadedFileAsync(UploadFileInput input, CancellationToken cancellationToken)
        {
            var (fileName, bytes) = await input.ReadFileAsync(cancellationToken);

            // NOTE: the file name comes from the client and may contain a path
            return (Path.GetFileName(fileName), bytes);
        }

        private ViewerApiResult ErrorResult(Exception exception, string apiMethod)
        {
            var context = _createErrorContext(apiMethod);
            var message = _errorMessageProvider.GetErrorMessage(exception, context);

            return ViewerApiResult.Error(message);
        }

        private static ViewerApiResult PasswordErrorResult(string password) =>
            ViewerApiResult.Forbidden(string.IsNullOrEmpty(password)
                ? "Password Required"
                : "Incorrect Password");

        // NOTE: request bodies are null when they are missing or are not valid JSON
        private static ViewerApiResult InvalidRequestBodyResult() =>
            ViewerApiResult.BadRequest("Request body is missing or is not valid JSON.");

        private static ViewerApiResult FileRequiredResult() =>
            ViewerApiResult.BadRequest("File is required.");

        // NOTE: file system errors are skipped as their messages contain file paths, e.g. "password.docx"
        private static bool IsPasswordError(Exception ex) =>
            ex is not IOException and not UnauthorizedAccessException
            && ex.Message.IndexOf("password", StringComparison.InvariantCultureIgnoreCase) >= 0;
    }
}
