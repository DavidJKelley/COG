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

namespace CogChain.Store
{
    /// <summary>
    /// Where a node keeps its blocks. FileCogBlockStore (one JSON line per block) is the default, PostgresCogBlockStore keeps
    /// them in PostgreSQL (cog schema), InMemoryCogBlockStore is for tests. CogLedger serialises calls.
    /// </summary>
    public interface ICogBlockStore
    {
        /// <summary>Every block, genesis first.</summary>
        Task<List<CogBlock>> LoadAsync(CancellationToken cancellationToken = default);

        /// <summary>Adds the next block.</summary>
        Task AppendAsync(CogBlock block, CancellationToken cancellationToken = default);

        /// <summary>Replaces every block from fromIndex on with the given ones (a longer chain from a peer won).</summary>
        Task ReplaceFromAsync(Int64 fromIndex, IReadOnlyList<CogBlock> blocks, CancellationToken cancellationToken = default);

        /// <summary>A description for status pages (kind and location).</summary>
        String Describe();
    }
}
