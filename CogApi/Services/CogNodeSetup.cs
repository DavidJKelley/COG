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
using CogSdk.Crypto;
using Npgsql;

namespace CogApi.Services
{
    /// <summary>
    /// Registers and starts a COG node. Program.cs calls AddCogNode, StartCogNodeAsync and MapCogApi; the tests do the same
    /// on an in-process host.
    /// <code>
    /// Configuration (appsettings.json, user secrets, environment variables, command line):
    ///   Cog:ChainId, Validators, OpenRegistration, BlockIntervalSeconds, MaxTransactionsPerBlock, MaxPendingTransactions,
    ///       MaxClockSkewSeconds, TransactionMaxAgeHours, MaxPayloadLength        the chain (CogChain.CogChainOptions)
    ///   Cog:Store, DataFolder, ValidatorKeyFile, ValidatorPrivateKey, CreateKey, Seal, Peers, PeerSyncSeconds,
    ///       RequireSignedReads, MaxRequestSkewSeconds                             the node (CogNodeOptions)
    ///   ConnectionStrings:Cog   PostgreSQL, for Cog:Store = Postgres (schema cog, Scripts\cog_chain.sql)
    ///   Database:MigrateOnStartup     create the tables on start-up with the Postgres store (default true)
    /// </code>
    /// </summary>
    public static class CogNodeSetup
    {
        /// <summary>Registers the node's services (and any settings CogNodeHost adds).</summary>
        public static WebApplicationBuilder AddCogNode(this WebApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            CogNodeHost.AddSettings(builder.Configuration);

            CogChainOptions chain = new CogChainOptions();
            builder.Configuration.GetSection("Cog").Bind(chain);
            CogNodeOptions node = new CogNodeOptions();
            builder.Configuration.GetSection("Cog").Bind(node);
            builder.Services.AddSingleton(chain);
            builder.Services.AddSingleton(node);

            String store = (node.Store ?? "File").Trim();
            if (store.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
            {
                String connection = builder.Configuration.GetConnectionString(CogNodeHost.ConnectionName)
                    ?? throw new InvalidOperationException("Cog:Store is Postgres but ConnectionStrings:" + CogNodeHost.ConnectionName + " is not set.");
                builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connection));
                builder.Services.AddSingleton<ICogBlockStore>(services => new PostgresCogBlockStore(services.GetRequiredService<NpgsqlDataSource>()));
            }
            else if (store.Equals("Memory", StringComparison.OrdinalIgnoreCase))
            {
                builder.Services.AddSingleton<ICogBlockStore, InMemoryCogBlockStore>();
            }
            else
            {
                builder.Services.AddSingleton<ICogBlockStore>(_ => new FileCogBlockStore(Path.Combine(DataFolder(builder, node), "chain.jsonl")));
            }

            builder.Services.AddSingleton(services => new CogLedger(services.GetRequiredService<ICogBlockStore>(), chain, services.GetRequiredService<ILogger<CogLedger>>()));
            builder.Services.AddSingleton(services => new CogNode(services.GetRequiredService<CogLedger>(), node, LoadKey(builder, node)));
            builder.Services.AddHttpClient("cog-peers", client => client.Timeout = TimeSpan.FromSeconds(15));
            builder.Services.AddSingleton<CogPeerClient>();
            builder.Services.AddSingleton<CogBlockProducer>();
            builder.Services.AddHostedService(services => services.GetRequiredService<CogBlockProducer>());
            builder.Services.AddSingleton<CogPeerSync>();
            builder.Services.AddHostedService(services => services.GetRequiredService<CogPeerSync>());
            builder.Services.AddHealthChecks();
            builder.Services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
            });
            return builder;
        }

        /// <summary>Migrates the database (Postgres store) and loads the chain, creating genesis on a new node.</summary>
        public static async Task StartCogNodeAsync(this WebApplication app)
        {
            ArgumentNullException.ThrowIfNull(app);
            CogNodeOptions node = app.Services.GetRequiredService<CogNodeOptions>();
            if (node.Store.Equals("Postgres", StringComparison.OrdinalIgnoreCase) && app.Configuration.GetValue("Database:MigrateOnStartup", true))
            {
                await CogNodeHost.MigrateAsync(app.Services.GetRequiredService<NpgsqlDataSource>()).ConfigureAwait(false);
            }
            CogNode cog = app.Services.GetRequiredService<CogNode>();
            Int64 height = await cog.Ledger.InitializeAsync(cog.Key).ConfigureAwait(false);
            app.Logger.LogInformation("COG node {Address} on chain {ChainId} at block {Height} ({Store}); sealing: {Sealing}",
                cog.Key.Address, cog.Ledger.ChainId, height, cog.Ledger.StoreDescription, cog.IsSealing);
        }

        /// <summary>The data folder (relative paths are under the content root).</summary>
        private static String DataFolder(WebApplicationBuilder builder, CogNodeOptions node)
        {
            String folder = String.IsNullOrWhiteSpace(node.DataFolder) ? "cog-data" : node.DataFolder;
            return Path.IsPathRooted(folder) ? folder : Path.Combine(builder.Environment.ContentRootPath, folder);
        }

        /// <summary>The node's key: from ValidatorPrivateKey, else the key file (created when missing and allowed).</summary>
        private static CogKeyPair LoadKey(WebApplicationBuilder builder, CogNodeOptions node)
        {
            if (!String.IsNullOrWhiteSpace(node.ValidatorPrivateKey))
            {
                return CogKeyPair.FromPrivateKey(node.ValidatorPrivateKey, Environment.MachineName);
            }
            String file = String.IsNullOrWhiteSpace(node.ValidatorKeyFile) ? Path.Combine(DataFolder(builder, node), "validator.cogkey")
                : (Path.IsPathRooted(node.ValidatorKeyFile) ? node.ValidatorKeyFile : Path.Combine(builder.Environment.ContentRootPath, node.ValidatorKeyFile));
            return node.CreateKey ? CogKeyPair.LoadOrCreate(file, Environment.MachineName) : CogKeyPair.Load(file);
        }
    }
}
