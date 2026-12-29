using CogSdk.Models;

namespace CogChain.Store
{
    /// <summary>Blocks in memory only (tests, and a throw-away node). Copies blocks in and out so callers cannot change them.</summary>
    public sealed class InMemoryCogBlockStore : ICogBlockStore
    {
        private readonly List<String> _blocks = new List<String>();
        private readonly Object _lock = new Object();

        /// <summary>Every block, genesis first.</summary>
        public Task<List<CogBlock>> LoadAsync(CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                return Task.FromResult(_blocks.Select(CogJson.Deserialize<CogBlock>).ToList());
            }
        }

        /// <summary>Adds the next block.</summary>
        public Task AppendAsync(CogBlock block, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(block);
            lock (_lock)
            {
                if (block.Index != _blocks.Count)
                {
                    throw new InvalidOperationException($"Block {block.Index} does not follow block {_blocks.Count - 1}.");
                }
                _blocks.Add(CogJson.Serialize(block));
            }
            return Task.CompletedTask;
        }

        /// <summary>Replaces the blocks from an index on.</summary>
        public Task ReplaceFromAsync(Int64 fromIndex, IReadOnlyList<CogBlock> blocks, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(blocks);
            lock (_lock)
            {
                if (fromIndex < 0 || fromIndex > _blocks.Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(fromIndex));
                }
                _blocks.RemoveRange((Int32)fromIndex, _blocks.Count - (Int32)fromIndex);
                _blocks.AddRange(blocks.Select(block => CogJson.Serialize(block)));
            }
            return Task.CompletedTask;
        }

        /// <summary>"memory".</summary>
        public String Describe()
        {
            return "memory";
        }
    }
}
