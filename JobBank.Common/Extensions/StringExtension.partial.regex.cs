using System.Text.RegularExpressions;

namespace JobBank.Extensions
{
    public static partial class StringExtensions
    {
        #region Generated Regex Patterns Roslyin Source Generator ToCanonical

        private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "the", "and", "a", "an", "of", "to", "in", "is", "for", "with", "on", "as", "at", "by"
        };

        [GeneratedRegex("<[^>]+>")]
        private static partial Regex HtmlTagRegex();

        [GeneratedRegex(@"\bC\+\+", RegexOptions.IgnoreCase)]
        private static partial Regex CPlusPlusRegex();

        [GeneratedRegex(@"\bC#", RegexOptions.IgnoreCase)]
        private static partial Regex CSharpRegex();

        [GeneratedRegex(@"(?<![a-zA-Z0-9])\.NET\b", RegexOptions.IgnoreCase)]
        private static partial Regex DotNetRegex();

        [GeneratedRegex("[^a-zA-Z0-9]+")]
        private static partial Regex NonAlphanumericRegex();

        #endregion Generated Regex Patterns Roslyin Source Generator ToCanonical

        #region

        [GeneratedRegex(@"C\+\+|(?<!\.)\.(?!NET)|[^a-zA-Z0-9\s#.]", RegexOptions.IgnoreCase)]
        private static partial Regex CleanupRegex();

        // Static readonly avoids allocating this array on every method call
        private static readonly HashSet<string> StopHashWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "the", "and", "a", "of", "to", "in", "is"
        };

        #endregion
    }
}
