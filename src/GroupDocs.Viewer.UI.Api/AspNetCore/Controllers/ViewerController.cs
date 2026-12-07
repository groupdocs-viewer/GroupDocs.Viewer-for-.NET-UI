using GroupDocs.Viewer.UI.Api.Filters;
using GroupDocs.Viewer.UI.Api.Models;
using GroupDocs.Viewer.UI.Api.Services;
using GroupDocs.Viewer.UI.Api.Utils;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Core.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace GroupDocs.Viewer.UI.Api.Controllers
{
    [HandleClientDisconnect]
    [GroupDocsViewerApiRoute]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class ViewerController : ControllerBase
    {
        private readonly ViewerApiService _service;

        public ViewerController(
            IViewer viewer,
            IFileStorage fileStorage,
            IFileNameResolver fileNameResolver,
            ISearchTermResolver searchTermResolver,
            IErrorMessageProvider errorMessageProvider,
            IOptions<Config> config,
            IApiUrlBuilder apiUrlBuilder,
            ILogger<ViewerController> logger)
        {
            // NOTE: HttpContext is set after the controller is created, it's read when an error occurs
            _service = new ViewerApiService(
                viewer,
                fileStorage,
                fileNameResolver,
                searchTermResolver,
                errorMessageProvider,
                config.Value,
                apiUrlBuilder,
                UrlFileDownloader.Default,
                apiMethod => new ErrorContext(apiMethod, HttpContext),
                logger);
        }

        [HttpPost]
        public async Task<IActionResult> ListDir([FromBody] ListDirRequest request) =>
            ToActionResult(await _service.ListDirAsync(request, HttpContext.RequestAborted));

        [HttpPost]
        public async Task<IActionResult> UploadFile() =>
            ToActionResult(await _service.UploadFileAsync(ReadUploadFileInputAsync, HttpContext.RequestAborted));

        [HttpPost]
        public async Task<IActionResult> ViewData([FromBody] ViewDataRequest request) =>
            ToActionResult(await _service.ViewDataAsync(request, HttpContext.RequestAborted));

        [HttpPost]
        public async Task<IActionResult> CreatePages([FromBody] CreatePagesRequest request) =>
            ToActionResult(await _service.CreatePagesAsync(request, HttpContext.RequestAborted));

        [HttpPost]
        public async Task<IActionResult> CreatePdf([FromBody] CreatePdfRequest request) =>
            ToActionResult(await _service.CreatePdfAsync(request, HttpContext.RequestAborted));

        [HttpGet]
        [ServiceFilter(typeof(ResponseCacheFilter))]
        public async Task<IActionResult> GetPage([FromQuery] GetPageRequest request) =>
            ToActionResult(await _service.GetPageAsync(request, HttpContext.RequestAborted));

        [HttpGet]
        [ServiceFilter(typeof(ResponseCacheFilter))]
        public async Task<IActionResult> GetThumb([FromQuery] GetThumbRequest request) =>
            ToActionResult(await _service.GetThumbAsync(request, HttpContext.RequestAborted));

        [HttpGet]
        [ServiceFilter(typeof(ResponseCacheFilter))]
        public async Task<IActionResult> GetPdf([FromQuery] GetPdfRequest request) =>
            ToActionResult(await _service.GetPdfAsync(request, HttpContext.RequestAborted));

        [HttpGet]
        [ServiceFilter(typeof(ResponseCacheFilter))]
        public async Task<IActionResult> GetResource([FromQuery] GetResourceRequest request) =>
            ToActionResult(await _service.GetResourceAsync(request, HttpContext.RequestAborted));

        private async Task<UploadFileInput> ReadUploadFileInputAsync(CancellationToken cancellationToken)
        {
            var form = await Request.ReadFormAsync(cancellationToken);
            bool.TryParse(form["rewrite"], out var rewrite);

            return new UploadFileInput
            {
                Url = form["url"].ToString(),
                Rewrite = rewrite,
                MaxFileSize = HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>()?.MaxRequestBodySize,
                ReadFileAsync = async token =>
                {
                    var formFile = form.Files.First();
                    using var stream = new MemoryStream();

                    await formFile.CopyToAsync(stream, token);

                    return (formFile.FileName, stream.ToArray());
                }
            };
        }

        private IActionResult ToActionResult(ViewerApiResult result)
        {
            if (result.Kind == ViewerApiResultKind.File)
                return File(result.FileContents, result.ContentType, result.FileDownloadName);

            // NOTE: MVC writes string values as text/plain and other values as JSON
            switch (result.StatusCode)
            {
                case StatusCodes.Status200OK:
                    return Ok(result.Value);
                case StatusCodes.Status400BadRequest:
                    return BadRequest(result.Value);
                case StatusCodes.Status404NotFound:
                    return NotFound(result.Value);
                default:
                    return StatusCode(result.StatusCode, result.Value);
            }
        }
    }
}
