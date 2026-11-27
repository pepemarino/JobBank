using System.Net;

namespace JobBank.Extensions
{
    public static partial class StringExtensions
    {
        public static string ToCanonical(this string str)
        {
            if (string.IsNullOrWhiteSpace(str)) return string.Empty;

            // Decode HTML entities (&amp;, &nbsp;) and strip HTML tags
            // (replacing tags with space so adjacent words don't merge)
            string clean = WebUtility.HtmlDecode(str);
            clean = HtmlTagRegex().Replace(clean, " ");

            // Normalize tech tokens before stripping punctuation
            clean = CPlusPlusRegex().Replace(clean, " cpp ");
            clean = CSharpRegex().Replace(clean, " csharp ");
            clean = DotNetRegex().Replace(clean, " dotnet ");

            // Replace remaining non-alphanumeric characters
            // with spaces (prevents "CI/CD" -> "cicd")
            clean = NonAlphanumericRegex().Replace(clean, " ");

            // Split on any whitespace (spaces, tabs, newlines)
            // and remove stop words
            var words = clean
                .ToLowerInvariant()
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => !StopWords.Contains(w));

            return string.Join(" ", words);
        }
    }
}
