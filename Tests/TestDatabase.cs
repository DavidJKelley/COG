using Npgsql;

namespace CogTests
{
    /// <summary>
    /// A throwaway PostgreSQL database for the block store's tests.
    /// Set COG_TEST_CONNECTION to a server login that may CREATE DATABASE, e.g.
    /// "Host=localhost;Username=postgres;Password=...;Database=postgres". Each test creates
    /// cog_test_xxxxxxxx, creates COG's tables when asked, and drops it afterwards.
    /// </summary>
    public sealed class TestDatabase : IDisposable
    {
        /// <summary>Environment variable with the PostgreSQL server connection.</summary>
        public const String ConnectionVariable = "COG_TEST_CONNECTION";

        private readonly String _serverConnection;

        /// <summary>Name of the temporary database.</summary>
        public String Name { get; }

        /// <summary>Connection string of the temporary database.</summary>
        public String ConnectionString { get; }

        /// <summary>Data source on the temporary database.</summary>
        public NpgsqlDataSource DataSource { get; }

        /// <summary>Creates a temporary database on the server.</summary>
        private TestDatabase(String serverConnection)
        {
            _serverConnection = serverConnection;
            Name = "cog_test_" + Guid.NewGuid().ToString("N").Substring(0, 8);

            using (NpgsqlConnection connection = new NpgsqlConnection(serverConnection))
            {
                connection.Open();
                using NpgsqlCommand create = new NpgsqlCommand($"CREATE DATABASE {Name}", connection);
                create.ExecuteNonQuery();
            }

            ConnectionString = new NpgsqlConnectionStringBuilder(serverConnection) { Database = Name, Pooling = true }.ConnectionString;
            DataSource = NpgsqlDataSource.Create(ConnectionString);
        }

        /// <summary>Creates the database, or returns null with the reason when COG_TEST_CONNECTION is not usable.</summary>
        public static TestDatabase? TryCreate(out String reason)
        {
            String? server = Environment.GetEnvironmentVariable(ConnectionVariable);
            if (String.IsNullOrWhiteSpace(server))
            {
                reason = $"Set the {ConnectionVariable} environment variable to a PostgreSQL login that may create databases.";
                return null;
            }
            try
            {
                reason = String.Empty;
                return new TestDatabase(server);
            }
            catch (Exception exception) when (exception is NpgsqlException or System.Net.Sockets.SocketException)
            {
                reason = $"Could not create a test database with {ConnectionVariable}: {exception.Message}";
                return null;
            }
        }

        /// <summary>Creates COG's tables, as a node does when it starts.</summary>
        public TestDatabase Migrate()
        {
            CogApi.Services.CogNodeHost.MigrateAsync(DataSource).GetAwaiter().GetResult();
            return this;
        }

        /// <summary>Drops the temporary database.</summary>
        public void Dispose()
        {
            DataSource.Dispose();
            NpgsqlConnection.ClearAllPools();
            try
            {
                using NpgsqlConnection connection = new NpgsqlConnection(_serverConnection);
                connection.Open();
                using NpgsqlCommand drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS {Name} WITH (FORCE)", connection);
                drop.ExecuteNonQuery();
            }
            catch (NpgsqlException exception)
            {
                Console.WriteLine($"  INFO  Could not drop test database {Name}: {exception.Message}");
            }
        }
    }
}
