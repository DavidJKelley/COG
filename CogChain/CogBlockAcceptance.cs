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

namespace CogChain
{
    /// <summary>What happened to a block a peer sent.</summary>
    public enum CogBlockAcceptance
    {
        /// <summary>It was the next block and is now on the chain.</summary>
        Accepted,
        /// <summary>The chain already has it.</summary>
        Known,
        /// <summary>It is ahead of this chain: fetch the missing blocks (sync).</summary>
        Ahead,
        /// <summary>It conflicts with a block this chain already has (a fork); the longer chain wins on sync.</summary>
        Fork,
        /// <summary>It breaks a rule.</summary>
        Invalid
    }
}
