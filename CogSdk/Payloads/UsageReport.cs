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
    /// <summary>Payload of usage.report: what was used of a resource over a period (by its holder, owner or a manager).</summary>
    public sealed class UsageReport
    {
        /// <summary>The resource.</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>The lease the usage belongs to, if any.</summary>
        public String LeaseId { get; set; } = String.Empty;

        /// <summary>The account that used it (default: the sender).</summary>
        public String Consumer { get; set; } = String.Empty;

        /// <summary>What was used, by unit ("coreHours": 3.2, "requests": 1200, "gbTransferred": 4).</summary>
        public Dictionary<String, Double> Usage { get; set; } = new Dictionary<String, Double>();

        /// <summary>Start of the period.</summary>
        public DateTimeOffset PeriodStartUtc { get; set; }

        /// <summary>End of the period.</summary>
        public DateTimeOffset PeriodEndUtc { get; set; }
    }
}
