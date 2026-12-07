using System;
using System.Linq;
using System.Web;
using GroupDocs.Viewer.UI.Api.Infrastructure;

namespace GroupDocs.Viewer.UI.Api
{
    /// <summary>
    /// Sets who can use the viewer's API that <c>MapGroupDocsViewerApi</c> mapped.
    /// </summary>
    /// <remarks>
    /// The API's handlers don't run MVC or Web API filters, so <c>[Authorize]</c> doesn't cover them.
    /// A request that fails a rule gets 401 when the user isn't signed in and 403 when the user is.
    /// </remarks>
    public sealed class GroupDocsViewerApiRouteBuilder
    {
        private readonly AuthorizationRules _authorization;

        internal GroupDocsViewerApiRouteBuilder(AuthorizationRules authorization)
        {
            _authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
        }

        /// <summary>
        /// Lets only signed-in users use the API.
        /// </summary>
        /// <returns>This builder, to add more rules; a request must pass all of them.</returns>
        public GroupDocsViewerApiRouteBuilder RequireAuthorization()
        {
            _authorization.Add(AuthorizationRules.IsAuthenticated);
            return this;
        }

        /// <summary>
        /// Lets only signed-in users in at least one of the roles use the API.
        /// </summary>
        /// <param name="roles">The roles, as <see cref="System.Security.Principal.IPrincipal.IsInRole"/> checks them.</param>
        /// <returns>This builder, to add more rules; a request must pass all of them.</returns>
        public GroupDocsViewerApiRouteBuilder RequireAuthorization(params string[] roles)
        {
            if (roles == null)
                throw new ArgumentNullException(nameof(roles));

            var requiredRoles = roles.ToArray();
            _authorization.Add(context => AuthorizationRules.IsAuthenticated(context)
                && (requiredRoles.Length == 0 || requiredRoles.Any(context.User.IsInRole)));

            return this;
        }

        /// <summary>
        /// Lets only the requests for which <paramref name="isAuthorized"/> returns <c>true</c> use the API.
        /// </summary>
        /// <param name="isAuthorized">Decides from the request, e.g. from <see cref="HttpContextBase.User"/>.</param>
        /// <returns>This builder, to add more rules; a request must pass all of them.</returns>
        public GroupDocsViewerApiRouteBuilder RequireAuthorization(Func<HttpContextBase, bool> isAuthorized)
        {
            if (isAuthorized == null)
                throw new ArgumentNullException(nameof(isAuthorized));

            _authorization.Add(isAuthorized);
            return this;
        }
    }
}
