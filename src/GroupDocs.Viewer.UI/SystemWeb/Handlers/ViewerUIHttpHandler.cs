using System;
using System.Collections.Generic;
using System.Text;
using System.Web;

namespace GroupDocs.Viewer.UI.Handlers
{
    /// <summary>
    /// Serves the UI's index page and files in ASP.NET (System.Web) apps, like the endpoints
    /// that <c>MapGroupDocsViewerUI</c> maps in ASP.NET Core apps.
    /// </summary>
    internal sealed class ViewerUIHttpHandler : IHttpHandler
    {
        // NOTE: the characters that PathString.ToUriComponent() in ASP.NET Core doesn't escape
        private const string PathCharacters =
            "!$&'()*+,-./0123456789:;=@ABCDEFGHIJKLMNOPQRSTUVWXYZ_abcdefghijklmnopqrstuvwxyz~";

        private readonly ViewerUIEndpoint _endpoint;
        private readonly string _filePath;
        private readonly Dictionary<string, string> _routeValues;

        /// <param name="endpoint">What the handlers of the UI share.</param>
        /// <param name="filePath">The path under UIPath, e.g. "main.js", or empty for the index page.</param>
        /// <param name="routeValues">The values of the route parameters in UIPath.</param>
        public ViewerUIHttpHandler(ViewerUIEndpoint endpoint, string filePath, Dictionary<string, string> routeValues)
        {
            _endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
            _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
            _routeValues = routeValues ?? throw new ArgumentNullException(nameof(routeValues));
        }

        public bool IsReusable => false;

        public void ProcessRequest(HttpContext context) =>
            ProcessRequest(new HttpContextWrapper(context));

        internal void ProcessRequest(HttpContextBase context)
        {
            var request = context.Request;
            var response = context.Response;

            if (!_endpoint.Authorization.Authorize(context))
                return;

            if (!string.Equals(request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(request.HttpMethod, "HEAD", StringComparison.OrdinalIgnoreCase))
            {
                response.StatusCode = 405;
                response.AppendHeader("Allow", "GET, HEAD");
                return;
            }

            if (_filePath.Length == 0)
            {
                // NOTE: the page carries the app's path and the viewer's settings, so browsers mustn't keep it
                response.Cache.SetCacheability(HttpCacheability.NoCache);
                response.Cache.SetNoStore();

                var html = _endpoint.RenderIndexPage(GetPathBase(request), _routeValues);
                Write(response, _endpoint.IndexPageContentType, Encoding.UTF8.GetBytes(html));
                return;
            }

            if (_endpoint.Files.TryGetValue(_filePath, out var file))
            {
                Write(response, file.ContentType, file.Content);
                return;
            }

            response.StatusCode = 404;
        }

        private static void Write(HttpResponseBase response, string contentType, byte[] content)
        {
            response.ContentType = contentType;
            response.OutputStream.Write(content, 0, content.Length);
        }

        // NOTE: "" at the root of the site and e.g. "/app" in a virtual directory, as PathBase in ASP.NET Core
        private static string GetPathBase(HttpRequestBase request) =>
            EscapePath((request.ApplicationPath ?? "/").TrimEnd('/'));

        /// <summary>
        /// Escapes a path like <c>PathString.ToUriComponent()</c> in ASP.NET Core: it keeps the characters
        /// that are valid in a path and escape sequences such as %20, and escapes the others in UTF-8.
        /// </summary>
        internal static string EscapePath(string path)
        {
            var builder = new StringBuilder(path.Length);
            var index = 0;

            while (index < path.Length)
            {
                if (IsKept(path, index))
                {
                    var length = path[index] == '%' ? 3 : 1;
                    builder.Append(path, index, length);
                    index += length;
                    continue;
                }

                var start = index;
                while (index < path.Length && !IsKept(path, index))
                    index++;

                builder.Append(Uri.EscapeDataString(path.Substring(start, index - start)));
            }

            return builder.ToString();
        }

        private static bool IsKept(string path, int index) =>
            path[index] == '%'
                ? Uri.IsHexEncoding(path, index)
                : PathCharacters.IndexOf(path[index]) >= 0;
    }
}
