using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Routing;
using GroupDocs.Viewer.UI.Api.Handlers;

namespace GroupDocs.Viewer.UI.Api.Endpoints
{
    /// <summary>
    /// The route of the API's methods, e.g. "viewer-api/{method}". URLs of other methods fall through to the app's routes.
    /// </summary>
    internal sealed class ViewerApiRoute : Route
    {
        public const string ApiMethodKey = "gdvApiMethod";

        /// <summary>
        /// Marks the API's routes, so that <c>MapGroupDocsViewerUI</c> puts its route after them:
        /// the UI's route takes every URL under its path, which may contain the API's path.
        /// </summary>
        public const string DataTokenKey = "GroupDocs.Viewer.UI.Api";

        // NOTE: the HTTP method of each API method, as ViewerController's attributes give it in ASP.NET Core apps
        private static readonly Dictionary<string, string> HttpMethods = new Dictionary<string, string>
        {
            [ApiNames.API_METHOD_LIST_DIR] = "POST",
            [ApiNames.API_METHOD_UPLOAD_FILE] = "POST",
            [ApiNames.API_METHOD_VIEW_DATA] = "POST",
            [ApiNames.API_METHOD_CREATE_PAGES] = "POST",
            [ApiNames.API_METHOD_CREATE_PDF] = "POST",
            [ApiNames.API_METHOD_GET_PAGE] = "GET",
            [ApiNames.API_METHOD_GET_THUMB] = "GET",
            [ApiNames.API_METHOD_GET_PDF] = "GET",
            [ApiNames.API_METHOD_GET_RESOURCE] = "GET",
        };

        public ViewerApiRoute(string apiPath, IRouteHandler routeHandler)
            : base(
                GetUrl(apiPath),
                defaults: null,
                // NOTE: a regular expression that ASP.NET matches case-insensitively, like ASP.NET Core matches routes
                constraints: new RouteValueDictionary
                {
                    [ApiMethodKey] = string.Join("|", HttpMethods.Keys.Select(Regex.Escape))
                },
                dataTokens: new RouteValueDictionary { [DataTokenKey] = true },
                routeHandler)
        {
        }

        /// <summary>
        /// The HTTP method the API method answers.
        /// </summary>
        /// <param name="apiMethod">An API method in lower case, e.g. "view-data".</param>
        public static string GetHttpMethod(string apiMethod) => HttpMethods[apiMethod];

        // NOTE: so that URL generation of the app, e.g. Url.Action in MVC, never picks this route
        public override VirtualPathData GetVirtualPath(RequestContext requestContext, RouteValueDictionary values) =>
            null;

        private static string GetUrl(string apiPath)
        {
            var relativePath = apiPath.Trim('/');

            return relativePath.Length == 0
                ? $"{{{ApiMethodKey}}}"
                : $"{relativePath}/{{{ApiMethodKey}}}";
        }
    }

    internal sealed class ViewerApiRouteHandler : IRouteHandler
    {
        private readonly ViewerApiEndpoint _endpoint;

        public ViewerApiRouteHandler(ViewerApiEndpoint endpoint)
        {
            _endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        }

        public IHttpHandler GetHttpHandler(RequestContext requestContext)
        {
            // NOTE: the URL may have any case, the names of the API methods are in lower case
            var apiMethod = ((string)requestContext.RouteData.Values[ViewerApiRoute.ApiMethodKey]).ToLowerInvariant();

            return new ViewerApiHttpHandler(_endpoint, apiMethod);
        }
    }
}
