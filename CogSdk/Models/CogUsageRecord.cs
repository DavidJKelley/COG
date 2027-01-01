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

namespace CogSdk.Models
{
    /// <summary>A usage report as recorded on the chain.</summary>
    public sealed class CogUsageRecord
    {
        /// <summary>The transaction that recorded it.</summary>
        public String TransactionId { get; set; } = String.Empty;
        /// <summary>The resource.</summary>
        public String ResourceId { get; set; } = String.Empty;
        /// <summary>The lease, if any.</summary>
        public String LeaseId { get; set; } = String.Empty;
        /// <summary>Who used it.</summary>
        public String Consumer { get; set; } = String.Empty;
        /// <summary>Who reported it.</summary>
        public String ReportedBy { get; set; } = String.Empty;
        /// <summary>What was used, by unit.</summary>
        public Dictionary<String, Double> Usage { get; set; } = new Dictionary<String, Double>();
        /// <summary>Start of the period.</summary>
        public DateTimeOffset PeriodStartUtc { get; set; }
        /// <summary>End of the period.</summary>
        public DateTimeOffset PeriodEndUtc { get; set; }
        /// <summary>Block it is in.</summary>
        public Int64 Block { get; set; }
    }
}
