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

using CogSdk.Models;

namespace CogExplorerCore
{
    /// <summary>What a wallet key has on the chain.</summary>
    public sealed class WalletSummary
    {
        /// <summary>The key's address.</summary>
        public String Address { get; set; } = String.Empty;
        /// <summary>The key's public key.</summary>
        public String PublicKey { get; set; } = String.Empty;
        /// <summary>Its account, or null when not registered.</summary>
        public CogAccount? Account { get; set; }
        /// <summary>Resources it owns.</summary>
        public List<CogResource> Owned { get; set; } = new List<CogResource>();
        /// <summary>Grants it holds.</summary>
        public List<CogGrant> Grants { get; set; } = new List<CogGrant>();
        /// <summary>Leases it holds.</summary>
        public List<CogLease> Leases { get; set; } = new List<CogLease>();
    }
}
