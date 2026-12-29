// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogSdk.Client;
using CogSdk.Models;
using CogChain;

namespace CogApi.Services
{
    /// <summary>
    /// Keeps the node's chain in step with its peers: every PeerSyncSeconds it asks each peer for its status, and when a
    /// peer on the same chain (same genesis) is ahead, takes the missing blocks; when the chains have forked, it takes the
    /// peer's whole chain if it is longer and valid.
    /// </summary>
    public sealed class CogPeerSync : BackgroundService
    {
        private readonly CogNode _node;
        private readonly CogPeerClient _peers;
        private readonly ILogger<CogPeerSync> _logger;

        /// <summary>Creates the sync.</summary>
        public CogPeerSync(CogNode node, CogPeerClient peers, ILogger<CogPeerSync> logger)
        {
            _node = node;
            _peers = peers;
            _logger = logger;
        }

        /// <summary>Syncs until the host stops.</summary>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                foreach (String peer in _peers.Peers())
                {
                    try
                    {
                        String result = await SyncWithAsync(peer, stoppingToken).ConfigureAwait(false);
                        _node.PeerStatus[peer] = DateTimeOffset.UtcNow.ToString("u") + " " + result;
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (Exception exception)
                    {
                        _node.PeerStatus[peer] = DateTimeOffset.UtcNow.ToString("u") + " unreachable: " + exception.Message;
                        _logger.LogDebug("COG sync with {Peer} failed: {Error}", peer, exception.Message);
                    }
                }
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(Math.Max(1, _node.Options.PeerSyncSeconds)), stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        /// <summary>One sync with one peer; returns what happened.</summary>
        public async Task<String> SyncWithAsync(String peer, CancellationToken cancellationToken)
        {
            using CogClient client = _peers.For(peer);
            CogChainStatus theirs = await client.GetStatusAsync(cancellationToken).ConfigureAwait(false);
            CogChainStatus ours = _node.Ledger.GetStatus();
            if (theirs.GenesisHash != ours.GenesisHash)
            {
                return "different chain (genesis " + theirs.GenesisHash + ")";
            }
            if (theirs.Height <= ours.Height)
            {
                return "in step at " + theirs.Height;
            }

            // Take the blocks we are missing, a page at a time.
            Int64 next = ours.Height + 1;
            while (next <= theirs.Height)
            {
                List<CogBlock> page = await client.GetBlocksAsync(next, 200, cancellationToken).ConfigureAwait(false);
                if (page.Count == 0)
                {
                    break;
                }
                foreach (CogBlock block in page)
                {
                    (CogBlockAcceptance result, String error) = await _node.Ledger.AcceptBlockAsync(block, cancellationToken).ConfigureAwait(false);
                    if (result == CogBlockAcceptance.Fork)
                    {
                        return await ReplaceAsync(client, theirs, cancellationToken).ConfigureAwait(false);
                    }
                    if (result == CogBlockAcceptance.Invalid)
                    {
                        return "rejected block " + block.Index + ": " + error;
                    }
                }
                next = page[^1].Index + 1;
            }
            return "took blocks up to " + _node.Ledger.Height;
        }

        /// <summary>Downloads the peer's whole chain and takes it when it is longer and valid.</summary>
        private async Task<String> ReplaceAsync(CogClient client, CogChainStatus theirs, CancellationToken cancellationToken)
        {
            List<CogBlock> blocks = new List<CogBlock>();
            while (blocks.Count <= theirs.Height)
            {
                List<CogBlock> page = await client.GetBlocksAsync(blocks.Count, 500, cancellationToken).ConfigureAwait(false);
                if (page.Count == 0)
                {
                    break;
                }
                blocks.AddRange(page);
            }
            (Boolean replaced, String error) = await _node.Ledger.ReplaceChainAsync(blocks, cancellationToken).ConfigureAwait(false);
            return replaced ? "fork: took the peer's longer chain to " + _node.Ledger.Height : "fork: kept ours (" + error + ")";
        }
    }
}
