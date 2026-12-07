using Microsoft.AspNetCore.Http;

namespace GroupDocs.Viewer.UI.Core.Extensions
{
    public static partial class PathExtensionsExtensions
    {
        public static string AppendPathBase(this string resourcePath, PathString pathBase) =>
            $"{pathBase}{resourcePath}";
    }
}
