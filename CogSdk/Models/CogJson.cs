// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace CogSdk.Models
{
    /// <summary>The JSON settings every part of COG uses: camelCase names, case-insensitive reading, nulls left out.</summary>
    public static class CogJson
    {
        /// <summary>Compact JSON (transaction payloads, API bodies, stored blocks).</summary>
        public static JsonSerializerOptions Options { get; } = Create(false);

        /// <summary>Indented JSON (key files, CLI output).</summary>
        public static JsonSerializerOptions Indented { get; } = Create(true);

        /// <summary>Serialises a value compactly.</summary>
        public static String Serialize<T>(T value)
        {
            return JsonSerializer.Serialize(value, Options);
        }

        /// <summary>Serialises a value of a runtime type compactly.</summary>
        public static String Serialize(Object value, Type type)
        {
            return JsonSerializer.Serialize(value, type, Options);
        }

        /// <summary>Reads a value; throws InvalidDataException on empty or invalid JSON.</summary>
        public static T Deserialize<T>(String json)
        {
            if (String.IsNullOrWhiteSpace(json))
            {
                throw new InvalidDataException("Empty JSON where a " + typeof(T).Name + " was expected.");
            }
            try
            {
                return JsonSerializer.Deserialize<T>(json, Options) ?? throw new InvalidDataException("Null JSON where a " + typeof(T).Name + " was expected.");
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException("Invalid JSON for a " + typeof(T).Name + ": " + exception.Message, exception);
            }
        }

        /// <summary>Builds the settings.</summary>
        private static JsonSerializerOptions Create(Boolean indented)
        {
            JsonSerializerOptions options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                WriteIndented = indented,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };
            options.MakeReadOnly(populateMissingResolver: true);
            return options;
        }
    }
}
