using System.Text.Json;

namespace JobBank.Extensions
{
    public static partial class StringExtensions
    {                
        /// <summary>
        /// Do not use this for Job Description.  This is better for skill analysis
        /// For example, these two strings will create the same hass:
        /// C#, MSSQL, Web API
        /// and
        /// MsSQL, C#,web api
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public static string ToDenormalizedHash(this string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            var normalizedString = input
                .Split(',', StringSplitOptions.RemoveEmptyEntries) // Split by comma
                .Select(s => s.Trim().ToLowerInvariant())          // Remove spaces & lowercase
                .OrderBy(s => s)                                   // Sort alphabetically
                .Aggregate((current, next) => $"{current}|{next}"); // Join with a delimiter

            using var sha256 = System.Security.Cryptography.SHA256.Create();
            byte[] bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(normalizedString));
            return Convert.ToHexString(bytes).ToLower();
        }

        /// <summary>
        /// Normalizes a comma-separated string by trimming spaces, converting to lowercase, 
        /// and sorting alphabetically.
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public static List<string> ToDenormalized(this string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return new List<string>();

            return input
                .Split(',', StringSplitOptions.RemoveEmptyEntries) // Split by comma
                .Select(s => s.Trim().ToLowerInvariant())          // Remove spaces & lowercase
                .OrderBy(s => s).ToList();                         // Sort alphabetically                            
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="text"></param>
        /// <returns></returns>
        public static string StringNormalize(this string text)
        {
            return text
                .Replace("\r\n", "\n")
                .Replace("•", "-")
                .Replace("–", "-")
                .Replace("—", "-")
                .Trim();
        }

        public static bool IsAnyOf<T>(this T value, params T[] options)
        {
            if (value == null || options == null) return false;
            return options.Contains(value);
        }

        public static bool ContainsAny(this string self, params string[] keywords)
        {
            if (string.IsNullOrEmpty(self) || keywords == null) return false;

            return keywords.Any(k => self.Contains(k, StringComparison.OrdinalIgnoreCase));
        }

        public static string ExtractJson(this string rawResponse)
        {
            if (string.IsNullOrWhiteSpace(rawResponse))
                return rawResponse;

            // Remove leading ```json or ``` if present
            rawResponse = rawResponse.Trim();

            if (rawResponse.StartsWith("```"))
            {
                int firstNewLine = rawResponse.IndexOf('\n');
                int lastFence = rawResponse.LastIndexOf("```");

                if (firstNewLine >= 0 && lastFence > firstNewLine)
                {
                    rawResponse = rawResponse.Substring(firstNewLine + 1, lastFence - firstNewLine - 1);
                }
            }

            return rawResponse.Trim();
        }

        /// <summary>
        /// Use the callback for additional checks beyond just "is it valid JSON".  
        /// For example, you might want to check that certain required properties are present, 
        /// or that certain values meet specific criteria.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="json"></param>
        /// <param name="options"></param>
        /// <param name="additionalCheck"></param>
        /// <returns></returns>
        public static bool IsValidJson<T>(
             this string json,
             JsonSerializerOptions options,
             Func<T, bool>? additionalCheck = null)
        {
            try
            {
                var obj = JsonSerializer.Deserialize<T>(json, options);
                if (obj is null) return false;

                return additionalCheck == null || additionalCheck(obj);
            }
            catch
            {
                return false;
            }
        }
    }
}
