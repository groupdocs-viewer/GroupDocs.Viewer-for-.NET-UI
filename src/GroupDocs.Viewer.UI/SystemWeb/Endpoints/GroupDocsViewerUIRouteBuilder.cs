using System;
using System.Linq;
using System.Web;
using GroupDocs.Viewer.UI.Infrastructure;

namespace GroupDocs.Viewer.UI
{
    /// <summary>
    /// Sets who can open the viewer's UI that <c>MapGroupDocsViewerUI</c> mapped.
    /// </summary>
    /// <remarks>
    /// The UI's handler doesn't run MVC filters, so <c>[Authorize]</c> doesn't cover it. A request that fails a rule
    /// gets 401 when the user isn't signed in, which forms authentication turns into a redirect to its login page,
    /// and 403 when the user is. Protect the API with <c>MapGroupDocsViewerApi(...).RequireAuthorization()</c> too.
    /// </remarks>
    public sealed class GroupDocsViewerUIRouteBuilder
    {
        private readonly AuthorizationRules _authorization;

        internal GroupDocsViewerUIRouteBuilder(AuthorizationRules authorization)
        {
            _authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
        }

        /// <summary>
        /// Lets only signed-in users open the UI.
        /// </summary>
        /// <returns>This builder, to add more rules; a request must pass all of them.</returns>
        public GroupDocsViewerUIRouteBuilder RequireAuthorization()
        {
            _authorization.Add(AuthorizationRules.IsAuthenticated);
            return this;
        }

        /// <summary>
        /// Lets only signed-in users in at least one of the roles open the UI.
        /// </summary>
        /// <param name="roles">The roles, as <see cref="System.Security.Principal.IPrincipal.IsInRole"/> checks them.</param>
        /// <returns>This builder, to add more rules; a request must pass all of them.</returns>
        public GroupDocsViewerUIRouteBuilder RequireAuthorization(params string[] roles)
        {
            if (roles == null)
                throw new ArgumentNullException(nameof(roles));

            var requiredRoles = roles.ToArray();
            _authorization.Add(context => AuthorizationRules.IsAuthenticated(context)
                && (requiredRoles.Length == 0 || requiredRoles.Any(context.User.IsInRole)));

            return this;
        }

        /// <summary>
        /// Lets only the requests for which <paramref name="isAuthorized"/> returns <c>true</c> open the UI.
        /// </summary>
        /// <param name="isAuthorized">Decides from the request, e.g. from <see cref="HttpContextBase.User"/>.</param>
        /// <returns>This builder, to add more rules; a request must pass all of them.</returns>
        public GroupDocsViewerUIRouteBuilder RequireAuthorization(Func<HttpContextBase, bool> isAuthorized)
        {
            if (isAuthorized == null)
                throw new ArgumentNullException(nameof(isAuthorized));

            _authorization.Add(isAuthorized);
            return this;
        }
    }
}
