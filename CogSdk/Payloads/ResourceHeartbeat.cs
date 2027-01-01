// Copyright (c) 2026 iEmbodied.ai
//
// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

namespace CogSdk.Payloads
{
    /// <summary>Payload of resource.heartbeat: the resource is alive, with its status and what is in use now.</summary>
    public sealed class ResourceHeartbeat
    {
        /// <summary>The resource.</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>online, offline, degraded or maintenance.</summary>
        public String Status { get; set; } = "online";

        /// <summary>What is in use now, by capacity unit ("cores": 3.5, "memoryGb": 21).</summary>
        public Dictionary<String, Double> Usage { get; set; } = new Dictionary<String, Double>();
    }
}
