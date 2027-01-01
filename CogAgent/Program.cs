// Copyright (c) 2026 iEmbodied.ai
//
// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogSdk.Hosting;

// CogAgent: keeps this server, and the APIs and services on it, recorded on COG (CogSdk.Hosting.CogResourceAgent).
// On start it registers its account and resources when they are not on the chain; then every CogAgent:HeartbeatSeconds
// it measures the machine and sends a heartbeat with its status and usage, updating the recorded capacity when it changed.
// Settings (appsettings.json, environment variables CogAgent__..., command line --CogAgent:...):
//   CogAgent:CogUrl            the COG node (default http://localhost:5192/)
//   CogAgent:KeyFile           the agent's key (created on first start; keep it private)
//   CogAgent:AccountName, AccountKind, ServerResourceId, ServerEndpoint, Tags, Visibility, RecordServer
//   CogAgent:Resources         APIs and services on this server: ResourceId, Name, Kind, Endpoint, Capacity, HealthUrl...
//   CogAgent:HeartbeatSeconds  default 300; RetrySeconds default 30
// Install as a Windows service:  sc.exe create CogAgent binPath= "C:\cog\CogAgent.exe" start= auto

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options => options.ServiceName = "CogAgent");
builder.Services.AddSystemd();
builder.Services.AddCogResourceAgent(builder.Configuration, options =>
{
    // A relative key file lives next to the agent, not in whatever folder it was started from.
    if (!Path.IsPathRooted(options.KeyFile))
    {
        options.KeyFile = Path.Combine(AppContext.BaseDirectory, options.KeyFile);
    }
});

IHost host = builder.Build();
host.Run();
