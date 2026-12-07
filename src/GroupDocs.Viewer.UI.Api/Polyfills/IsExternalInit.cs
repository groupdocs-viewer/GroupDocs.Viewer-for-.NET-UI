#if NETFRAMEWORK
namespace System.Runtime.CompilerServices
{
    /// <summary>
    /// Lets the compiler emit the <c>init</c> accessors of records such as <see cref="GroupDocs.Viewer.UI.Api.ErrorContext"/>
    /// for .NET Framework, which doesn't have this type.
    /// </summary>
    internal static class IsExternalInit
    {
    }
}
#endif
