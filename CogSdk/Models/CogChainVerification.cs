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
    /// <summary>The result of checking a whole chain block by block.</summary>
    public sealed class CogChainVerification
    {
        /// <summary>Whether every block and transaction checked out.</summary>
        public Boolean Valid { get; set; }
        /// <summary>Blocks checked.</summary>
        public Int64 Blocks { get; set; }
        /// <summary>Transactions checked.</summary>
        public Int64 Transactions { get; set; }
        /// <summary>The first block that failed, when one did.</summary>
        public Int64? FailedBlock { get; set; }
        /// <summary>What was wrong.</summary>
        public String Error { get; set; } = String.Empty;
        /// <summary>Hash of the last good block.</summary>
        public String LastHash { get; set; } = String.Empty;
    }
}
