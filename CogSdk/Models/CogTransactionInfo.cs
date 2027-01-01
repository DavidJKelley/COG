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
    /// <summary>A transaction with where it is: pending, or confirmed in a block.</summary>
    public sealed class CogTransactionInfo
    {
        /// <summary>pending or confirmed.</summary>
        public String Status { get; set; } = String.Empty;
        /// <summary>The block, when confirmed.</summary>
        public Int64? Block { get; set; }
        /// <summary>The block's hash, when confirmed.</summary>
        public String BlockHash { get; set; } = String.Empty;
        /// <summary>When the block was sealed.</summary>
        public DateTimeOffset? ConfirmedUtc { get; set; }
        /// <summary>The transaction.</summary>
        public CogTransaction Transaction { get; set; } = new CogTransaction();
    }
}
