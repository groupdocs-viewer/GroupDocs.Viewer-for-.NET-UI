using System.Text;
using GroupDocs.Viewer.UI.Core.Configuration;

namespace GroupDocs.Viewer.UI.Api.Tests.Golden
{
    /// <summary>
    /// One case for every kind of response the API gives: JSON, plain text messages, the 403 JSON error
    /// for passwords, files, downloads, the 415 for a body that isn't JSON, and the cache headers.
    /// </summary>
    public static class GoldenCases
    {
        private const string Json = "application/json; charset=utf-8";
        private const string Text = "text/plain; charset=utf-8";
        private const string CacheFor1Hour = "public, max-age=3600";

        private const string ListDirResponse = """[{"path":"Ünïcödé 文件","name":"Ünïcödé 文件","isDir":true,"size":0},{"path":"a+b & c <d>.docx","name":"a+b & c <d>.docx","isDir":false,"size":3}]""";

        public static readonly IReadOnlyList<GoldenCase> All = new[]
        {
            // JSON: names that need escaping in HTML are written as they are, like ASP.NET Core does
            new GoldenCase
            {
                Name = "list-dir",
                Method = "POST", Path = "list-dir", Body = """{"path":""}""",
                ContentType = Json,
                ResponseBody = ListDirResponse,
            },
            // JSON bodies are read in UTF-8 and UTF-16, and other charsets are answered 415
            new GoldenCase
            {
                Name = "list-dir-in-utf-16",
                Method = "POST", Path = "list-dir", Body = """{"path":""}""", BodyEncoding = Encoding.Unicode,
                ContentType = Json,
                ResponseBody = ListDirResponse,
            },
            new GoldenCase
            {
                Name = "list-dir-in-other-charset",
                Method = "POST", Path = "list-dir", Body = """{"path":""}""", BodyEncoding = Encoding.GetEncoding("iso-8859-1"),
                Status = 415, ContentType = null, ResponseBody = "", CacheControl = null, Pragma = null,
            },
            new GoldenCase
            {
                Name = "list-dir-disabled",
                Method = "POST", Path = "list-dir", Body = """{"path":""}""",
                SetupConfig = config => config.EnableFileBrowser = false,
                Status = 500, ContentType = Text, ResponseBody = "Browsing files is disabled.",
            },
            new GoldenCase
            {
                Name = "list-dir-invalid-json",
                Method = "POST", Path = "list-dir", Body = """{"path":""",
                Status = 400, ContentType = Text, ResponseBody = "Request body is missing or is not valid JSON.",
            },
            new GoldenCase
            {
                Name = "list-dir-empty-body",
                Method = "POST", Path = "list-dir", Body = "",
                Status = 400, ContentType = Text, ResponseBody = "Request body is missing or is not valid JSON.",
            },
            new GoldenCase
            {
                Name = "list-dir-body-is-not-json",
                Method = "POST", Path = "list-dir", Body = """{"path":""}""", BodyContentType = "text/plain",
                Status = 415, ContentType = null, ResponseBody = "", CacheControl = null, Pragma = null,
            },
            new GoldenCase
            {
                Name = "view-data",
                Method = "POST", Path = "view-data", Body = """{"file":"sample.docx"}""",
                ContentType = Json,
                ResponseBody = """{"file":"sample.docx","fileType":"docx","fileName":"sample.docx","canPrint":true,"searchTerm":"","pages":[{"number":1,"width":800,"height":600,"pageUrl":"/get-page?file=sample.docx&page=1","thumbUrl":"/get-thumb?file=sample.docx&page=1"},{"number":2,"width":600,"height":800,"pageUrl":"/get-page?file=sample.docx&page=2","thumbUrl":"/get-thumb?file=sample.docx&page=2"}]}""",
            },
            // URL encoding of the file name in the page URLs, and pages that aren't created yet
            new GoldenCase
            {
                Name = "view-data-file-name-in-urls",
                Method = "POST", Path = "view-data", Body = """{"file":"Ünïcödé a+b & c#1.docx"}""",
                SetupConfig = config => config.PreloadPages = 1,
                ContentType = Json,
                ResponseBody = """{"file":"Ünïcödé a+b & c#1.docx","fileType":"docx","fileName":"Ünïcödé a+b & c#1.docx","canPrint":true,"searchTerm":"","pages":[{"number":1,"width":800,"height":600,"pageUrl":"/get-page?file=%c3%9cn%c3%afc%c3%b6d%c3%a9+a%2bb+%26+c%231.docx&page=1","thumbUrl":"/get-thumb?file=%c3%9cn%c3%afc%c3%b6d%c3%a9+a%2bb+%26+c%231.docx&page=1"},{"number":2,"width":600,"height":800,"pageUrl":null,"thumbUrl":null}]}""",
            },
            new GoldenCase
            {
                Name = "view-data-without-file",
                Method = "POST", Path = "view-data", Body = "{}",
                Status = 400, ContentType = Text, ResponseBody = "File is required.",
            },
            new GoldenCase
            {
                Name = "view-data-password-required",
                Method = "POST", Path = "view-data", Body = """{"file":"protected.docx"}""",
                Status = 403, ContentType = Json, ResponseBody = """{"error":"Password Required"}""",
            },
            new GoldenCase
            {
                Name = "view-data-incorrect-password",
                Method = "POST", Path = "view-data", Body = """{"file":"protected.docx","password":"wrong"}""",
                Status = 403, ContentType = Json, ResponseBody = """{"error":"Incorrect Password"}""",
            },
            new GoldenCase
            {
                Name = "view-data-missing-file",
                Method = "POST", Path = "view-data", Body = """{"file":"missing.docx"}""",
                Status = 500, ContentType = Text, ResponseBody = "File 'missing.docx' was not found.",
            },
            // The cache duration applies to GET requests only
            new GoldenCase
            {
                Name = "view-data-with-cache-duration",
                Method = "POST", Path = "view-data", Body = "{}",
                SetupConfig = config => config.ResponseCacheDurationSeconds = 3600,
                Status = 400, ContentType = Text, ResponseBody = "File is required.",
            },
            new GoldenCase
            {
                Name = "create-pages",
                Method = "POST", Path = "create-pages", Body = """{"file":"sample.docx","pages":[2]}""",
                ContentType = Json,
                ResponseBody = """[{"number":2,"width":600,"height":800,"pageUrl":"/get-page?file=sample.docx&page=2","thumbUrl":"/get-thumb?file=sample.docx&page=2"}]""",
            },
            new GoldenCase
            {
                Name = "create-pdf",
                Method = "POST", Path = "create-pdf", Body = """{"file":"sample.docx"}""",
                ContentType = Json, ResponseBody = """{"pdfUrl":"/get-pdf?file=sample.docx"}""",
            },
            new GoldenCase
            {
                Name = "get-page",
                Path = "get-page?file=sample.docx&page=1",
                ContentType = "text/html", ResponseBody = "<p>Page 1 &amp; Ünïcödé</p>",
            },
            new GoldenCase
            {
                Name = "get-page-with-cache-duration",
                Path = "get-page?file=sample.docx&page=1",
                SetupConfig = config => config.ResponseCacheDurationSeconds = 3600,
                ContentType = "text/html", ResponseBody = "<p>Page 1 &amp; Ünïcödé</p>",
                CacheControl = CacheFor1Hour,
            },
            new GoldenCase
            {
                Name = "get-page-without-file",
                Path = "get-page?page=1",
                Status = 400, ContentType = Text, ResponseBody = "File is required.",
            },
            // Errors of GET requests get the cache duration too
            new GoldenCase
            {
                Name = "get-page-without-file-with-cache-duration",
                Path = "get-page?page=1",
                SetupConfig = config => config.ResponseCacheDurationSeconds = 3600,
                Status = 400, ContentType = Text, ResponseBody = "File is required.",
                CacheControl = CacheFor1Hour,
            },
            new GoldenCase
            {
                Name = "get-thumb",
                Path = "get-thumb?file=sample.docx&page=2",
                ContentType = "image/png", ResponseBody = "PNG thumb 2",
            },
            new GoldenCase
            {
                Name = "get-pdf",
                Path = "get-pdf?file=sample.docx",
                ContentType = "application/pdf", ResponseBody = "%PDF-1.7 golden",
                ContentDisposition = "attachment; filename=sample.pdf; filename*=UTF-8''sample.pdf",
            },
            new GoldenCase
            {
                Name = "get-pdf-file-name-in-download",
                Path = "get-pdf?file=%C3%9Cber%20uns.docx",
                ContentType = "application/pdf", ResponseBody = "%PDF-1.7 golden",
                ContentDisposition = "attachment; filename=\"_ber uns.pdf\"; filename*=UTF-8''%C3%9Cber%20uns.pdf",
            },
            new GoldenCase
            {
                Name = "get-pdf-disabled",
                Path = "get-pdf?file=sample.docx",
                SetupConfig = config =>
                {
                    config.EnableDownloadPdf = false;
                    config.EnablePrint = false;
                },
                Status = 500, ContentType = Text, ResponseBody = "Creating PDF files is disabled.",
            },
            new GoldenCase
            {
                Name = "get-resource",
                Path = "get-resource?file=sample.docx&page=1&resource=style.css",
                ContentType = "text/css", ResponseBody = "p { color: red; }",
            },
            new GoldenCase
            {
                Name = "get-resource-with-path",
                Path = "get-resource?file=sample.docx&page=1&resource=a%2Fstyle.css",
                Status = 404, ContentType = Text, ResponseBody = "Resource was not found",
            },
            new GoldenCase
            {
                Name = "get-resource-not-found",
                Path = "get-resource?file=sample.docx&page=1&resource=missing.css",
                Status = 404, ContentType = Text, ResponseBody = "Resource missing.css was not found",
            },
            new GoldenCase
            {
                Name = "get-resource-in-image-mode",
                Path = "get-resource?file=sample.docx&page=1&resource=style.css",
                SetupConfig = config => config.RenderingMode = RenderingMode.Image,
                Status = 500, ContentType = Text, ResponseBody = "Loading page resources is disabled in image mode.",
            },
            // The file name the client sends may contain a path
            new GoldenCase
            {
                Name = "upload-file",
                Method = "POST", Path = "upload-file",
                FormFields = new Dictionary<string, string> { ["rewrite"] = "true" },
                FormFile = ("../../evil name.txt", "hello"),
                ContentType = Json, ResponseBody = """{"file":"evil name.txt"}""",
            },
            new GoldenCase
            {
                Name = "upload-file-without-rewrite",
                Method = "POST", Path = "upload-file",
                FormFile = ("report.docx", "hello"),
                ContentType = Json, ResponseBody = """{"file":"report (1).docx"}""",
            },
            new GoldenCase
            {
                Name = "upload-file-without-file",
                Method = "POST", Path = "upload-file",
                FormFields = new Dictionary<string, string> { ["rewrite"] = "true" },
                Status = 500, ContentType = Text, ResponseBody = "Sequence contains no elements",
            },
            new GoldenCase
            {
                Name = "upload-file-not-a-form",
                Method = "POST", Path = "upload-file", Body = "{}",
                Status = 500, ContentType = Text, ResponseBody = "Incorrect Content-Type: application/json; charset=utf-8",
            },
            new GoldenCase
            {
                Name = "upload-file-disabled",
                Method = "POST", Path = "upload-file",
                SetupConfig = config => config.EnableFileUpload = false,
                FormFile = ("report.docx", "hello"),
                Status = 500, ContentType = Text, ResponseBody = "Uploading files is disabled.",
            },
        };

        public static IEnumerable<object[]> Names => All.Select(goldenCase => new object[] { goldenCase.Name });

        public static GoldenCase Get(string name) => All.Single(goldenCase => goldenCase.Name == name);
    }
}
