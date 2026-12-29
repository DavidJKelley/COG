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
using CogSdk.Hosting;
using CogSdk.Models;

namespace CogTests
{
    /// <summary>
    /// The COG resource agent (CogAgent service, or AddCogResourceAgent in any host) against an in-process node: the first
    /// pass registers its account, the machine (measured capacity) and the configured services; later passes only send
    /// heartbeats, with each service's health (online, degraded, offline) from its health URL.
    /// </summary>
    public sealed class CogResourceAgentTests : TestBase
    {
        /// <summary>Runs the agent checks.</summary>
        protected override void Execute()
        {
            using CogTestNode node = CogTestNode.Start();
            using LocalHttpServer healthy = new LocalHttpServer("{\"status\":\"ok\"}");
            using LocalHttpServer failing = new LocalHttpServer("{\"status\":\"down\"}", statusCode: 500);
            String dead = $"http://127.0.0.1:{CogTestNode.FreePort()}/health";

            CogAgentOptions options = new CogAgentOptions
            {
                CogUrl = node.Url,
                AccountName = "agent-host",
                ServerResourceId = "server:agent-host",
                Tags = new List<String> { "test" },
                Resources = new List<CogAgentResource>
                {
                    new CogAgentResource { ResourceId = "service:healthy", Kind = "service", HealthUrl = healthy.Url, Capacity = new() { ["requestsPerSecond"] = 100 } },
                    new CogAgentResource { ResourceId = "service:failing", Kind = "service", HealthUrl = failing.Url },
                    new CogAgentResource { ResourceId = "service:dead", Kind = "service", HealthUrl = dead }
                }
            };
            using CogKeyPair key = CogKeyPair.Create("agent-host");
            using CogClient client = node.Client(key);
            CogResourceAgent agent = new CogResourceAgent(options, client, new ServerResourceProbe(), new HttpClient { Timeout = TimeSpan.FromSeconds(3) });
            CheckEqual("server:agent-host", agent.ServerResourceId, "The machine's resource id");

            CogAgentCycle first = agent.RunOnceAsync().GetAwaiter().GetResult();
            CheckEqual(String.Empty, first.Error, "The first pass has no error");
            Check(first.RegisteredAccount, "...registers the agent's account");
            Check(first.RegisteredResources.Contains("server:agent-host") && first.RegisteredResources.Count == 4, "...records the machine and three services");
            CogResource? server = client.GetResourceAsync("server:agent-host").GetAwaiter().GetResult();
            Check(server != null && server.Owner == key.Address && server.Capacity.GetValueOrDefault("cores") >= 1, "The machine is on the chain with its cores");
            Check(server!.Capacity.ContainsKey("memoryGb") && server.Tags.Contains("test"), "...its memory and tags");
            Check(server.LastHeartbeatUtc != null, "...and a heartbeat");

            CheckEqual(CogResourceStatuses.Online, Status(client, "service:healthy"), "A service whose health URL answers 200 is online");
            CheckEqual(CogResourceStatuses.Degraded, Status(client, "service:failing"), "...one answering 500 is degraded");
            CheckEqual(CogResourceStatuses.Offline, Status(client, "service:dead"), "...one that does not answer is offline");
            Check(client.GetResourceAsync("service:healthy").GetAwaiter().GetResult()!.ParentResourceId == "server:agent-host", "Services are recorded as part of the machine");

            CogAgentCycle second = agent.RunOnceAsync().GetAwaiter().GetResult();
            Check(!second.RegisteredAccount && second.RegisteredResources.Count == 0, "The second pass registers nothing again");
            CheckEqual(4, second.Heartbeats.Count, "...and sends four heartbeats");
            CheckEqual(second, agent.LastCycle, "LastCycle is the latest pass");

            CogAgentCycle broken = new CogResourceAgent(new CogAgentOptions { CogUrl = dead, ServerResourceId = "server:x" }, new CogClient(new Uri($"http://127.0.0.1:{CogTestNode.FreePort()}/"), key, TimeSpan.FromSeconds(2))).RunOnceAsync().GetAwaiter().GetResult();
            Check(broken.Error.Length > 0, "A pass that cannot reach COG reports the error instead of throwing");
        }

        /// <summary>A resource's status on the chain.</summary>
        private static String Status(CogClient client, String id) => client.GetResourceAsync(id).GetAwaiter().GetResult()?.Status ?? "(missing)";
    }
}
