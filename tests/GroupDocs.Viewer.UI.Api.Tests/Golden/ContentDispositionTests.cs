#if NETFRAMEWORK
using GroupDocs.Viewer.UI.Api.Infrastructure;
#else
using Microsoft.Net.Http.Headers;
#endif
using Xunit;

namespace GroupDocs.Viewer.UI.Api.Tests.Golden
{
    /// <summary>
    /// The Content-Disposition header of a PDF download: on .NET as ASP.NET Core writes it, and on .NET Framework
    /// as the System.Web handler writes it. The expected values are the same for both.
    /// </summary>
    public class ContentDispositionTests
    {
        [Theory]
        [InlineData("sample.pdf", "attachment; filename=sample.pdf; filename*=UTF-8''sample.pdf")]
        [InlineData("Über uns.pdf", "attachment; filename=\"_ber uns.pdf\"; filename*=UTF-8''%C3%9Cber%20uns.pdf")]
        [InlineData("a\"b.pdf", "attachment; filename=\"a\\\"b.pdf\"; filename*=UTF-8''a%22b.pdf")]
        [InlineData("50% off (1).pdf", "attachment; filename=\"50% off (1).pdf\"; filename*=UTF-8''50%25%20off%20%281%29.pdf")]
        [InlineData("it's*.pdf", "attachment; filename=it's*.pdf; filename*=UTF-8''it%27s%2A.pdf")]
        [InlineData("\"quoted\".pdf", "attachment; filename=\"\\\"quoted\\\".pdf\"; filename*=UTF-8''%22quoted%22.pdf")]
        public void Attachment_ShouldMatchAspNetCore(string fileName, string expected)
        {
            Assert.Equal(expected, GetAttachmentHeader(fileName));
        }

        private static string GetAttachmentHeader(string fileName)
        {
#if NETFRAMEWORK
            return ContentDispositionHeader.Attachment(fileName);
#else
            // NOTE: what FileResultExecutorBase does for a FileContentResult with FileDownloadName
            var contentDisposition = new ContentDispositionHeaderValue("attachment");
            contentDisposition.SetHttpFileName(fileName);
            return contentDisposition.ToString();
#endif
        }
    }
}
