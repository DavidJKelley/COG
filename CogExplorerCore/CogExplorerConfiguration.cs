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
