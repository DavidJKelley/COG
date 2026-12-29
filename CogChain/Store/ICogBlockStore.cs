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
