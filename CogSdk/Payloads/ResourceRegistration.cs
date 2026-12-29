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
    /// <summary>Payload of resource.register: a resource recorded on the chain, owned by the sender.</summary>
    public sealed class ResourceRegistration
    {
        /// <summary>The resource's id: lower-case letters, digits, '.', '-', '_' and ':' (for example "server:web-01" or "api:weather"). Unique on the chain.</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>A display name.</summary>
        public String Name { get; set; } = String.Empty;

        /// <summary>What it is (CogResourceKinds: server, cpu, memory, storage, gpu, network, api, service, dataset, model...).</summary>
        public String Kind { get; set; } = "server";

        /// <summary>What it is for.</summary>
        public String Description { get; set; } = String.Empty;

        /// <summary>Where to reach it (a URL for an API or service, a host name for a server).</summary>
        public String Endpoint { get; set; } = String.Empty;

        /// <summary>How much of it there is, by unit ("cores": 16, "memoryGb": 64, "storageGb": 2000, "requestsPerMinute": 600).</summary>
        public Dictionary<String, Double> Capacity { get; set; } = new Dictionary<String, Double>();

        /// <summary>Other facts (os, region, version, openApi URL...).</summary>
        public Dictionary<String, String> Attributes { get; set; } = new Dictionary<String, String>();

        /// <summary>Search tags.</summary>
        public List<String> Tags { get; set; } = new List<String>();

        /// <summary>public (anyone may see it) or private (only the owner, admins and grantees).</summary>
        public String Visibility { get; set; } = "public";

        /// <summary>The resource this one is part of (the server a CPU or an API runs on), optional.</summary>
        public String ParentResourceId { get; set; } = String.Empty;

        /// <summary>Initial status (default online).</summary>
        public String Status { get; set; } = "online";
    }
}
