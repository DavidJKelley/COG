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
    /// <summary>What the node said to a submitted transaction.</summary>
    public sealed class CogSubmitResult
    {
        /// <summary>Whether it was accepted into the pending pool.</summary>
        public Boolean Accepted { get; set; }
        /// <summary>The transaction id.</summary>
        public String TransactionId { get; set; } = String.Empty;
        /// <summary>pending (waiting for the next block), confirmed, or rejected.</summary>
        public String Status { get; set; } = String.Empty;
        /// <summary>Why it was rejected.</summary>
        public String Error { get; set; } = String.Empty;
        /// <summary>The block it is in, once confirmed.</summary>
        public Int64? Block { get; set; }
    }
}
