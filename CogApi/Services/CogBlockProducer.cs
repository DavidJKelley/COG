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

namespace CogApi.Services
{
    /// <summary>
    /// Seals blocks: several times per block interval, when this node is a validator, it is its turn and transactions are
    /// waiting, it seals them into a block and sends the block to its peers.
    /// </summary>
    public sealed class CogBlockProducer : BackgroundService
    {
        private readonly CogNode _node;
        private readonly CogPeerClient _peers;
        private readonly ILogger<CogBlockProducer> _logger;

        /// <summary>Creates the producer.</summary>
        public CogBlockProducer(CogNode node, CogPeerClient peers, ILogger<CogBlockProducer> logger)
        {
            _node = node;
            _peers = peers;
            _logger = logger;
        }

        /// <summary>Seals until the host stops.</summary>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            TimeSpan tick = TimeSpan.FromSeconds(Math.Clamp(_node.Ledger.Options.BlockIntervalSeconds / 4, 0.1, 5));
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(tick, stoppingToken).ConfigureAwait(false);
                    await SealOnceAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Sealing a COG block failed");
                }
            }
        }

        /// <summary>Seals one block when it should; returns it (or null).</summary>
        public async Task<CogBlock?> SealOnceAsync(CancellationToken cancellationToken)
        {
            if (!_node.IsSealing || !_node.Ledger.IsTurnOf(_node.Key.Address))
            {
                return null;
            }
            CogBlock? block = await _node.Ledger.SealAsync(_node.Key, cancellationToken).ConfigureAwait(false);
            if (block != null)
            {
                _node.BlocksSealed++;
                _logger.LogInformation("Sealed COG block {Index} with {Count} transaction(s)", block.Index, block.Transactions.Count);
                await _peers.BroadcastBlockAsync(block, cancellationToken).ConfigureAwait(false);
            }
            return block;
        }
    }
}
