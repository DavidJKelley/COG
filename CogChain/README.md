# CogChain

.NET 10 class library: the **COG ledger**, the part of a COG node that keeps the chain. It checks transactions against
the rules, seals blocks, takes blocks from other validators, replays the stored chain into the current state and verifies
it. [CogApi](../CogApi/README.md) hosts it; the `cog verify` command and the tests use it directly.

## Code

| Class | Purpose |
|---|---|
| `CogLedger` | The chain and its state. `InitializeAsync` loads and replays the stored blocks (creating genesis on a new chain, with the node's key as validator when none are configured); `SubmitAsync` checks a transaction against the state plus everything pending and queues it; `IsTurnOf` / `SealAsync` seal the pending transactions into a signed block; `AcceptBlockAsync` takes the next block from a peer (accepted, known, ahead, fork, invalid); `ReplaceChainAsync` switches to a longer valid chain from the same genesis (dropped transactions go back to pending); `Verify` / `VerifyBlocks` check a chain from genesis; and the queries the API serves |
| `CogState` | The rules and the state: accounts, resources, grants, leases, usage, licensed instances, validators. `Apply` checks one transaction (signature, nonce, age, sender, permissions, capacity, quotas) and applies it or throws `CogValidationException`; `Decide` answers "may this account do this with this resource now, and why", `DecideLicense` "is this license key good for this product now, and why" |
| `CogGenesis`, `CogBlockAcceptance`, `CogChainOptions`, `CogValidationException` | Genesis blocks, results, settings, rule errors |
| `Store\ICogBlockStore` | Where blocks are kept: `InMemoryCogBlockStore` (tests, trying out), `FileCogBlockStore` (one JSON block per line in `chain.jsonl`, flushed per block; a torn last line is ignored), `PostgresCogBlockStore` (schema `cog`, CogApi's `Scripts\cog_chain.sql`) |

## Rules worth knowing

* Validators take turns by time slot (`BlockIntervalSeconds`); when the validator whose turn it is stays quiet for three
  slots, another one seals. With one validator it always seals.
* Registration is open by default (a key may register itself); with `OpenRegistration` false only validators and admins
  register accounts. Only validators make admins and add or remove validators; the last validator cannot be removed.
* Resource ids are lower-case letters, digits and `. : _ - /` (for example `server:web-01`, `api:billing/v2`).
* Granting `use`, `read` or `lease` needs `manage` on the resource; granting `manage` or `admin` needs `admin`.
* A lease needs `lease` (or ownership), a live resource, free capacity, and stays within the grant's quota. Leasing the
  whole resource (no amounts) needs no other open lease, and blocks others until it ends.
* Only validators and admins register, change or revoke licensed instances. Each instance has a license key of its own, which
  no account and no other instance uses. A suspended instance can be resumed; a revoked one stays revoked.
* **Every node must know every transaction type.** A node from before December 2026 refuses blocks with `instance.*`
  transactions, so update all nodes of a chain before registering the first instance.
* Transactions older than `TransactionMaxAgeHours` or stamped more than `MaxClockSkewSeconds` in the future are refused.

## Configuration (`Cog` section, from CogApi)

| Setting | Default | Meaning |
|---|---|---|
| `ChainId` | icom-cog | Name of the chain (in genesis) |
| `Validators` | [] | `Address`, `PublicKey`, `Name`, `Url` of the genesis validators; empty: the first node's key |
| `OpenRegistration` | true | Whether keys may register themselves |
| `BlockIntervalSeconds` | 2 | Time slot per validator |
| `MaxTransactionsPerBlock`, `MaxPendingTransactions` | 500, 10000 | Limits |
| `MaxClockSkewSeconds`, `TransactionMaxAgeHours`, `MaxPayloadLength` | 120, 24, 65536 | Transaction checks |

## Tests

`dotnet run --project Tests`: `CogStateTests` (the rules), `CogLedgerTests` (genesis, sealing, replay, peers, forks, verify,
validators), `CogLicenseTests` (instances and licenses), `FileCogBlockStoreTests`, `PostgresCogBlockStoreTests` (needs `COG_TEST_CONNECTION`).
