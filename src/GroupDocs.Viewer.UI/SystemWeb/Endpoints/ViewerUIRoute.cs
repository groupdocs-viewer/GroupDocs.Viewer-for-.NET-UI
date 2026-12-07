using System;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Routing;
using GroupDocs.Viewer.UI.Handlers;

namespace GroupDocs.Viewer.UI.Endpoints
{
    /// <summary>
    /// The route of the UI, e.g. "viewer/{*path}". It takes every URL under UIPath and the UI answers 404 for
    /// the files it doesn't have: IIS answers a URL under the path of the UI's handler in web.config with a 500 error
    /// when no route takes it, because its TransferRequestHandler executes the URL again and again.
    /// </summary>
    internal sealed class ViewerUIRoute : Route
    {
        public const string FilePathKey = "gdvFilePath";

        public ViewerUIRoute(string uiPath, IRouteHandler routeHandler)
            : base($"{uiPath.Trim('/')}/{{*{FilePathKey}}}", routeHandler)
        {
        }

        // NOTE: so that URL generation of the app, e.g. Url.Action in MVC, never picks this route
        public override VirtualPathData GetVirtualPath(RequestContext requestContext, RouteValueDictionary values) =>
            null;
    }

    internal sealed class ViewerUIRouteHandler : IRouteHandler
    {
        private readonly ViewerUIEndpoint _endpoint;

        public ViewerUIRouteHandler(ViewerUIEndpoint endpoint)
        {
            _endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        }

        public IHttpHandler GetHttpHandler(RequestContext requestContext)
        {
            var values = requestContext.RouteData.Values;
            var filePath = values[ViewerUIRoute.FilePathKey] as string ?? string.Empty;

            // NOTE: the values of route parameters in UIPath, e.g. {tenant}, which the index page puts in its URLs
            var routeValues = values
                .Where(value => value.Key != ViewerUIRoute.FilePathKey)
                .ToDictionary(value => value.Key, value => Convert.ToString(value.Value, CultureInfo.InvariantCulture));

            return new ViewerUIHttpHandler(_endpoint, filePath, routeValues);
        }
    }
}
