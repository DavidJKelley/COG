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
    /// <summary>Payload of resource.update. Null fields are left as they are; a capacity or attribute map replaces the whole map.</summary>
    public sealed class ResourceUpdate
    {
        /// <summary>The resource to change.</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>New display name.</summary>
        public String? Name { get; set; }

        /// <summary>New description.</summary>
        public String? Description { get; set; }

        /// <summary>New endpoint.</summary>
        public String? Endpoint { get; set; }

        /// <summary>New capacity (replaces the old one).</summary>
        public Dictionary<String, Double>? Capacity { get; set; }

        /// <summary>New attributes (replace the old ones).</summary>
        public Dictionary<String, String>? Attributes { get; set; }

        /// <summary>New tags (replace the old ones).</summary>
        public List<String>? Tags { get; set; }

        /// <summary>New visibility (public or private).</summary>
        public String? Visibility { get; set; }

        /// <summary>New status (online, offline, degraded, maintenance).</summary>
        public String? Status { get; set; }

        /// <summary>New owner address: hands the resource to another account. Owner or admin only.</summary>
        public String? Owner { get; set; }
    }
}
