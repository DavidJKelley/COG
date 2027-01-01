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
    /// <summary>What the genesis block says: the chain's id and its first validators.</summary>
    public sealed class CogGenesisData
    {
        /// <summary>The chain's name; nodes only sync with nodes of the same chain id.</summary>
        public String ChainId { get; set; } = String.Empty;

        /// <summary>The first validators (address, public key, name).</summary>
        public List<CogValidatorInfo> Validators { get; set; } = new List<CogValidatorInfo>();

        /// <summary>Whether anyone may register an account by signing its own registration (else a validator or admin must).</summary>
        public Boolean OpenRegistration { get; set; } = true;

        /// <summary>A free text note.</summary>
        public String Note { get; set; } = String.Empty;
    }
}
