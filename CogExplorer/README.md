# CogExplorer

WPF desktop app (.NET 10, Windows): the **COG blockchain explorer and wallet**. Look through everything on the COG
chain (blocks, transactions, resources, accounts), open a key from your wallet to act on it (record resources, grant
and revoke access, lease capacity, report usage...), and try resource APIs with signed requests. It has
a command deck of Metro tiles, section headers, a side panel and a status strip (the theme is in `Theming`).

```
 EXPLORE                                  WALLET                              ACT                        FIND            WALLET KEY     CHAIN
 BLOCKS TXS RESOURCES ACCOUNTS VERIFY REFRESH   OPEN NEW KEY IMPORT MY ITEMS LOCK   RECORD GRANT LEASE MORE   [#12, cog…]     Alice · cog3f…  #128 · 342 tx
 ⓘ VIEW ONLY  You can look at blocks, transactions, public resources and accounts. Open a wallet key to...  [Open wallet]
┌ BLOCKS ──────────────┐┌ ON THE CHAIN ──────────────────────┐┌ WALLET AND API TESTER ──────────┐
│ ITEM  WHAT   INFO    ││ SERVER · ONLINE                    ││ ADDRESS cog3f1c…        [Copy]  │
│ #128  2 tx   just now││ Web 01                             ││ ACCOUNT Alice · person · 12 tx  │
│ #127  1 tx   1 min   ││ FACTS  capacity, free, owner, …    ││ [Open account] [Export key…]    │
│ …                    ││ WITH YOUR WALLET [Grant…][Lease…]  ││ TEST AN API                     │
│                      ││ LINKS  owner, block, part of …     ││ SEND TO resource  api:weather   │
│                      ││ RECORD (JSON)                      ││ GET /forecast?city=Oslo  [Send] │
└──────────────────────┘└────────────────────────────────────┘│ 200 OK · 84 ms · signed by …    │
 STATUS  …                                                     └─────────────────────────────────┘
```

## Using it

* **Exploring (no key needed).** **BLOCKS** lists the newest blocks, **TXS** the transactions waiting for a block and
  the newest confirmed ones (described in words: "grants use on api:weather to cog…"; licensed instances show up here too,
  and are managed with [`cog instance`](../CogCli/README.md#licensed-instances)), **RESOURCES** the resources
  (type words to filter), **ACCOUNTS** every key on the chain. Double-click (or Enter) opens an item in the middle:
  its facts, links to what it refers to (block, sender, owner, resource, the block before and after...) and the record
  as JSON. A transaction's signature is checked by the explorer itself. **FIND** (Ctrl+F) takes a block number (`#12`),
  a block hash or transaction id, an address, a grant or lease id or a resource id. **VERIFY** asks the node to check
  every block; **REFRESH** (F5) reads everything again. Without a key you see what anyone may: public resources, and no
  grants or leases. A **VIEW ONLY** banner says so.
* **The wallet.** Keys live in a folder on this computer (default `%APPDATA%\CogExplorer\wallet`, one `.cogkey` file
  each, the same format as `cog keygen`). **NEW KEY** makes one, protected by a password if you give one (recommended;
  the private key is then stored encrypted). **IMPORT** adds a key file (for example from `cog keygen` or another
  computer). **OPEN** picks the key to sign with (its password when protected); the deck then shows who you are, the
  right panel your address and account, and **MY ITEMS** the resources you own and the grants and leases you hold.
  **Export key…** copies the key file out (still protected when it was). **LOCK** closes the key. Keys never leave the
  computer: only signatures and public keys are sent.
* **Acting.** With a key open: **RECORD** a resource you own (id, kind, endpoint, capacity, visibility, part of,
  tags, attributes), **GRANT** access (permissions, expiry, lease quota), **LEASE** capacity, and under **MORE**:
  *Register account* (this key), *Register another key* (validators and admins), *Revoke*, *Release*, *Report usage*,
  *Heartbeat*, *Retire*. The open item offers the actions that fit it (on a resource: Grant, Lease, Report usage...; on
  a grant: Revoke; on a lease: Release; on an account: Grant this account access) with its ids filled in. Each form
  shows who signs; **Sign and send** builds the transaction, signs it, sends it and waits for its block, then opens what
  it changed. COG's refusals (no permission, not enough free capacity, over the quota...) are shown with the reason.
* **Testing APIs.** The API tester sends a request to a **resource**'s API (at the endpoint recorded on the chain, plus
  the path), to the **node** itself, or to any **url**: method, path, headers, JSON body. With *Sign with the open key*,
  the request carries your COG signature, so a COG-protected API (CogSdk's `UseCogAccess`) checks your grant: 401
  unsigned, 403 without a grant, through with one. The answer shows the status, time, who signed, the body (JSON
  indented) and the headers. *Test this API* on an open resource fills it in and sends.

## Configuration

`appsettings.json` beside the program, then environment variables (`CogApi__Url`,
`CogExplorer__WalletFolder`, ...). The status strip says where the settings came from.

| Setting | Default | Meaning |
|---|---|---|
| `CogApi:Url` | http://localhost:5192/ | The COG node |
| `CogExplorer:TimeoutSeconds` | 30 | Per request (node and API tester) |
| `CogExplorer:WalletFolder` | `%APPDATA%\CogExplorer\wallet` | Where wallet keys are kept (environment variables are expanded) |
| `CogExplorer:BlockPageSize`, `ListLimit` | 50, 500 | How many blocks and other rows the lists show |
| `CogExplorer:ConfirmationTimeoutSeconds` | 60 | How long to wait for a transaction's block |

## Build and run

```powershell
dotnet run --project CogApi           # the COG node, http://localhost:5192
dotnet run --project CogExplorer
```

## Code

`CogExplorer` (WPF): `MainWindow` (deck, list, item, wallet and API tester; every action runs through `Busy`, which
shows failures in the status strip and a dialog), `MainViewModel`, `Views\ActionWindow` (a wallet action's form, built
from its fields), `Views\Prompt` (name, password and pick-a-key dialogs), `DetailAction`, `RelayCommand`,
`Views\InverseBoolToVisibility`.

`CogExplorerCore` (.NET 10 class library, no WPF):

| Class | Purpose |
|---|---|
| `CogExplorerSession` | The node client and the open key: lists as rows, items as `ExplorerDetail` (facts, links, JSON), `SearchAsync`, `OpenWalletAsync` / `CloseWallet`, `WalletSummaryAsync` |
| `CogWallet`, `WalletEntry`, `WalletSummary` | The key folder: list, create, import, open, export |
| `WalletActions`, `WalletAction`, `WalletActionField`, `WalletActionResult`, `InputParser` | The actions, their forms, and reading what people type (`cores=2`, `30m`, `a, b`) |
| `ApiTester`, `ApiTestRequest`, `ApiTestResult` | The API tester |
| `ExplorerRow`, `ExplorerDetail`, `ExplorerLink`, `ExplorerFormat` | What the window shows |
| `CogExplorerOptions`, `CogExplorerConfiguration`, `Notifier` | Settings |

## Tests

The window is not tested (WPF); CogExplorerCore is, in `Tests\CogExplorer` (`dotnet run --project Tests`, nothing
installed): `CogWalletTests`, `CogExplorerSessionTests`, `WalletActionsTests` and `ApiTesterTests`, against a COG node
and a COG-protected API hosted in-process on free localhost ports.
