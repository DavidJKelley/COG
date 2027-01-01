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
