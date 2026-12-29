// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

namespace CogSdk.Hosting
{
    /// <summary>Settings of the COG resource agent (configuration section "CogAgent").</summary>
    public sealed class CogAgentOptions
    {
        /// <summary>The COG node. Default http://localhost:5192/.</summary>
        public String CogUrl { get; set; } = "http://localhost:5192/";

        /// <summary>The agent's key file; created on first start when missing.</summary>
        public String KeyFile { get; set; } = "cog-agent.cogkey";

        /// <summary>Account name. Default the machine name.</summary>
        public String AccountName { get; set; } = String.Empty;

        /// <summary>Account kind. Default server.</summary>
        public String AccountKind { get; set; } = "server";

        /// <summary>Record this machine as a server resource. Default true.</summary>
        public Boolean RecordServer { get; set; } = true;

        /// <summary>The machine's resource id. Default "server:" + the machine name in lower case.</summary>
        public String ServerResourceId { get; set; } = String.Empty;

        /// <summary>Endpoint recorded for the machine. Default its host name.</summary>
        public String ServerEndpoint { get; set; } = String.Empty;

        /// <summary>Tags for the machine.</summary>
        public List<String> Tags { get; set; } = new List<String>();

        /// <summary>Visibility of the machine (public or private). Default public.</summary>
        public String Visibility { get; set; } = "public";

        /// <summary>Other resources to record (APIs, services) as part of this server.</summary>
        public List<CogAgentResource> Resources { get; set; } = new List<CogAgentResource>();

        /// <summary>Seconds between heartbeats (each one is a transaction on the chain). Default 300.</summary>
        public Int32 HeartbeatSeconds { get; set; } = 300;

        /// <summary>Update the recorded capacity when it changes by more than this fraction (memory added, disk grown). Default 0.05.</summary>
        public Double CapacityChangeThreshold { get; set; } = 0.05;

        /// <summary>Seconds to wait after a failure before trying again. Default 30.</summary>
        public Int32 RetrySeconds { get; set; } = 30;
    }
}
