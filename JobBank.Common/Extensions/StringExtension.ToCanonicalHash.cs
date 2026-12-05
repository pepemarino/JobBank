using System.Security.Cryptography;
using System.Text;

namespace JobBank.Extensions
{
    public static partial class StringExtensions
    {
        public static string ToCanonicalHash(this string str)
        {
            if (string.IsNullOrWhiteSpace(str)) return string.Empty;

            // Uses compile-time generated state machines (zero runtime parsing)
            string clean = HtmlTagRegex().Replace(str, string.Empty);
            clean = CleanupRegex().Replace(clean, string.Empty);

            // Avoids allocating an intermediate lowercased copy of the whole string
            var words = clean.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                             .Where(w => !StopHashWords.Contains(w))
                             .Select(w => w.ToLowerInvariant());

            string essence = string.Join(' ', words);

            // Static HashData avoids allocating a SHA256 instance + using block (.NET 5+)
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(essence));

            // Direct lowercase hex conversion without extra string allocation (.NET 9+)
            return Convert.ToHexStringLower(bytes);
        }
    }
}
