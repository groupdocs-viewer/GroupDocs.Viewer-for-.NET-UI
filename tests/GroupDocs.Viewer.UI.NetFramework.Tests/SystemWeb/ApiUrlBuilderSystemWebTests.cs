using System.Web;
using GroupDocs.Viewer.UI.Api.Configuration.Implementation;
using GroupDocs.Viewer.UI.Api.Infrastructure;
using GroupDocs.Viewer.UI.Api.Utils;
using Moq;
using Xunit;
using ApiOptions = GroupDocs.Viewer.UI.Api.Configuration.Options;

namespace GroupDocs.Viewer.UI.Api.Tests.SystemWeb
{
    /// <summary>
    /// URLs of the API on ASP.NET (System.Web): absolute URLs start with the scheme, host and application path
    /// of the request that the handler set in <see cref="AsyncHttpContext"/>.
    /// </summary>
    public class ApiUrlBuilderSystemWebTests
    {
        [Theory]
        [InlineData("https://example.com:8443/app/viewer-api/view-data", "/app",
            "https://example.com:8443/app/viewer-api/get-page?file=a+b.docx&page=2")]
        [InlineData("http://localhost/viewer-api/view-data", "/",
            "http://localhost/viewer-api/get-page?file=a+b.docx&page=2")]
        public async Task BuildPageUrl_WithAbsoluteUrls_ShouldStartWithRequestSchemeHostAndApplicationPath(
            string requestUrl, string applicationPath, string expectedUrl)
        {
            AsyncHttpContext.Current = CreateHttpContext(requestUrl, applicationPath);
            var builder = CreateBuilder(new ApiOptions { ApiPath = "/viewer-api", UseAbsoluteUrls = true });

            // NOTE: the request is still there after an await that leaves the ASP.NET synchronization context
#pragma warning disable xUnit1030 // leaving the context is what this test checks
            await Task.Delay(1).ConfigureAwait(false);
#pragma warning restore xUnit1030

            Assert.Equal(expectedUrl, builder.BuildPageUrl("a b.docx", 2, ".html"));
        }

        [Fact]
        public void BuildPageUrl_WithApiDomain_ShouldNotNeedRequest()
        {
            var builder = CreateBuilder(new ApiOptions
            {
                ApiPath = "/viewer-api",
                ApiDomain = "https://viewer.example.com",
                UseAbsoluteUrls = true
            });

            Assert.Equal("https://viewer.example.com/viewer-api/get-page?file=a.docx&page=1",
                builder.BuildPageUrl("a.docx", 1, ".html"));
        }

        [Fact]
        public void BuildPageUrl_WithRelativeUrls_ShouldNotNeedRequest()
        {
            var builder = CreateBuilder(new ApiOptions { ApiPath = "/viewer-api" });

            Assert.Equal("/get-page?file=a.docx&page=1", builder.BuildPageUrl("a.docx", 1, ".html"));
        }

        [Fact]
        public void BuildPageUrl_WithAbsoluteUrlsOutsideRequest_ShouldExplainApiDomain()
        {
            var builder = CreateBuilder(new ApiOptions { ApiPath = "/viewer-api", UseAbsoluteUrls = true });

            var exception = Assert.Throws<InvalidOperationException>(() => builder.BuildPageUrl("a.docx", 1, ".html"));

            Assert.Contains("set ApiDomain", exception.Message);
        }

        private static ApiUrlBuilder CreateBuilder(ApiOptions options)
        {
            var optionsProvider = new InMemoryOptionsProvider();
            optionsProvider.SetOptions(options);

            return new ApiUrlBuilder(optionsProvider);
        }

        private static HttpContextBase CreateHttpContext(string url, string applicationPath)
        {
            var request = new Mock<HttpRequestBase>();
            request.Setup(r => r.Url).Returns(new Uri(url));
            request.Setup(r => r.ApplicationPath).Returns(applicationPath);

            var context = new Mock<HttpContextBase>();
            context.Setup(c => c.Request).Returns(request.Object);

            return context.Object;
        }
    }
}
