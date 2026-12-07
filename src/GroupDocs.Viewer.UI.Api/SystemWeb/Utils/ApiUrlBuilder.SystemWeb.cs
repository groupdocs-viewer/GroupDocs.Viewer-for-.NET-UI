using System;
using GroupDocs.Viewer.UI.Api.Infrastructure;

namespace GroupDocs.Viewer.UI.Api.Utils
{
    public partial class ApiUrlBuilder
    {
        public ApiUrlBuilder(Configuration.IOptionsProvider optionsProvider)
        {
            _options = optionsProvider.GetOptions();
        }

        private partial string GetRequestBaseUrl()
        {
            var context = AsyncHttpContext.Current ?? throw new InvalidOperationException(
                "The URLs of the viewer's API are built from the current request. Outside a request, set ApiDomain in the API options.");
            var request = context.Request;

            // NOTE: ApplicationPath is "/" at the site root and e.g. "/app" in a virtual directory
            return $"{request.Url.Scheme}://{request.Url.Authority}{request.ApplicationPath.TrimEnd('/')}";
        }
    }
}
