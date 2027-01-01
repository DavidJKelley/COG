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
    /// <summary>
    /// Payload of lease.open: reserve amounts of a resource's capacity for a time. Needs the lease permission (or ownership),
    /// enough free capacity, and stays within the grant's quota.
    /// </summary>
    public sealed class LeaseRequest
    {
        /// <summary>The lease's id (unique; CogTransactionBuilder makes one when empty).</summary>
        public String LeaseId { get; set; } = String.Empty;

        /// <summary>The resource.</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>How much, by capacity unit ("cores": 2, "memoryGb": 8). Empty: the whole resource, exclusively.</summary>
        public Dictionary<String, Double> Amounts { get; set; } = new Dictionary<String, Double>();

        /// <summary>For how long, in seconds (1 to 31 days).</summary>
        public Int64 DurationSeconds { get; set; } = 3600;

        /// <summary>What it is for.</summary>
        public String Purpose { get; set; } = String.Empty;
    }
}
