# CogApi

ASP.NET Core API and background services (.NET 10), port **5192**: a **COG node**. It keeps the COG chain
([CogChain](../CogChain/README.md)), takes signed transactions, seals blocks when its key is a validator, keeps in step
with its peers, and answers what is on the chain. Servers and software reach COG through it, with
[CogSdk](../CogSdk/README.md), the [cog command line](../CogCli/README.md), the [CogAgent](../CogAgent/README.md) service
or [CogExplorer](../CogExplorer/README.md).

## API

| Call | What it does |
|---|---|
| `GET /api/cog/status` | The chain: id, height, last hash and time, counts, validators, whether registration is open, this node's address |
| `GET /api/cog/blocks?from=0&limit=50`, `/api/cog/blocks/latest?limit=20`, `/api/cog/blocks/{index or hash}` | Blocks with their transactions |
| `POST /api/cog/blocks` | A block sealed by another validator (the request must be signed by a validator): 200 accepted or known, 400 invalid, 409 ahead or a fork |
| `POST /api/cog/transactions` | A signed transaction: **202** pending (in a block within a few seconds), **400** rejected with the reason |
| `GET /api/cog/transactions/{id}`, `GET /api/cog/transactions?address=&type=&limit=`, `GET /api/cog/pending` | Pending or confirmed transactions (with their block), by sender or type |
| `GET /api/cog/accounts[?kind=]`, `/api/cog/accounts/{address}`, `.../nonce` | Accounts and the next nonce |
| `GET /api/cog/accounts/{address}/grants`, `.../leases?active=` | Grants and leases an account holds (the account itself, admins and validators) |
| `GET /api/cog/resources?kind=&owner=&tag=&status=&q=&includeRetired=&limit=`, `/api/cog/resources/{id}` | Resources: public ones for everybody, private ones for whoever may read them |
| `GET /api/cog/resources/{id}/grants`, `.../leases?active=`, `.../usage?limit=` | Grants and leases on a resource (owner, managers, admins), usage records |
| `GET /api/cog/grants/{id}`, `GET /api/cog/leases/{id}` | One grant or lease (the parties, managers and admins) |
| `GET /api/cog/access?resource=&address=&permission=` | **May this account do this with this resource now?** `{ allowed, reason, grantId, endpoint, height }`. Signed; ask about yourself, or about a resource you own or manage (that is how a protected API checks its callers) |
| `GET /api/cog/instances?product=&status=&limit=`, `/api/cog/instances/{id}` | Licensed instances (ICOM installations): id, product, name, licensee, status, end of the license, public key |
| `GET /api/cog/license?product=icom` | **Is the license key that signed this request good for this product now?** `{ valid, reason, instanceId, product, expiresUtc, chainId, height }`; `reason` is `valid`, `unknown-license`, `wrong-product`, `suspended`, `revoked` or `expired`. 401 when unsigned |
| `GET /api/cog/validators`, `GET /api/cog/verify` | Validators; the node checks its whole chain again |
| `GET /`, `GET /health` | Node status (address, sealing, blocks sealed, store, peers), health |

Reads may be signed (X-Cog-* headers, see CogSdk): what a caller sees depends on who it is. With
`Cog:RequireSignedReads` the node answers signed requests only. Transactions need no signed request: they carry their
own signature. Errors are `{ "error": "..." }` with 400, 401, 403 or 404.

## Several nodes

Each node keeps the whole chain. List the other nodes in `Cog:Peers` (validators' `Url`s are added). A validator sends
each block it seals to its peers; a node that does not seal passes transactions on to its peers. Every
`PeerSyncSeconds` each node asks its peers for their status and takes the blocks it is missing, or, after a fork, the
longer valid chain from the same genesis. To start a chain with several validators, put all of them in `Cog:Validators`
(addresses and public keys from `cog keygen`) on every node before the first start, or add them later with
`cog validator add`.

## Licensed instances

The chain can hold which installations of a program are valid, and answer for their licenses. The
installation asks with [CogSdk](../CogSdk/README.md)'s `CheckLicenseAsync`. Validators and admins register an
instance with `cog instance register` ([CogCli](../CogCli/README.md)), and renew, suspend, re-key or revoke it later.

* **Update every node before the first `instance.*` transaction.** Older nodes refuse blocks that hold one.
* Anyone who can read the chain can read an instance's name, licensee and end date. `Cog:RequireSignedReads` with
  `Cog:OpenRegistration` = false keeps strangers out; a license check still works then, because it is signed.
* Answers are only as trustworthy as the connection: serve the node over https when it is not on the same computer.

## Configuration

In `appsettings.json`, user secrets, environment variables (`Cog__Store`) or the command line:

| Setting | Default | Meaning |
|---|---|---|
| `Cog:Store` | File | `File` (`<DataFolder>\chain.jsonl`), `Postgres` (schema `cog` in `ConnectionStrings:Cog`, migrated on start when `Database:MigrateOnStartup`), or `Memory` |
| `Cog:DataFolder` | cog-data | Folder for the file store and the node key (relative to the content root) |
| `Cog:ValidatorKeyFile` / `Cog:ValidatorPrivateKey` | `<DataFolder>\validator.cogkey` / empty | The node's key. Give the private key as an environment variable from a key vault, never in a file |
| `Cog:CreateKey` | true | Create the key file on first start |
| `Cog:Seal` | true | Seal blocks when the key is a validator's |
| `Cog:Peers`, `Cog:PeerSyncSeconds` | [], 10 | Other nodes, how often to sync |
| `Cog:RequireSignedReads` | false | Refuse unsigned reads |
| `Cog:MaxRequestSkewSeconds` | 300 | Clock skew allowed on signed requests |
| `Cog:ChainId`, `Validators`, `OpenRegistration`, `BlockIntervalSeconds`, ... | | The chain's rules, see [CogChain](../CogChain/README.md) |

On a new chain with no `Cog:Validators`, the node's own key becomes the only validator: the first node started is the
chain's authority. Keep `validator.cogkey` safe; whoever has it can seal blocks.

## Build and run

```powershell
dotnet run --project CogApi            # http://localhost:5192 (file store in CogApi\cog-data)
dotnet run --project CogCli -- status  # the chain
```

## Code

`Program.cs` (wiring), `Services\CogNodeSetup` (`AddCogNode`, `StartCogNodeAsync`), `CogNodeHost` (settings from
elsewhere and the database tables: change it to fit COG into another system), `CogNode` (ledger, key, request
authentication with a replay guard), `CogEndpoints` (the routes), `CogBlockProducer` (seals in its turn),
`CogPeerClient` / `CogPeerSync` (peers), `CogNodeOptions`.

## Tests

`dotnet run --project Tests`: `CogApiTests` hosts the node in-process on a free localhost port (memory store) and drives it with
CogClient; `CogAccessMiddlewareTests`, `CogResourceAgentTests`, `CogCliTests`, `CogLicenseTests` and the CogExplorer tests
use the same in-process node.
