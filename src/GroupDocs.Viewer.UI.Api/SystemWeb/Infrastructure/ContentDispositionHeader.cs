using System.Text;

namespace GroupDocs.Viewer.UI.Api.Infrastructure
{
    /// <summary>
    /// The Content-Disposition header that ASP.NET Core sends with a file to download: the file name in ASCII,
    /// with '_' for other characters, and the whole name in UTF-8 as filename* (RFC 6266).
    /// </summary>
    internal static class ContentDispositionHeader
    {
        private const string HexDigits = "0123456789ABCDEF";

        public static string Attachment(string fileName) =>
            $"attachment; filename={QuoteIfNeeded(ReplaceNonAsciiCharacters(fileName))}; filename*=UTF-8''{EncodeExtendedValue(fileName)}";

        private static string ReplaceNonAsciiCharacters(string value)
        {
            var builder = new StringBuilder(value.Length);
            foreach (var c in value)
                builder.Append(c > 0x7F ? '_' : c);

            return builder.ToString();
        }

        private static string QuoteIfNeeded(string value)
        {
            var needsQuotes = false;
            if (value.Length > 1 && value[0] == '"' && value[value.Length - 1] == '"')
            {
                value = value.Substring(1, value.Length - 2);
                needsQuotes = true;
            }
            else if (!IsToken(value))
            {
                needsQuotes = true;
            }

            if (!needsQuotes)
                return value;

            if (value.IndexOfAny(new[] { '\\', '"' }) < 0)
                return $"\"{value}\"";

            var builder = new StringBuilder(value.Length + 4).Append('"');
            foreach (var c in value)
            {
                if (c == '\\' || c == '"')
                    builder.Append('\\').Append(c);
                else if (c <= '\u001F' || c == '\u007F')
                    builder.Append('_');
                else
                    builder.Append(c);
            }

            return builder.Append('"').ToString();
        }

        // NOTE: attr-char of RFC 5987, the token characters other than '*', '\'' and '%'
        private static string EncodeExtendedValue(string value)
        {
            var builder = new StringBuilder(value.Length * 3);
            foreach (var b in Encoding.UTF8.GetBytes(value))
            {
                var c = (char)b;
                if (b < 0x80 && IsTokenCharacter(c) && c != '*' && c != '\'' && c != '%')
                    builder.Append(c);
                else
                    builder.Append('%').Append(HexDigits[b >> 4]).Append(HexDigits[b & 0xF]);
            }

            return builder.ToString();
        }

        private static bool IsToken(string value)
        {
            foreach (var c in value)
            {
                if (!IsTokenCharacter(c))
                    return false;
            }

            return true;
        }

        // NOTE: tchar of RFC 9110
        private static bool IsTokenCharacter(char c) =>
            (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')
            || "!#$%&'*+-.^_`|~".IndexOf(c) >= 0;
    }
}
