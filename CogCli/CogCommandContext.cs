// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Text.Json;
using CogSdk.Client;
using CogSdk.Crypto;
using CogSdk.Models;

namespace CogCli
{
    /// <summary>What a command runs with: its arguments, the output, the key (loaded on first use) and the client.</summary>
    public sealed class CogCommandContext : IDisposable
    {
        private CogKeyPair? _key;
        private Boolean _keyLoaded;
        private CogClient? _client;

        /// <summary>Creates the context.</summary>
        public CogCommandContext(CliArguments args, TextWriter output)
        {
            Args = args ?? throw new ArgumentNullException(nameof(args));
            Output = output ?? throw new ArgumentNullException(nameof(output));
        }

        /// <summary>The arguments.</summary>
        public CliArguments Args { get; }

        /// <summary>Where output goes.</summary>
        public TextWriter Output { get; }

        /// <summary>Whether --json was given.</summary>
        public Boolean Json => Args.Has("json");

        /// <summary>The node URL: --url, COG_URL, or http://localhost:5192/.</summary>
        public String Url => Args.Get("url") ?? Environment.GetEnvironmentVariable("COG_URL") ?? "http://localhost:5192/";

        /// <summary>The key file: --key or COG_KEY_FILE (may be empty).</summary>
        public String KeyFile => Args.Get("key") ?? Environment.GetEnvironmentVariable("COG_KEY_FILE") ?? String.Empty;

        /// <summary>The key, or null when no key file is given.</summary>
        public CogKeyPair? Key
        {
            get
            {
                if (!_keyLoaded)
                {
                    _keyLoaded = true;
                    _key = String.IsNullOrWhiteSpace(KeyFile) ? null : CogKeyPair.Load(KeyFile);
                }
                return _key;
            }
        }

        /// <summary>The key; a usage error when there is none.</summary>
        public CogKeyPair RequireKey()
        {
            return Key ?? throw new CliUsageException("give your key file with --key (or set COG_KEY_FILE); create one with cog keygen.");
        }

        /// <summary>The client for the node (signing with the key when there is one).</summary>
        public CogClient Client
        {
            get
            {
                if (_client == null)
                {
                    if (!Uri.TryCreate(Url, UriKind.Absolute, out Uri? url))
                    {
                        throw new CliUsageException("--url is not a URL: " + Url);
                    }
                    _client = new CogClient(url, Key, TimeSpan.FromSeconds(Args.GetInt("timeout", 30)))
                    {
                        WaitForConfirmation = !Args.Has("no-wait")
                    };
                }
                return _client;
            }
        }

        /// <summary>Writes a line.</summary>
        public void Line(String text)
        {
            Output.WriteLine(text);
        }

        /// <summary>Writes a value as indented JSON.</summary>
        public void PrintJson<T>(T value)
        {
            Output.WriteLine(JsonSerializer.Serialize(value, CogJson.Indented));
        }

        /// <summary>Writes a transaction's result.</summary>
        public void PrintSubmit(CogSubmitResult result)
        {
            if (Json)
            {
                PrintJson(result);
                return;
            }
            Line($"Transaction {result.TransactionId}: {result.Status}{(result.Block != null ? " in block " + result.Block : "")}{(result.Error.Length > 0 ? " (" + result.Error + ")" : "")}");
        }

        /// <summary>Releases the key and client.</summary>
        public void Dispose()
        {
            _client?.Dispose();
            _key?.Dispose();
        }
    }
}
