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
using CogSdk.Client;
using CogSdk.Models;

namespace CogApi.Services
{
    /// <summary>Talks to the node's peers: sends them new blocks and transactions, and reads their chains. Requests are signed with the node's key.</summary>
    public sealed class CogPeerClient
    {
        private readonly IHttpClientFactory _factory;
        private readonly CogNode _node;
        private readonly ILogger<CogPeerClient> _logger;

        /// <summary>Creates the client.</summary>
        public CogPeerClient(IHttpClientFactory factory, CogNode node, ILogger<CogPeerClient> logger)
        {
            _factory = factory;
            _node = node;
            _logger = logger;
        }

        /// <summary>The peers' URLs (configured peers and the validators' URLs, but not this node).</summary>
        public IReadOnlyList<String> Peers()
        {
            return _node.Options.Peers
                .Concat(_node.Ledger.GetValidators().Where(validator => validator.Address != _node.Key.Address).Select(validator => validator.Url))
                .Where(url => Uri.TryCreate(url, UriKind.Absolute, out _))
                .Select(url => url.TrimEnd('/') + "/")
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>Sends a block to every peer (failures are logged, not thrown).</summary>
        public Task BroadcastBlockAsync(CogBlock block, CancellationToken cancellationToken)
        {
            return BroadcastAsync("api/cog/blocks", CogJson.Serialize(block), cancellationToken);
        }

        /// <summary>Passes a transaction on to every peer, so it reaches a validator.</summary>
        public Task ForwardTransactionAsync(CogTransaction transaction, CancellationToken cancellationToken)
        {
            return BroadcastAsync("api/cog/transactions", CogJson.Serialize(transaction), cancellationToken);
        }

        /// <summary>A client for a peer.</summary>
        public CogClient For(String peerUrl)
        {
            HttpClient http = _factory.CreateClient("cog-peers");
            http.BaseAddress = new Uri(peerUrl);
            return new CogClient(http, _node.Key);
        }

        /// <summary>POSTs the JSON to the path on every peer.</summary>
        private async Task BroadcastAsync(String path, String json, CancellationToken cancellationToken)
        {
            foreach (String peer in Peers())
            {
                try
                {
                    HttpClient http = _factory.CreateClient("cog-peers");
                    using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(peer), path))
                    {
                        Content = new StringContent(json, Encoding.UTF8, "application/json")
                    };
                    await CogRequestSigner.SignAsync(request, _node.Key, cancellationToken: cancellationToken).ConfigureAwait(false);
                    using HttpResponseMessage response = await http.SendAsync(request, cancellationToken).ConfigureAwait(false);
                    if (!response.IsSuccessStatusCode && (Int32)response.StatusCode != 409)
                    {
                        _logger.LogDebug("Peer {Peer} answered {Status} to {Path}", peer, (Int32)response.StatusCode, path);
                    }
                }
                catch (Exception exception) when (exception is HttpRequestException || exception is TaskCanceledException)
                {
                    _logger.LogDebug("Peer {Peer} unreachable: {Error}", peer, exception.Message);
                }
            }
        }
    }
}
