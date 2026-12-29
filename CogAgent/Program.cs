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
