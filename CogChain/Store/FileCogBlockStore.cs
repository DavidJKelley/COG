// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Text;
using CogSdk.Models;

namespace CogChain.Store
{
    /// <summary>
    /// Blocks in a file, one JSON block per line (chain.jsonl in the node's data folder). Appends are flushed to disk; a
    /// replacement writes a new file and swaps it in, so the file is never left half written. A torn last line (power cut
    /// while appending) is dropped on load.
    /// </summary>
    public sealed class FileCogBlockStore : ICogBlockStore
    {
        private readonly String _path;
        private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);

        /// <summary>Creates the store on a file (its folder is created).</summary>
        public FileCogBlockStore(String path)
        {
            if (String.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A file path is required.", nameof(path));
            }
            _path = Path.GetFullPath(path);
            String? folder = Path.GetDirectoryName(_path);
            if (!String.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }
        }

        /// <summary>The file.</summary>
        public String FilePath => _path;

        /// <summary>Every block, genesis first.</summary>
        public async Task<List<CogBlock>> LoadAsync(CancellationToken cancellationToken = default)
        {
            await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                List<CogBlock> blocks = new List<CogBlock>();
                if (!File.Exists(_path))
                {
                    return blocks;
                }
                String[] lines = await File.ReadAllLinesAsync(_path, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                for (Int32 index = 0; index < lines.Length; index++)
                {
                    if (String.IsNullOrWhiteSpace(lines[index]))
                    {
                        continue;
                    }
                    try
                    {
                        blocks.Add(CogJson.Deserialize<CogBlock>(lines[index]));
                    }
                    catch (InvalidDataException) when (index == lines.Length - 1)
                    {
                        // A torn last line: the block was never complete, so it never counted.
                        break;
                    }
                }
                return blocks;
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>Adds the next block and flushes it to disk.</summary>
        public async Task AppendAsync(CogBlock block, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(block);
            await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await using FileStream stream = new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.Read, 4096, FileOptions.WriteThrough);
                Byte[] line = Encoding.UTF8.GetBytes(CogJson.Serialize(block) + "\n");
                await stream.WriteAsync(line, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>Replaces the blocks from an index on (rewrites the file through a temporary file).</summary>
        public async Task ReplaceFromAsync(Int64 fromIndex, IReadOnlyList<CogBlock> blocks, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(blocks);
            List<CogBlock> kept = (await LoadAsync(cancellationToken).ConfigureAwait(false)).Where(block => block.Index < fromIndex).ToList();
            await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                String temporary = _path + ".tmp";
                StringBuilder text = new StringBuilder();
                foreach (CogBlock block in kept.Concat(blocks))
                {
                    text.Append(CogJson.Serialize(block)).Append('\n');
                }
                await File.WriteAllTextAsync(temporary, text.ToString(), new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
                File.Move(temporary, _path, overwrite: true);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>"file: path".</summary>
        public String Describe()
        {
            return "file: " + _path;
        }
    }
}
