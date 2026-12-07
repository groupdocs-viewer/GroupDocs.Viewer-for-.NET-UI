using System;
using System.Linq;
using System.Web;

namespace GroupDocs.Viewer.UI.Api.Infrastructure
{
    /// <summary>
    /// The rules a request to the API must pass, added by <c>RequireAuthorization</c>.
    /// </summary>
    internal sealed class AuthorizationRules
    {
        private readonly object _lock = new object();
        private Func<HttpContextBase, bool>[] _rules = Array.Empty<Func<HttpContextBase, bool>>();

        public void Add(Func<HttpContextBase, bool> rule)
        {
            if (rule == null)
                throw new ArgumentNullException(nameof(rule));

            lock (_lock)
                _rules = _rules.Concat(new[] { rule }).ToArray();
        }

        /// <summary>
        /// Answers 401 when a rule fails for an anonymous user, like a challenge in ASP.NET Core,
        /// and 403 when it fails for a signed-in user.
        /// </summary>
        /// <returns><c>true</c> when the request passes every rule.</returns>
        public bool Authorize(HttpContextBase context)
        {
            var rules = _rules;
            if (rules.All(rule => rule(context)))
                return true;

            var response = context.Response;
            response.StatusCode = IsAuthenticated(context) ? 403 : 401;
            // NOTE: the UI reads the status; forms authentication would turn the 401 into a redirect to its login page
            response.SuppressFormsAuthenticationRedirect = true;
            response.TrySkipIisCustomErrors = true;

            return false;
        }

        public static bool IsAuthenticated(HttpContextBase context) =>
            context.User?.Identity?.IsAuthenticated == true;
    }
}
