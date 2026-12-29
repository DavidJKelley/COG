// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using Microsoft.Extensions.Configuration;

namespace CogExplorerCore
{
    /// <summary>CogExplorer's configuration: appsettings.json beside the program, then environment variables.</summary>
    public static class CogExplorerConfiguration
    {
        /// <summary>Builds the configuration: appsettings.json, environment variables, the overrides.</summary>
        public static IConfigurationRoot Load(String? folder = null, IEnumerable<KeyValuePair<String, String?>>? overrides = null)
        {
            ConfigurationBuilder builder = new ConfigurationBuilder();
            builder.SetBasePath(folder ?? AppContext.BaseDirectory);
            builder.AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);
            builder.AddEnvironmentVariables();
            if (overrides != null)
            {
                builder.AddInMemoryCollection(overrides);
            }
            return builder.Build();
        }

        /// <summary>One line on where the settings came from (never the values).</summary>
        public static String Describe(IConfiguration configuration)
        {
            return "Local settings only (appsettings.json and environment variables)";
        }
    }
}
