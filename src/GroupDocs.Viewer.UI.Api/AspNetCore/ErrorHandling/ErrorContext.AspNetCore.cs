using System;
using Microsoft.AspNetCore.Http;

namespace GroupDocs.Viewer.UI.Api
{
    public partial record ErrorContext
    {
        /// <summary>
        /// The HTTP context associated with the request.
        /// </summary>
        public HttpContext HttpContext { get; init; }

        /// <summary>
        /// Initializes a new instance of the <see cref="ErrorContext"/> record.
        /// </summary>
        /// <param name="apiMethod">The API method name.</param>
        /// <param name="httpContext">The associated HTTP context.</param>
        /// <exception cref="ArgumentNullException">Thrown if any parameter is null.</exception>
        public ErrorContext(string apiMethod, HttpContext httpContext)
        {
            ApiMethod = apiMethod ?? throw new ArgumentNullException(nameof(apiMethod));
            HttpContext = httpContext ?? throw new ArgumentNullException(nameof(httpContext));
        }
    }
}
