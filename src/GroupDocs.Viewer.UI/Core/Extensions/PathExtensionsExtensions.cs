using System.Collections.Generic;

namespace GroupDocs.Viewer.UI.Core.Extensions
{
    public static partial class PathExtensionsExtensions
    {
        public static string ReplacePatternsWithRouteValues(this string resourcePath, Dictionary<string, string> routeValues)
        {
            foreach (KeyValuePair<string, string> keyValue in routeValues)
            {
                resourcePath = resourcePath.Replace($"{{{keyValue.Key}}}", keyValue.Value);
            }

            return resourcePath;
        }
    }
}
