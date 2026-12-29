// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Globalization;

namespace CogCli
{
    /// <summary>
    /// The command line split into words (the command and its positional values) and --options (--name value, or a bare
    /// --flag). Option names are case-insensitive.
    /// </summary>
    public sealed class CliArguments
    {
        private readonly Dictionary<String, String> _options = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);
        private readonly List<String> _words = new List<String>();

        /// <summary>Parses the arguments.</summary>
        public CliArguments(IEnumerable<String> args)
        {
            List<String> list = (args ?? Enumerable.Empty<String>()).ToList();
            for (Int32 index = 0; index < list.Count; index++)
            {
                String arg = list[index];
                if (arg.StartsWith("--", StringComparison.Ordinal) && arg.Length > 2)
                {
                    String name = arg.Substring(2);
                    Int32 equals = name.IndexOf('=');
                    if (equals > 0)
                    {
                        _options[name.Substring(0, equals)] = name.Substring(equals + 1);
                    }
                    else if (index + 1 < list.Count && !list[index + 1].StartsWith("--", StringComparison.Ordinal))
                    {
                        _options[name] = list[++index];
                    }
                    else
                    {
                        _options[name] = "true";
                    }
                }
                else
                {
                    _words.Add(arg);
                }
            }
        }

        /// <summary>The positional words.</summary>
        public IReadOnlyList<String> Words => _words;

        /// <summary>A positional word, or null.</summary>
        public String? Word(Int32 index)
        {
            return index < _words.Count ? _words[index] : null;
        }

        /// <summary>An option's value, or null.</summary>
        public String? Get(String name)
        {
            return _options.TryGetValue(name, out String? value) ? value : null;
        }

        /// <summary>An option's value, or the fallback.</summary>
        public String Get(String name, String fallback)
        {
            return Get(name) ?? fallback;
        }

        /// <summary>An option's value; throws a usage error when missing.</summary>
        public String Require(String name)
        {
            String? value = Get(name);
            if (String.IsNullOrWhiteSpace(value) || value == "true")
            {
                throw new CliUsageException("--" + name + " is required.");
            }
            return value;
        }

        /// <summary>Whether a flag is set.</summary>
        public Boolean Has(String name)
        {
            String? value = Get(name);
            return value != null && !value.Equals("false", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>An integer option.</summary>
        public Int64 GetInt(String name, Int64 fallback)
        {
            String? value = Get(name);
            if (value == null)
            {
                return fallback;
            }
            return Int64.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out Int64 number) ? number : throw new CliUsageException("--" + name + " must be a whole number.");
        }

        /// <summary>A comma separated list option.</summary>
        public List<String> GetList(String name)
        {
            return (Get(name) ?? String.Empty).Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }

        /// <summary>A "unit=number,unit=number" option.</summary>
        public Dictionary<String, Double> GetAmounts(String name)
        {
            return ParseAmounts(Get(name));
        }

        /// <summary>A "key=value,key=value" option.</summary>
        public Dictionary<String, String> GetPairs(String name)
        {
            Dictionary<String, String> pairs = new Dictionary<String, String>(StringComparer.Ordinal);
            foreach (String part in GetList(name))
            {
                Int32 equals = part.IndexOf('=');
                if (equals <= 0)
                {
                    throw new CliUsageException($"--{name} takes key=value pairs; \"{part}\" has no '='.");
                }
                pairs[part.Substring(0, equals).Trim()] = part.Substring(equals + 1).Trim();
            }
            return pairs;
        }

        /// <summary>Parses "cores=2,memoryGb=8" (also ';' between pairs).</summary>
        public static Dictionary<String, Double> ParseAmounts(String? text)
        {
            Dictionary<String, Double> amounts = new Dictionary<String, Double>(StringComparer.Ordinal);
            foreach (String part in (text ?? String.Empty).Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                Int32 equals = part.IndexOf('=');
                if (equals <= 0 || !Double.TryParse(part.Substring(equals + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out Double value))
                {
                    throw new CliUsageException($"\"{part}\" is not unit=number.");
                }
                amounts[part.Substring(0, equals).Trim()] = value;
            }
            return amounts;
        }

        /// <summary>A time: an ISO date or a span from now such as 30m, 12h, 7d.</summary>
        public static DateTimeOffset? ParseExpiry(String? text, DateTimeOffset now)
        {
            if (String.IsNullOrWhiteSpace(text))
            {
                return null;
            }
            String value = text.Trim();
            Char unit = Char.ToLowerInvariant(value[^1]);
            if ("smhd".Contains(unit) && Double.TryParse(value[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out Double amount))
            {
                return unit switch
                {
                    's' => now.AddSeconds(amount),
                    'm' => now.AddMinutes(amount),
                    'h' => now.AddHours(amount),
                    _ => now.AddDays(amount)
                };
            }
            if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset date))
            {
                return date;
            }
            throw new CliUsageException($"\"{text}\" is not a date or a span such as 30m, 12h or 7d.");
        }
    }
}
