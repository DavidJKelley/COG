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

namespace CogSdk.Client
{
    /// <summary>Filters for listing resources. Empty fields do not filter.</summary>
    public sealed class CogResourceQuery
    {
        /// <summary>Kind (server, api...).</summary>
        public String? Kind { get; set; }
        /// <summary>Owner's address.</summary>
        public String? Owner { get; set; }
        /// <summary>A tag the resource must have.</summary>
        public String? Tag { get; set; }
        /// <summary>Status (online...).</summary>
        public String? Status { get; set; }
        /// <summary>Text to find in the id, name or description.</summary>
        public String? Text { get; set; }
        /// <summary>Include retired resources.</summary>
        public Boolean IncludeRetired { get; set; }
        /// <summary>Most to return (default 200).</summary>
        public Int32 Limit { get; set; } = 200;
    }
}
