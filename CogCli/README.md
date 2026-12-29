# CogCli (`cog`)

.NET 10 console app, the **COG command line**: create keys, register accounts and resources, grant and revoke access,
lease capacity, report usage, register licensed instances, call COG-protected APIs, and look at and verify the chain. Built on
[CogSdk](../CogSdk/README.md); the output assembly is `cog`.

```powershell
dotnet run --project CogCli -- help
cog keygen me.cogkey --name "Alice"                       # a key (keep the file private)
$env:COG_KEY_FILE = "me.cogkey"                            # or --key me.cogkey on each command
cog register --name Alice --kind person
cog resource server --tag lab                              # measure this machine and record it (server:<host>)
cog resource register --id api:weather --kind api --endpoint https://weather.example.net/ --capacity requestsPerMinute=600
cog grant --resource server:lab-01 --to cog3f1c... --permissions use,lease --quota cores=4 --expires 30d
cog access --resource server:lab-01 --address cog3f1c... --permission lease
cog lease --resource server:lab-01 --amount cores=2,memoryGb=8 --seconds 7200 --purpose "nightly build"
cog usage --resource server:lab-01 --lease lease-... --usage coreHours=3.5
cog release --lease lease-...
cog call --resource api:weather --path "/forecast?city=Oslo"
cog status; cog blocks; cog block 12; cog tx <id>; cog pending; cog verify
```

Every command takes `--url` (default `COG_URL`, else http://localhost:5192/), `--key` (default `COG_KEY_FILE`) and
`--json`. `cog help` lists them all (`CogCommandLine.Help`). `cog verify` downloads the whole chain and checks every
block here, so it does not have to trust the node.

Exit codes: 0 done, 1 failed (COG refused, could not connect...: the reason is printed), 2 usage error.

## Licensed instances

A validator or admin registers the valid installations of a program, such as ICOM instances:

```powershell
cog instance register --id icom-01 --licensee "Example Ltd" --expires 365d --license-file icom-01.license
cog license check --license-file icom-01.license           # VALID, or why not
cog instances --status active; cog instance show icom-01
cog instance renew --id icom-01 --expires 365d             # or never
cog instance suspend --id icom-01 --reason "unpaid"; cog instance resume --id icom-01
cog instance rekey --id icom-01 --license-file new.license # the old license key stops working
cog instance revoke --id icom-01 --reason "closed"         # for good
```

`--license-file` names a new file that gets the license key. It is a private key: put it in the instance's key vault and
delete the file. An existing file is never overwritten. Whoever runs the instance can also make the key themselves
(`cog license new --id icom-01 --license-file icom-01.license`) and send you only the public key, for `--publickey`.
Everything registered except the license key is readable by whoever can read the chain. Update every COG node before
registering the first instance.

## Code

`Program.cs`, `CogCommandLine` (help and every command), `CogCommandContext` (url, key, client, output), `CliArguments`,
`CliUsageException`.

## Tests

`dotnet run --project Tests -- CogCliTests CogLicenseTests`: runs the commands in-process against an in-process COG node.
