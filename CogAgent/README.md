# CogAgent

.NET 10 worker service that keeps **this server, and the APIs and services on it, recorded on COG**. Install it on each
machine whose resources should be on the chain. It runs as a Windows service or a systemd unit, or from the console.

On start it registers its account (its key file is created on first start) and records the machine as
`server:<host name>` with its measured capacity (cores, memory, disk) and attributes (operating system, architecture,
runtime, disks), and each configured resource as part of the machine. Then, every `HeartbeatSeconds`, it measures the
machine and sends heartbeats: the machine's usage, and each resource's status from its health URL (200: `online`,
another answer: `degraded`, no answer: `offline`). It updates the recorded capacity when it changes by more than
`CapacityChangeThreshold`. It is `CogSdk.Hosting.CogResourceAgent`, which any .NET host can also run with
`builder.Services.AddCogResourceAgent(builder.Configuration)`.

## Configuration (`CogAgent` section of appsettings.json, or `CogAgent__...` environment variables)

| Setting | Default | Meaning |
|---|---|---|
| `CogUrl` | http://localhost:5192/ | The COG node |
| `KeyFile` | cog-agent.cogkey | The agent's key, next to the program (created when missing; keep it private) |
| `AccountName`, `AccountKind` | host name, server | The account it registers |
| `RecordServer`, `ServerResourceId`, `ServerEndpoint` | true, `server:<host>`, host name | The machine's resource |
| `Tags`, `Visibility` | [], public | On the machine's resource |
| `Resources` | [] | APIs and services here: `ResourceId`, `Name`, `Kind`, `Description`, `Endpoint`, `Capacity`, `Attributes`, `Tags`, `Visibility`, `HealthUrl` |
| `HeartbeatSeconds`, `RetrySeconds` | 300, 30 | How often; how soon to retry after a failure |

```json
"Resources": [
  { "ResourceId": "api:weather", "Kind": "api", "Endpoint": "https://weather.example.net/",
    "HealthUrl": "https://weather.example.net/health", "Capacity": { "requestsPerMinute": 600 } }
]
```

When COG registration is closed, a validator or admin registers the agent's key: its public key is in the agent's key
file (`PublicKey`), and `cog register --publickey <key> --name <host> --kind server` or CogExplorer's *Register another
key* records it. The agent keeps retrying until then.

## Build, run, install

```powershell
dotnet run --project CogAgent
dotnet publish CogAgent -c Release -o C:\cog
sc.exe create CogAgent binPath= "C:\cog\CogAgent.exe" start= auto
sc.exe start CogAgent
```

On Linux: `dotnet publish CogAgent -c Release -o /opt/cog-agent` and a systemd unit with `Type=notify`.

## Tests

`dotnet run --project Tests -- CogResourceAgentTests ServerResourceProbeTests`.
