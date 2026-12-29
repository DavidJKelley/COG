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
using CogSdk.Crypto;
using CogSdk.Models;
using CogSdk.Payloads;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace CogSdk.Hosting
{
    /// <summary>
    /// Keeps a server (and the APIs and services on it) recorded on COG: on start it registers its account and resources when
    /// they are not on the chain yet, then every HeartbeatSeconds it measures the machine and sends a heartbeat with its status
    /// and usage, updating the recorded capacity when it changed. Run it in any .NET host with services.AddCogResourceAgent(),
    /// or use the CogAgent service.
    /// </summary>
    public sealed class CogResourceAgent : BackgroundService
    {
        #region Fields and construction

        private readonly CogAgentOptions _options;
        private readonly CogClient _cog;
        private readonly ServerResourceProbe _probe;
        private readonly HttpClient _health;
        private readonly ILogger _logger;
        private Boolean _accountReady;
        private readonly HashSet<String> _resourcesReady = new HashSet<String>(StringComparer.Ordinal);

        /// <summary>Creates the agent on a client whose key is the agent's account.</summary>
        public CogResourceAgent(CogAgentOptions options, CogClient cog, ServerResourceProbe? probe = null, HttpClient? health = null, ILogger<CogResourceAgent>? logger = null)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _cog = cog ?? throw new ArgumentNullException(nameof(cog));
            _probe = probe ?? new ServerResourceProbe();
            _health = health ?? new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            _logger = (ILogger?)logger ?? NullLogger.Instance;
        }

        /// <summary>The machine's resource id.</summary>
        public String ServerResourceId => String.IsNullOrWhiteSpace(_options.ServerResourceId)
            ? "server:" + new String(Environment.MachineName.ToLowerInvariant().Select(character => Char.IsLetterOrDigit(character) || character == '-' || character == '.' ? character : '-').ToArray())
            : _options.ServerResourceId.Trim();

        /// <summary>The last pass.</summary>
        public CogAgentCycle? LastCycle { get; private set; }

        #endregion

        #region Running

        /// <summary>Runs passes until the host stops.</summary>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("COG agent for {Address} reporting to {Url}", _cog.Address, _cog.BaseUrl);
            while (!stoppingToken.IsCancellationRequested)
            {
                CogAgentCycle cycle = await RunOnceAsync(stoppingToken).ConfigureAwait(false);
                Int32 wait = cycle.Error.Length > 0 ? Math.Max(5, _options.RetrySeconds) : Math.Max(5, _options.HeartbeatSeconds);
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(wait), stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        /// <summary>One pass: register what is missing, then send the heartbeats. Never throws (but for cancellation).</summary>
        public async Task<CogAgentCycle> RunOnceAsync(CancellationToken cancellationToken = default)
        {
            CogAgentCycle cycle = new CogAgentCycle();
            try
            {
                ServerSnapshot snapshot = _probe.Measure();
                await EnsureAccountAsync(cycle, cancellationToken).ConfigureAwait(false);
                if (_options.RecordServer)
                {
                    await EnsureServerAsync(snapshot, cycle, cancellationToken).ConfigureAwait(false);
                    await _cog.HeartbeatAsync(ServerResourceId, CogResourceStatuses.Online, snapshot.Usage(), cancellationToken).ConfigureAwait(false);
                    cycle.Heartbeats.Add((ServerResourceId, CogResourceStatuses.Online));
                }
                foreach (CogAgentResource resource in _options.Resources.Where(resource => !String.IsNullOrWhiteSpace(resource.ResourceId)))
                {
                    await EnsureResourceAsync(resource, cycle, cancellationToken).ConfigureAwait(false);
                    String status = await HealthAsync(resource, cancellationToken).ConfigureAwait(false);
                    await _cog.HeartbeatAsync(resource.ResourceId, status, null, cancellationToken).ConfigureAwait(false);
                    cycle.Heartbeats.Add((resource.ResourceId, status));
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                cycle.Error = exception.Message;
                _logger.LogWarning("COG agent pass failed: {Error}", exception.Message);
            }
            LastCycle = cycle;
            return cycle;
        }

        #endregion

        #region Registration

        /// <summary>Registers the agent's account when it is not on the chain.</summary>
        private async Task EnsureAccountAsync(CogAgentCycle cycle, CancellationToken cancellationToken)
        {
            if (_accountReady)
            {
                return;
            }
            String name = String.IsNullOrWhiteSpace(_options.AccountName) ? Environment.MachineName : _options.AccountName;
            CogSubmitResult? result = await _cog.RegisterSelfAsync(name, _options.AccountKind, "COG agent on " + Environment.MachineName, null, cancellationToken).ConfigureAwait(false);
            cycle.RegisteredAccount = result != null;
            _accountReady = true;
        }

        /// <summary>Registers the machine, or updates its capacity and attributes when they changed.</summary>
        private async Task EnsureServerAsync(ServerSnapshot snapshot, CogAgentCycle cycle, CancellationToken cancellationToken)
        {
            String id = ServerResourceId;
            CogResource? existing = await _cog.GetResourceAsync(id, cancellationToken).ConfigureAwait(false);
            Dictionary<String, Double> capacity = snapshot.Capacity();
            String endpoint = String.IsNullOrWhiteSpace(_options.ServerEndpoint) ? snapshot.HostName : _options.ServerEndpoint;
            if (existing == null)
            {
                await _cog.RegisterResourceAsync(new ResourceRegistration
                {
                    ResourceId = id,
                    Name = snapshot.HostName,
                    Kind = CogResourceKinds.Server,
                    Description = snapshot.OperatingSystem,
                    Endpoint = endpoint,
                    Capacity = capacity,
                    Attributes = snapshot.Attributes(),
                    Tags = _options.Tags.ToList(),
                    Visibility = _options.Visibility
                }, cancellationToken).ConfigureAwait(false);
                cycle.RegisteredResources.Add(id);
            }
            else if (CapacityChanged(existing.Capacity, capacity) || !String.Equals(existing.Endpoint, endpoint, StringComparison.Ordinal))
            {
                await _cog.UpdateResourceAsync(new ResourceUpdate { ResourceId = id, Capacity = capacity, Endpoint = endpoint, Attributes = snapshot.Attributes() }, cancellationToken).ConfigureAwait(false);
                cycle.UpdatedResources.Add(id);
            }
        }

        /// <summary>Registers a configured resource the first time it is seen missing.</summary>
        private async Task EnsureResourceAsync(CogAgentResource resource, CogAgentCycle cycle, CancellationToken cancellationToken)
        {
            if (_resourcesReady.Contains(resource.ResourceId))
            {
                return;
            }
            CogResource? existing = await _cog.GetResourceAsync(resource.ResourceId, cancellationToken).ConfigureAwait(false);
            if (existing == null)
            {
                await _cog.RegisterResourceAsync(new ResourceRegistration
                {
                    ResourceId = resource.ResourceId,
                    Name = String.IsNullOrWhiteSpace(resource.Name) ? resource.ResourceId : resource.Name,
                    Kind = resource.Kind,
                    Description = resource.Description,
                    Endpoint = resource.Endpoint,
                    Capacity = resource.Capacity,
                    Attributes = resource.Attributes,
                    Tags = resource.Tags,
                    Visibility = resource.Visibility,
                    ParentResourceId = _options.RecordServer ? ServerResourceId : String.Empty
                }, cancellationToken).ConfigureAwait(false);
                cycle.RegisteredResources.Add(resource.ResourceId);
            }
            else if (!String.Equals(existing.Endpoint, resource.Endpoint, StringComparison.Ordinal) || CapacityChanged(existing.Capacity, resource.Capacity))
            {
                await _cog.UpdateResourceAsync(new ResourceUpdate { ResourceId = resource.ResourceId, Endpoint = resource.Endpoint, Capacity = resource.Capacity }, cancellationToken).ConfigureAwait(false);
                cycle.UpdatedResources.Add(resource.ResourceId);
            }
            _resourcesReady.Add(resource.ResourceId);
        }

        /// <summary>True when a unit appeared, disappeared or changed by more than the threshold.</summary>
        private Boolean CapacityChanged(Dictionary<String, Double> recorded, Dictionary<String, Double> measured)
        {
            if (recorded.Count != measured.Count)
            {
                return true;
            }
            foreach (KeyValuePair<String, Double> entry in measured)
            {
                if (!recorded.TryGetValue(entry.Key, out Double old))
                {
                    return true;
                }
                Double baseline = Math.Max(Math.Abs(old), 1e-9);
                if (Math.Abs(entry.Value - old) / baseline > _options.CapacityChangeThreshold)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A configured resource's status from its health URL.</summary>
        private async Task<String> HealthAsync(CogAgentResource resource, CancellationToken cancellationToken)
        {
            if (String.IsNullOrWhiteSpace(resource.HealthUrl))
            {
                return CogResourceStatuses.Online;
            }
            try
            {
                using HttpResponseMessage response = await _health.GetAsync(resource.HealthUrl, cancellationToken).ConfigureAwait(false);
                return response.IsSuccessStatusCode ? CogResourceStatuses.Online : CogResourceStatuses.Degraded;
            }
            catch (Exception exception) when (exception is HttpRequestException || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                return CogResourceStatuses.Offline;
            }
        }

        #endregion
    }
}
