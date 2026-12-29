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
