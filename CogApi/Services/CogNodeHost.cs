using Npgsql;

namespace CogApi.Services
{
    /// <summary>
    /// What a COG node needs from the system it runs in: where its settings come from and who creates its database tables.
    /// Change this file to run COG inside a system with its own central configuration or migrations.
    /// </summary>
    public static class CogNodeHost
    {
        /// <summary>The connection string of the Postgres store (ConnectionStrings:...).</summary>
        public const String ConnectionName = "Cog";

        /// <summary>One number for "somebody is creating the COG tables", so two nodes starting at once do not both do it.</summary>
        private const Int64 MigrationLock = 5192023;

        /// <summary>Adds settings from elsewhere. Nothing here: appsettings.json, user secrets, environment variables and the command line are read already.</summary>
        public static void AddSettings(ConfigurationManager configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);
        }

        /// <summary>Where the settings came from, for the status page. Null: only the usual places.</summary>
        public static Object? DescribeSettings(IConfiguration configuration)
        {
            return null;
        }

        /// <summary>Creates the tables of the Postgres store (Scripts\cog_chain.sql) when they are not there.</summary>
        public static async Task MigrateAsync(NpgsqlDataSource dataSource)
        {
            ArgumentNullException.ThrowIfNull(dataSource);
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync().ConfigureAwait(false);
            await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync().ConfigureAwait(false);
            await using (NpgsqlCommand wait = new NpgsqlCommand("SELECT pg_advisory_xact_lock(" + MigrationLock + ")", connection, transaction))
            {
                await wait.ExecuteNonQueryAsync().ConfigureAwait(false);
            }
            await using (NpgsqlCommand exists = new NpgsqlCommand("SELECT to_regclass('cog.block') IS NOT NULL", connection, transaction))
            {
                if (await exists.ExecuteScalarAsync().ConfigureAwait(false) is true)
                {
                    return;
                }
            }
            await using Stream stream = typeof(CogNodeHost).Assembly.GetManifestResourceStream("cog_chain.sql")
                ?? throw new InvalidOperationException("The script cog_chain.sql is missing from CogApi.");
            using StreamReader reader = new StreamReader(stream);
            await using (NpgsqlCommand create = new NpgsqlCommand(await reader.ReadToEndAsync().ConfigureAwait(false), connection, transaction))
            {
                await create.ExecuteNonQueryAsync().ConfigureAwait(false);
            }
            await transaction.CommitAsync().ConfigureAwait(false);
        }
    }
}
