using Microsoft.AspNetCore.Http;

namespace GroupDocs.Viewer.UI.Api.Utils
{
    public partial class ApiUrlBuilder
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ApiUrlBuilder(
            IHttpContextAccessor httpContextAccessor,
            Configuration.IOptionsProvider optionsProvider)
        {
            _httpContextAccessor = httpContextAccessor;
            _options = optionsProvider.GetOptions();
        }

        private partial string GetRequestBaseUrl()
        {
            var request = _httpContextAccessor.HttpContext.Request;
            var baseUrl = $"{request.Scheme}://{request.Host}";

            if (!string.IsNullOrEmpty(request.PathBase))
            {
                baseUrl += request.PathBase.Value;
            }

            return baseUrl;
        }
    }
}
