using CogSdk.Client;

namespace CogSdk.Hosting
{
    /// <summary>The CogClient the access middleware asks COG with (kept apart from any CogClient the application registers).</summary>
    public sealed class CogAccessClient : IDisposable
    {
        /// <summary>Wraps the client.</summary>
        public CogAccessClient(CogClient client)
        {
            Client = client ?? throw new ArgumentNullException(nameof(client));
        }

        /// <summary>The client.</summary>
        public CogClient Client { get; }

        /// <summary>Disposes the client.</summary>
        public void Dispose()
        {
            Client.Dispose();
        }
    }
}
