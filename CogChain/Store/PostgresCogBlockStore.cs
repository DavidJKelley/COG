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
using Npgsql;
using NpgsqlTypes;

namespace CogChain.Store
{
    /// <summary>
    /// Blocks in PostgreSQL (schema cog, made by CogApi's Scripts\cog_chain.sql):
    /// cog.block holds each block as JSON with its header columns, cog.chain_transaction one row per transaction (type,
    /// sender, block) so the chain can be searched with SQL. Each append is one database transaction.
    /// </summary>
    public sealed class PostgresCogBlockStore : ICogBlockStore
    {
        private readonly NpgsqlDataSource _dataSource;

        /// <summary>Creates the store on a data source.</summary>
        public PostgresCogBlockStore(NpgsqlDataSource dataSource)
        {
            _dataSource = dataSource ?? throw new ArgumentNullException(nameof(dataSource));
        }

        /// <summary>Every block, genesis first.</summary>
        public async Task<List<CogBlock>> LoadAsync(CancellationToken cancellationToken = default)
        {
            List<CogBlock> blocks = new List<CogBlock>();
            await using NpgsqlCommand command = _dataSource.CreateCommand("SELECT data::text FROM cog.block ORDER BY block_index");
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                blocks.Add(CogJson.Deserialize<CogBlock>(reader.GetString(0)));
            }
            return blocks;
        }

        /// <summary>Adds the next block with its transaction rows.</summary>
        public async Task AppendAsync(CogBlock block, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(block);
            await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await InsertAsync(connection, transaction, block, cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Replaces the blocks from an index on, in one database transaction.</summary>
        public async Task ReplaceFromAsync(Int64 fromIndex, IReadOnlyList<CogBlock> blocks, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(blocks);
            await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (NpgsqlCommand delete = new NpgsqlCommand("DELETE FROM cog.block WHERE block_index >= @from", connection, transaction))
            {
                delete.Parameters.AddWithValue("from", fromIndex);
                await delete.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            foreach (CogBlock block in blocks)
            {
                await InsertAsync(connection, transaction, block, cancellationToken).ConfigureAwait(false);
            }
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>"postgres: database".</summary>
        public String Describe()
        {
            return "postgres: " + new NpgsqlConnectionStringBuilder(_dataSource.ConnectionString).Database;
        }

        /// <summary>Writes one block and its transaction rows.</summary>
        private static async Task InsertAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CogBlock block, CancellationToken cancellationToken)
        {
            await using (NpgsqlCommand insert = new NpgsqlCommand(
                "INSERT INTO cog.block (block_index, hash, previous_hash, sealed_utc, validator, merkle_root, transaction_count, data) " +
                "VALUES (@index, @hash, @previous, @sealed, @validator, @merkle, @count, @data)", connection, transaction))
            {
                insert.Parameters.AddWithValue("index", block.Index);
                insert.Parameters.AddWithValue("hash", block.Hash);
                insert.Parameters.AddWithValue("previous", block.PreviousHash);
                insert.Parameters.AddWithValue("sealed", block.Timestamp.UtcDateTime);
                insert.Parameters.AddWithValue("validator", block.Validator);
                insert.Parameters.AddWithValue("merkle", block.MerkleRoot);
                insert.Parameters.AddWithValue("count", block.Transactions.Count);
                insert.Parameters.Add(new NpgsqlParameter("data", NpgsqlDbType.Jsonb) { Value = CogJson.Serialize(block) });
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            Int32 position = 0;
            foreach (CogTransaction item in block.Transactions)
            {
                await using NpgsqlCommand row = new NpgsqlCommand(
                    "INSERT INTO cog.chain_transaction (transaction_id, block_index, position, type, sender, nonce, signed_utc, payload) " +
                    "VALUES (@id, @block, @position, @type, @sender, @nonce, @signed, @payload)", connection, transaction);
                row.Parameters.AddWithValue("id", item.Id);
                row.Parameters.AddWithValue("block", block.Index);
                row.Parameters.AddWithValue("position", position++);
                row.Parameters.AddWithValue("type", item.Type);
                row.Parameters.AddWithValue("sender", item.Sender);
                row.Parameters.AddWithValue("nonce", item.Nonce);
                row.Parameters.AddWithValue("signed", DateTimeOffset.FromUnixTimeMilliseconds(item.TimestampMs).UtcDateTime);
                row.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = String.IsNullOrWhiteSpace(item.Payload) ? "{}" : item.Payload });
                await row.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
