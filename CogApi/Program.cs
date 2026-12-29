using CogApi.Services;

// CogApi: a COG node (port 5192) of a blockchain of server and software resources.
//   GET  /api/cog/status                       the chain: id, height, last hash, validators, counts
//   GET  /api/cog/blocks?from=0&limit=50       blocks in order; /api/cog/blocks/latest; /api/cog/blocks/{index or hash}
//   POST /api/cog/blocks                       a block sealed by another validator (signed by a validator)
//   POST /api/cog/transactions                 a signed transaction (CogSdk builds them); 202 pending, 400 rejected
//   GET  /api/cog/transactions/{id}            pending or confirmed; GET /api/cog/transactions?address=&type=&limit=
//   GET  /api/cog/pending                      transactions waiting for the next block
//   GET  /api/cog/accounts[/{address}[/nonce|/grants|/leases]]
//   GET  /api/cog/resources?kind=&owner=&tag=&status=&q=   and /api/cog/resources/{id}[/grants|/leases|/usage]
//   GET  /api/cog/leases/{id}, /api/cog/grants/{id}
//   GET  /api/cog/access?resource=&address=&permission=    may this account do this with this resource now?
//   GET  /api/cog/instances[?product=&status=], /api/cog/instances/{id}     licensed instances (ICOM installations)
//   GET  /api/cog/license?product=icom         is the license key that signed this request good now?
//   GET  /api/cog/validators, /api/cog/verify
// Requests are signed with the caller's COG key (X-Cog-* headers, CogSdk.Client.CogRequestSigner); what a caller may see
// depends on who it is. Settings: see CogApi.Services.CogNodeOptions.

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.AddCogNode();

WebApplication app = builder.Build();
await app.StartCogNodeAsync();
app.MapCogApi();
app.Run();
