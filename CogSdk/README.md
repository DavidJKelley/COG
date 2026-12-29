# CogSdk

.NET 10 class library (NuGet id `Cog.Sdk`) for building on **COG**, a blockchain of server and software
resources. Use it to record resources (servers, APIs, services, datasets, models...) on the chain, to give and check
access, to lease capacity, and to protect your own ASP.NET Core API so that only accounts with a COG grant can call it.
Everything else in COG (the node, the command line, the agent, the explorer) is built on it.

## The ideas in one page

* **Accounts are keys.** Each server, piece of software or person has an ECDSA P-256 key pair. Its **address** is
  `cog` + the first 20 bytes of SHA-256 of the public key, in hex (43 characters). Nothing else identifies an account.
* **Transactions** are signed by their sender and carry a per-account **nonce** (1, 2, 3...), so they cannot be replayed
  or reordered. Types: `account.register` / `account.update`, `resource.register` / `update` / `heartbeat` / `retire`,
  `access.grant` / `access.revoke`, `lease.open` / `lease.release`, `usage.report`, `validator.add` / `validator.remove`,
  `instance.register` / `instance.update` / `instance.revoke`.
* **Blocks** are sealed by **validators** (proof of authority): each block names the previous block's hash, the Merkle
  root of its transactions and the validator, and is signed by it. The state (accounts, resources, grants, leases, usage)
  is what you get by replaying the blocks from genesis, so every node can check every other.
* **Permissions**, weakest to strongest: `read` < `use` < `lease` < `manage` < `admin`; a stronger one includes the weaker
  ones. A resource's owner, admins and validators may do anything with it. Public resources can be read by anyone.
  A grant on a server also covers the resources recorded as part of it (`ParentResourceId`); a `*` grant covers every
  resource of its grantor. Grants can expire and carry a **quota** (most capacity leased at once).
* **Leases** reserve capacity (`cores=2,memoryGb=8`) for a time, or the whole resource. Expired leases end at the first
  block after their end, the same way on every node.
* **Licensed instances**: validators and admins register the valid installations of a program (an ICOM instance), each with
  the public half of its own **license key**. The installation signs `GET /api/cog/license` with the key, and the node answers
  from the chain whether the license is good now. The key itself is never sent.
* **Signed requests**: calls to a COG node or to a COG-protected API carry `X-Cog-Address`, `X-Cog-PublicKey`,
  `X-Cog-Timestamp`, `X-Cog-Nonce`, `X-Cog-Content-SHA256` and `X-Cog-Signature` over
  `COG-REQ/1\n{METHOD}\n{path and query}\n{timestamp}\n{nonce}\n{body hash}`. A server checks the signature, the clock
  (5 minutes by default) and that the nonce was not used before.

## Code

| Folder / class | Purpose |
|---|---|
| `Crypto\CogKeyPair` | Create, load and save keys (`.cogkey` JSON; with a password the private key is stored as encrypted PKCS#8, AES-256 / PBKDF2-SHA256); sign and verify |
| `Crypto\CogLicenseKey` | A license key: the instance's id and a key pair, as text (`cogl1.<instance id>.<private key>`) for a key vault; only `PublicKey` goes on the chain |
| `Crypto\CogAddress`, `CogHash`, `CogKeyFile` | Addresses from public keys, SHA-256 hex and Merkle roots, the key file format |
| `Models\` | `CogTransaction`, `CogBlock`, `CogAccount`, `CogResource`, `CogGrant`, `CogLease`, `CogUsageRecord`, `CogAccessDecision`, `CogChainStatus`, `CogChainVerification`, `CogGenesisData`, `CogInstance`, `CogLicenseDecision`... and the constants (`CogInstanceStatuses`, `CogTransactionTypes`, `CogPermissions`, `CogResourceKinds`, `CogResourceStatuses`, `CogAccountKinds`, `CogLeaseStatuses`); `CogJson` is the JSON every part of COG uses |
| `Payloads\` | What each transaction type carries, one type per file: `AccountRegistration`, `AccountUpdate`, `ResourceRegistration`, `ResourceUpdate`, `ResourceHeartbeat`, `ResourceRetirement`, `AccessGrant`, `AccessRevocation`, `LeaseRequest`, `LeaseRelease`, `UsageReport`, `ValidatorChange`, `InstanceRegistration`, `InstanceUpdate`, `InstanceRevocation` |
| `Transactions\CogTransactionBuilder` | Builds and signs transactions for a key |
| `Client\CogClient` | The COG node's API: chain, blocks, transactions, accounts, resources, grants, leases, usage, access checks, instances and `CheckLicenseAsync`; `SendAsync` signs with the next nonce, submits and waits for the block; `CallResourceAsync` calls a resource's own API, signed |
| `Client\CogRequestSigner`, `CogSigningHandler`, `CogReplayGuard`, `CogRequestHeaders`, `CogRequestVerification` | Sign and verify HTTP requests (also as an `HttpClient` handler); `CogResourceQuery` filters resource lists |
| `Hosting\` | For services (`CogServiceCollectionExtensions`): `AddCogAccess` + `UseCogAccess` + `RequireCogPermission` or `[CogPermission]` (`CogPermissionAttribute`) to protect an API, with `CogAccessClient` asking the node, `AddCogClient`, `AddCogResourceAgent` (keep this server and its services recorded, with heartbeats), `ServerResourceProbe` and its `ServerSnapshot` (cores, memory, disks, CPU on Windows and Linux); `CogAgentResource` and `CogAgentCycle` describe what the agent records each round |

## Examples

Record a resource and give someone access:

```csharp
using CogSdk.Client;
using CogSdk.Crypto;
using CogSdk.Payloads;

using CogKeyPair key = CogKeyPair.LoadOrCreate("weather.cogkey", "weather-service");
using CogClient cog = new CogClient(new Uri("http://localhost:5192/"), key);
await cog.RegisterSelfAsync("weather-service", "software");          // once; null when already registered
await cog.RegisterResourceAsync(new ResourceRegistration
{
    ResourceId = "api:weather", Kind = "api", Endpoint = "https://weather.example.net/",
    Capacity = new() { ["requestsPerMinute"] = 600 }, Visibility = "public"
});
(_, String grantId) = await cog.GrantAsync("api:weather", "cog3f1c...", new[] { "use" }, DateTimeOffset.UtcNow.AddDays(30));
```

Protect an ASP.NET Core API with COG grants (the API's own key must own or manage the resource, so it may ask the
chain about its callers):

```csharp
builder.Services.AddCogAccess(builder.Configuration);   // section CogAccess: CogUrl, ResourceId, KeyFile, Permission (use), CacheSeconds (30), MaxClockSkewSeconds (300), MaxBodyBytes (10 MB), AnonymousPaths (/health)
var app = builder.Build();
app.UseRouting();
app.UseCogAccess();
app.MapGet("/forecast", (HttpContext context) => $"Hello {CogCaller.From(context)?.Address}");
app.MapPost("/admin/reset", () => "ok").RequireCogPermission("manage");
app.MapGet("/about", () => "public").RequireCogPermission("none");
```

Unsigned or tampered requests get **401**, callers without a grant **403** (with the chain's reason), and **503** when
the COG node cannot be asked. Call such an API with `cog.CallResourceAsync("api:weather", HttpMethod.Get, "/forecast")`,
the `cog call` command or CogExplorer's API tester.

Check a license key (from a key vault, never from a file in the program):

```csharp
using CogLicenseKey license = CogLicenseKey.Parse(keyFromVault);
using CogClient cog = new CogClient(new Uri("https://cog.example.net/"), license.Key);
CogLicenseDecision decision = await cog.CheckLicenseAsync("icom");
if (!decision.Valid) Console.WriteLine(decision.Reason);   // unknown-license, wrong-product, suspended, revoked, expired
```

Keep a server recorded from inside any .NET host: `builder.Services.AddCogResourceAgent(builder.Configuration)` (section
`CogAgent`, see [CogAgent](../CogAgent/README.md)).

## Build and pack

```powershell
dotnet build CogSdk
dotnet pack CogSdk -c Release     # bin\Release\Cog.Sdk.1.0.0.nupkg
```

## Tests

`dotnet run --project Tests`: `CogKeyPairTests`, `CogTransactionTests`, `CogRequestSignerTests`, `CogAccessMiddlewareTests` (a
protected API and a COG node in-process), `CogResourceAgentTests`, `ServerResourceProbeTests`, `CogLicenseTests`; the client is also covered
by `CogApiTests`.
