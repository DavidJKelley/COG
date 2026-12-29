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
using CogSdk.Payloads;
using Npgsql;

namespace CogTests
{
    /// <summary>
    /// The PostgreSQL block store (schema cog, CogApi's Scripts\cog_chain.sql) on a throwaway database: blocks
    /// and their transaction rows are written together, a new ledger replays them, the resource_event view lists resource
    /// transactions, and replacing blocks removes their transaction rows. Needs COG_TEST_CONNECTION.
    /// </summary>
    public sealed class PostgresCogBlockStoreTests : TestBase
    {
        /// <summary>Runs the PostgreSQL store checks.</summary>
        protected override void Execute()
        {
            using TestDatabase? database = TestDatabase.TryCreate(out String reason);
            if (database == null)
            {
                Skip(reason);
                return;
            }
            database.Migrate();
            PostgresCogBlockStore store = new PostgresCogBlockStore(database.DataSource);
            Check(store.LoadAsync().GetAwaiter().GetResult().Count == 0, "An empty schema is an empty chain");

            using CogTestChain chain = new CogTestChain(store);
            CogSdk.Crypto.CogKeyPair owner = chain.Account("owner");
            chain.Send(owner, (b, n) => b.RegisterResource(n, new ResourceRegistration { ResourceId = "server:pg", Capacity = new() { ["cores"] = 2 } }));
            chain.Send(owner, (b, n) => b.Heartbeat(n, "server:pg"));

            CheckEqual(4L, Scalar(database, "SELECT count(*) FROM cog.block"), "Four blocks stored");
            CheckEqual(3L, Scalar(database, "SELECT count(*) FROM cog.chain_transaction"), "Three transaction rows");
            CheckEqual(2L, Scalar(database, "SELECT count(*) FROM cog.resource_event WHERE resource_id = 'server:pg'"), "resource_event lists the resource's two transactions");

            CogLedger reopened = new CogLedger(new PostgresCogBlockStore(database.DataSource), chain.Options, clock: () => chain.Now);
            CheckEqual(3L, reopened.InitializeAsync().GetAwaiter().GetResult(), "A new ledger replays to block 3");
            CheckEqual(owner.Address, reopened.GetResource("server:pg")?.Owner, "...with the resource");

            store.ReplaceFromAsync(2, new List<CogSdk.Models.CogBlock>()).GetAwaiter().GetResult();
            CheckEqual(2L, Scalar(database, "SELECT count(*) FROM cog.block"), "ReplaceFrom(2) keeps two blocks");
            CheckEqual(1L, Scalar(database, "SELECT count(*) FROM cog.chain_transaction"), "...and their transaction rows only");
        }

        /// <summary>A count from the test database.</summary>
        private static Int64 Scalar(TestDatabase database, String sql)
        {
            using NpgsqlCommand command = database.DataSource.CreateCommand(sql);
            return Convert.ToInt64(command.ExecuteScalar());
        }
    }
}
