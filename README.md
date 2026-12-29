# COG

**COG records server and software resources on a blockchain, and manages who may use them.** A server, API or service is
recorded by its owner, who grants others access with an end date and a quota; others lease capacity and report what they
used. Every change is a signed transaction in a block sealed by a validator, so anyone can check who holds what. There is
no coin and no mining: it is a permissioned, proof-of-authority chain that runs on ordinary servers.

COG can also record which installations of a program are licensed, and answer whether a license key is good.

| Project | What it is |
|---|---|
| [CogSdk](CogSdk/README.md) | The SDK: keys, signed transactions and requests, the node client, and middleware that protects an ASP.NET Core API with COG grants |
| [CogChain](CogChain/README.md) | The ledger: rules, blocks, replay and verification, stores (file, memory, PostgreSQL) |
| [CogApi](CogApi/README.md) | A COG node, port 5192 |
| [CogCli](CogCli/README.md) | `cog`, the command line |
| [CogAgent](CogAgent/README.md) | A service that keeps a server recorded, with heartbeats |
| [CogExplorer](CogExplorer/README.md) | Windows desktop explorer and wallet (its logic is in CogExplorerCore) |
| `Tests` | The tests, a console program |

## Start

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). Everything but CogExplorer also runs on Linux and macOS.

```powershell
dotnet run --project CogApi                 # a node on http://localhost:5192, with its chain in CogApi\cog-data
dotnet run --project CogCli -- status       # look at the chain
dotnet run --project CogCli -- help         # everything cog can do
dotnet run --project CogExplorer            # Windows
```

The first start makes the node's key, `cog-data\validator.cogkey`, which is the only validator of the new chain. Keep it
private and back it up: whoever has it controls the chain.

A first session:

```powershell
dotnet run --project CogCli -- keygen me.cogkey --name me
dotnet run --project CogCli -- register --key me.cogkey --name me --kind person
dotnet run --project CogCli -- resource server --key me.cogkey          # record this machine
```

## Before you use it for real

* Serve the nodes over https, set `Cog:OpenRegistration` to false and `Cog:RequireSignedReads` to true.
* Use several validators on different machines.
* Keep `.cogkey` and `.license` files out of Git and synced folders. They are private keys.
* What is on the chain stays there, and everyone who can read the chain can read it. Put no personal data in it.
* Every node must run a version that knows the transaction types in use, so update all nodes together.
* COG has not had an outside security audit.

## Build and test

```powershell
dotnet build Cog.slnx                       # on Linux and macOS, build the projects you need
dotnet run --project Tests                  # all tests
dotnet run --project Tests -- CogLedgerTests CogApiTests
```

The tests need nothing installed. Only `PostgresCogBlockStoreTests` skips itself unless `COG_TEST_CONNECTION` is a
PostgreSQL login that may create databases.

## Where this code comes from

COG began as a part of ICOM, and its master code is still kept there. This repository is a copy made from it, and
the next copy can overwrite a change made here. That is also why some defaults are called `icom`, such as the
product a license is for. They are part of the chain's rules, so changing them would split a chain between nodes.

The license below is for the copy in this repository. It does not apply to ICOM, or to the COG code kept in ICOM, which its
owner uses on separate terms.

## License

COG is licensed under the Reciprocal Public License
Version 1.5 (RPL-1.5).

Commercial use, modification, and redistribution are
permitted subject to the terms of the license.

Modifications, derivative works, and required components
must be made publicly available under the terms of the
RPL upon deployment, including qualifying internal
commercial deployments.

See the [LICENSE](LICENSE) file for complete terms.

SPDX-License-Identifier: RPL-1.5
