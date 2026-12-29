// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogChain;
using CogChain.Store;
using CogSdk.Models;
using CogSdk.Payloads;

namespace CogTests
{
    /// <summary>
    /// The file block store (one JSON block per line in chain.jsonl): a chain written to it is read back and replayed by
    /// a new ledger; a torn last line (a block never fully written) is ignored; and replacing blocks from an index keeps
    /// the ones before it.
    /// </summary>
    public sealed class FileCogBlockStoreTests : TestBase
    {
        /// <summary>Runs the file store checks.</summary>
        protected override void Execute()
        {
            String folder = Path.Combine(Path.GetTempPath(), "cog-store-tests-" + Guid.NewGuid().ToString("N"));
            String path = Path.Combine(folder, "chain.jsonl");
            try
            {
                FileCogBlockStore store = new FileCogBlockStore(path);
                Check(store.LoadAsync().GetAwaiter().GetResult().Count == 0, "A missing file is an empty chain");
                CheckEqual("file: " + path, store.Describe(), "Describe names the file");

                using CogTestChain chain = new CogTestChain(store);
                CogSdk.Crypto.CogKeyPair owner = chain.Account("owner");
                chain.Send(owner, (b, n) => b.RegisterResource(n, new ResourceRegistration { ResourceId = "server:file", Capacity = new() { ["cores"] = 2 } }));
                CheckEqual(3, File.ReadAllLines(path).Length, "Genesis and two blocks: three lines");

                CogLedger reopened = new CogLedger(new FileCogBlockStore(path), chain.Options, clock: () => chain.Now);
                CheckEqual(2L, reopened.InitializeAsync().GetAwaiter().GetResult(), "A new ledger on the file is at block 2");
                CheckEqual(owner.Address, reopened.GetResource("server:file")?.Owner, "...with the resource");

                File.AppendAllText(path, "{\"index\":3,\"previousHash\":\"ab");
                List<CogBlock> loaded = new FileCogBlockStore(path).LoadAsync().GetAwaiter().GetResult();
                CheckEqual(3, loaded.Count, "A torn last line is ignored");
                CogLedger afterCrash = new CogLedger(new FileCogBlockStore(path), chain.Options, clock: () => chain.Now);
                CheckEqual(2L, afterCrash.InitializeAsync().GetAwaiter().GetResult(), "...and the chain still loads");

                FileCogBlockStore rewrite = new FileCogBlockStore(path);
                rewrite.ReplaceFromAsync(2, new List<CogBlock>()).GetAwaiter().GetResult();
                List<CogBlock> cut = rewrite.LoadAsync().GetAwaiter().GetResult();
                Check(cut.Count == 2 && cut[1].Index == 1, "ReplaceFrom(2) keeps blocks 0 and 1 (and drops the torn line)");
                rewrite.ReplaceFromAsync(2, new List<CogBlock> { loaded[2] }).GetAwaiter().GetResult();
                CheckEqual(loaded[2].Hash, rewrite.LoadAsync().GetAwaiter().GetResult()[2].Hash, "...and appends the replacement blocks");
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }
            }
        }
    }
}
