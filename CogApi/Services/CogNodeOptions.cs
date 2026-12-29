// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

namespace CogApi.Services
{
    /// <summary>
    /// Settings of a COG node (configuration section "Cog"; the chain settings in the same section are CogChain.CogChainOptions).
    /// </summary>
    public sealed class CogNodeOptions
    {
        /// <summary>Where blocks are kept: File (default), Postgres (ConnectionStrings:Cog, schema cog) or Memory.</summary>
        public String Store { get; set; } = "File";

        /// <summary>Folder of the chain file and the validator key. Default cog-data (next to the service).</summary>
        public String DataFolder { get; set; } = "cog-data";

        /// <summary>The node's validator key file. Default DataFolder\validator.cogkey; created when missing and CreateKey is true.</summary>
        public String ValidatorKeyFile { get; set; } = String.Empty;

        /// <summary>The validator key itself (base64 PKCS#8, for example an environment variable from a key vault); wins over the file.</summary>
        public String ValidatorPrivateKey { get; set; } = String.Empty;

        /// <summary>Create the key file when it is missing. Default true.</summary>
        public Boolean CreateKey { get; set; } = true;

        /// <summary>Seal blocks when this node's key is a validator. Default true.</summary>
        public Boolean Seal { get; set; } = true;

        /// <summary>Other COG nodes to sync blocks with and pass transactions to.</summary>
        public List<String> Peers { get; set; } = new List<String>();

        /// <summary>Seconds between syncs with the peers. Default 10.</summary>
        public Int32 PeerSyncSeconds { get; set; } = 10;

        /// <summary>Refuse unsigned reads (everything but /, /health and /api/cog/status). Default false.</summary>
        public Boolean RequireSignedReads { get; set; }

        /// <summary>Most a signed request's timestamp may differ from the node's clock, in seconds. Default 300.</summary>
        public Int32 MaxRequestSkewSeconds { get; set; } = 300;
    }
}
