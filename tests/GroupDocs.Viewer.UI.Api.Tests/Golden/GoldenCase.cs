using System.Text;
using GroupDocs.Viewer.UI.Core.Configuration;
using Xunit;

namespace GroupDocs.Viewer.UI.Api.Tests.Golden
{
    /// <summary>
    /// A request to the API and the response the ASP.NET Core controller gives to it.
    /// The responses are what the UI relies on, so every host of the API must give the same ones.
    /// </summary>
    /// <remarks>
    /// The documents and the storage behind the API are <see cref="GoldenViewer"/> and <see cref="GoldenFileStorage"/>.
    /// </remarks>
    public sealed class GoldenCase
    {
        public const string NoStore = "no-store,no-cache";

        public string Name { get; set; } = "";

        public string Method { get; set; } = "GET";

        /// <summary>
        /// The API method and the query string, e.g. "get-page?file=sample.docx&amp;page=1".
        /// </summary>
        public string Path { get; set; } = "";

        /// <summary>
        /// The JSON body of a POST request.
        /// </summary>
        public string? Body { get; set; }

        public string BodyContentType { get; set; } = "application/json";

        /// <summary>
        /// The encoding of <see cref="Body"/>, which the request names in the charset of its Content-Type.
        /// </summary>
        public Encoding BodyEncoding { get; set; } = Encoding.UTF8;

        /// <summary>
        /// The fields of a multipart/form-data request.
        /// </summary>
        public Dictionary<string, string>? FormFields { get; set; }

        /// <summary>
        /// The file of a multipart/form-data request: its name as the client sends it and its UTF-8 content.
        /// </summary>
        public (string FileName, string Content)? FormFile { get; set; }

        public Action<Config>? SetupConfig { get; set; }

        public int Status { get; set; } = 200;

        public string? ContentType { get; set; }

        /// <summary>
        /// The response body as UTF-8 text.
        /// </summary>
        public string ResponseBody { get; set; } = "";

        public string? CacheControl { get; set; } = NoStore;

        public string? Pragma { get; set; } = "no-cache";

        public string? ContentDisposition { get; set; }

        public bool IsForm => FormFields != null || FormFile != null;

        public override string ToString() => Name;

        /// <summary>
        /// Asserts that a response is the one this case expects. All of it is compared at once,
        /// so a failure shows every difference.
        /// </summary>
        public void AssertResponse(int status, string? contentType, byte[] body,
            string? cacheControl, string? pragma, string? contentDisposition)
        {
            var expected = Describe(Status, ContentType, ResponseBody, CacheControl, Pragma, ContentDisposition);
            var actual = Describe(status, contentType, Encoding.UTF8.GetString(body), cacheControl, pragma, contentDisposition);

            Assert.Equal(expected, actual);
        }

        // NOTE: the order of Cache-Control directives and the spaces in Content-Type don't change their meaning
        private static string Describe(int status, string? contentType, string body,
            string? cacheControl, string? pragma, string? contentDisposition) =>
            $"Status: {status}\n" +
            $"Content-Type: {contentType?.Replace(" ", "").ToLowerInvariant()}\n" +
            $"Cache-Control: {NormalizeCacheControl(cacheControl)}\n" +
            $"Pragma: {pragma}\n" +
            $"Content-Disposition: {contentDisposition}\n" +
            $"Body: {body}";

        private static string? NormalizeCacheControl(string? cacheControl) =>
            cacheControl == null
                ? null
                : string.Join(", ", cacheControl
                    .Split(',')
                    .Select(directive => directive.Trim().ToLowerInvariant())
                    .OrderBy(directive => directive, StringComparer.Ordinal));
    }
}
