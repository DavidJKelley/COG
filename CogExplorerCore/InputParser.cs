using System.Globalization;

namespace CogExplorerCore
{
    /// <summary>Reads what people type in CogExplorer's forms: amounts, durations, lists and key=value pairs.</summary>
    public static class InputParser
    {
        /// <summary>"cores=2, memoryGb=4" as amounts; throws FormatException on a bad entry.</summary>
        public static Dictionary<String, Double> Amounts(String? text)
        {
            Dictionary<String, Double> amounts = new Dictionary<String, Double>(StringComparer.Ordinal);
            foreach (KeyValuePair<String, String> pair in Pairs(text))
            {
                if (!Double.TryParse(pair.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out Double value) || value < 0 || Double.IsNaN(value) || Double.IsInfinity(value))
                {
                    throw new FormatException($"\"{pair.Key}={pair.Value}\" is not an amount (use name=number, for example cores=2).");
                }
                amounts[pair.Key] = value;
            }
            return amounts;
        }

        /// <summary>"key=value; key2=value2" (comma, semicolon or new line separated) as pairs; throws FormatException without "=".</summary>
        public static Dictionary<String, String> Pairs(String? text)
        {
            Dictionary<String, String> pairs = new Dictionary<String, String>(StringComparer.Ordinal);
            foreach (String entry in List(text))
            {
                Int32 equals = entry.IndexOf('=');
                if (equals <= 0)
                {
                    throw new FormatException($"\"{entry}\" is not name=value.");
                }
                pairs[entry[..equals].Trim()] = entry[(equals + 1)..].Trim();
            }
            return pairs;
        }

        /// <summary>A comma, semicolon or new-line separated list, trimmed, without empty entries.</summary>
        public static List<String> List(String? text)
        {
            return (text ?? String.Empty).Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }

        /// <summary>
        /// A duration: "90" (seconds), "30s", "15m", "2h", "7d" or "1w". Empty gives the fallback (or null when none).
        /// Throws FormatException otherwise.
        /// </summary>
        public static TimeSpan? Duration(String? text, TimeSpan? fallback = null)
        {
            String value = (text ?? String.Empty).Trim().ToLowerInvariant();
            if (value.Length == 0 || value == "never" || value == "none")
            {
                return fallback;
            }
            Char unit = Char.IsLetter(value[^1]) ? value[^1] : 's';
            String number = Char.IsLetter(value[^1]) ? value[..^1] : value;
            if (!Double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out Double amount) || amount <= 0)
            {
                throw new FormatException($"\"{text}\" is not a duration (for example 30m, 2h or 7d).");
            }
            return unit switch
            {
                's' => TimeSpan.FromSeconds(amount),
                'm' => TimeSpan.FromMinutes(amount),
                'h' => TimeSpan.FromHours(amount),
                'd' => TimeSpan.FromDays(amount),
                'w' => TimeSpan.FromDays(amount * 7),
                _ => throw new FormatException($"\"{text}\" has an unknown unit (use s, m, h, d or w).")
            };
        }
    }
}
