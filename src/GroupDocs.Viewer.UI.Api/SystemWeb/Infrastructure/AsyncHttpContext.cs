using System.Threading;
using System.Web;

namespace GroupDocs.Viewer.UI.Api.Infrastructure
{
    /// <summary>
    /// The current request, like <see cref="HttpContext.Current"/>, but it also reaches code that runs after an
    /// <c>await</c> without the ASP.NET synchronization context, e.g. after <c>ConfigureAwait(false)</c> in a library,
    /// where <see cref="HttpContext.Current"/> is <c>null</c>.
    /// </summary>
    internal static class AsyncHttpContext
    {
        private static readonly AsyncLocal<HttpContextBase> Context = new AsyncLocal<HttpContextBase>();

        /// <summary>
        /// The request that the viewer's handler set for the code it calls, otherwise <see cref="HttpContext.Current"/>,
        /// or <c>null</c> outside a request.
        /// </summary>
        /// <remarks>
        /// A value set in an async method is seen by the code that method calls, and is gone when the method returns.
        /// </remarks>
        public static HttpContextBase Current
        {
            get
            {
                if (Context.Value != null)
                    return Context.Value;

                var current = HttpContext.Current;
                return current == null ? null : new HttpContextWrapper(current);
            }
            set => Context.Value = value;
        }
    }
}
