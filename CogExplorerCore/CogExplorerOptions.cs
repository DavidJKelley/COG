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
    /// <summary>
    /// CogExplorer's settings: CogApi:Url and the CogExplorer section (from
    /// appsettings.json beside the program, then environment variables such as CogApi__Url).
    /// </summary>
    public sealed class CogExplorerOptions
    {
        /// <summary>The configuration section.</summary>
        public const String ServiceName = "CogExplorer";

        /// <summary>The COG node. Default http://localhost:5192/.</summary>
        public String CogApiUrl { get; set; } = "http://localhost:5192/";

        /// <summary>HTTP timeout in seconds. Default 30.</summary>
        public Int32 TimeoutSeconds { get; set; } = 30;

        /// <summary>The wallet folder (key files). Default %APPDATA%\CogExplorer\wallet.</summary>
        public String WalletFolder { get; set; } = String.Empty;

        /// <summary>Blocks per page. Default 50.</summary>
        public Int32 BlockPageSize { get; set; } = 50;

        /// <summary>Most resources and accounts listed. Default 500.</summary>
        public Int32 ListLimit { get; set; } = 500;

        /// <summary>How long a wallet action waits for its block, in seconds. Default 60.</summary>
        public Int32 ConfirmationTimeoutSeconds { get; set; } = 60;

        /// <summary>The wallet folder to use (the default when none is set).</summary>
        public String ResolvedWalletFolder => String.IsNullOrWhiteSpace(WalletFolder)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CogExplorer", "wallet")
            : Environment.ExpandEnvironmentVariables(WalletFolder);

        /// <summary>Reads the options from configuration.</summary>
        public static CogExplorerOptions From(IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            CogExplorerOptions options = new CogExplorerOptions();
            configuration.GetSection(ServiceName).Bind(options);
            String? url = configuration["CogApi:Url"];
            if (!String.IsNullOrWhiteSpace(url))
            {
                options.CogApiUrl = url;
            }
            if (!Uri.TryCreate(options.CogApiUrl, UriKind.Absolute, out _))
            {
                throw new InvalidDataException("CogApi:Url is not a URL: " + options.CogApiUrl);
            }
            return options;
        }
    }
}
