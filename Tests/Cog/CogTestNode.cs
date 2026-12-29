// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Net;
using System.Net.Sockets;
using CogApi.Services;
using CogSdk.Client;
using CogSdk.Crypto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CogTests
{
    /// <summary>
    /// A COG node (CogApi's services and routes) hosted in-process on a free localhost port, with an in-memory chain that
    /// seals a block every 0.2 seconds. The node's key is the only validator, so Validator can do anything. For the COG tests.
    /// </summary>
    public sealed class CogTestNode : IDisposable
    {
        private readonly WebApplication _app;

        /// <summary>Starts the node; extra settings (Cog:...) override the defaults.</summary>
        public static CogTestNode Start(IDictionary<String, String?>? extra = null)
        {
            return new CogTestNode(extra);
        }

        /// <summary>Builds and starts the node.</summary>
        private CogTestNode(IDictionary<String, String?>? extra)
        {
            Validator = CogKeyPair.Create("test-validator");
            Url = $"http://127.0.0.1:{FreePort()}/";
            Dictionary<String, String?> settings = new Dictionary<String, String?>
            {
                ["Cog:Store"] = "Memory",
                ["Cog:ChainId"] = "cog-test",
                ["Cog:BlockIntervalSeconds"] = "0.2",
                ["Cog:ValidatorPrivateKey"] = Validator.ExportPrivateKey(),
                ["Cog:PeerSyncSeconds"] = "3600"
            };
            foreach (KeyValuePair<String, String?> setting in extra ?? new Dictionary<String, String?>())
            {
                settings[setting.Key] = setting.Value;
            }
            WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = Path.GetTempPath() });
            builder.Configuration.AddInMemoryCollection(settings);
            builder.WebHost.UseUrls(Url);
            builder.Logging.ClearProviders();
            builder.AddCogNode();
            _app = builder.Build();
            _app.StartCogNodeAsync().GetAwaiter().GetResult();
            _app.MapCogApi();
            _app.StartAsync().GetAwaiter().GetResult();
        }

        /// <summary>The node's base URL (ends with /).</summary>
        public String Url { get; }

        /// <summary>The node's key: the chain's only validator.</summary>
        public CogKeyPair Validator { get; }

        /// <summary>A client signing with the key (or unsigned), waiting at most 15 seconds for confirmations.</summary>
        public CogClient Client(CogKeyPair? key = null)
        {
            return new CogClient(new Uri(Url), key) { ConfirmationTimeout = TimeSpan.FromSeconds(15) };
        }

        /// <summary>A new key registered on the chain by itself (registration is open by default).</summary>
        public CogKeyPair NewAccount(String name, String kind = "software")
        {
            CogKeyPair key = CogKeyPair.Create(name);
            using CogClient client = Client(key);
            client.RegisterSelfAsync(name, kind).GetAwaiter().GetResult();
            return key;
        }

        /// <summary>A free localhost TCP port.</summary>
        public static Int32 FreePort()
        {
            TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            Int32 port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        /// <summary>Stops the node.</summary>
        public void Dispose()
        {
            _app.StopAsync().GetAwaiter().GetResult();
            ((IDisposable)_app).Dispose();
            Validator.Dispose();
        }
    }
}
