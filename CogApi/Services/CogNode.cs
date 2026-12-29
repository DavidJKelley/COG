// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogChain;
using CogSdk.Client;
using CogSdk.Crypto;
using Microsoft.AspNetCore.Http.Features;

namespace CogApi.Services
{
    /// <summary>
    /// The node: its ledger, its own key (a validator's, or just an identity for talking to peers), and the check of
    /// signed requests. One per CogApi process.
    /// </summary>
    public sealed class CogNode
    {
        private readonly CogReplayGuard _replay;

        /// <summary>Creates the node.</summary>
        public CogNode(CogLedger ledger, CogNodeOptions options, CogKeyPair key)
        {
            Ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            Options = options ?? throw new ArgumentNullException(nameof(options));
            Key = key ?? throw new ArgumentNullException(nameof(key));
            _replay = new CogReplayGuard(TimeSpan.FromSeconds(Math.Max(60, options.MaxRequestSkewSeconds) * 2));
        }

        /// <summary>The ledger.</summary>
        public CogLedger Ledger { get; }

        /// <summary>The node's settings.</summary>
        public CogNodeOptions Options { get; }

        /// <summary>The node's key.</summary>
        public CogKeyPair Key { get; }

        /// <summary>Whether this node seals blocks (its key is a validator and Seal is on).</summary>
        public Boolean IsSealing => Options.Seal && Ledger.IsValidator(Key.Address);

        /// <summary>Blocks this node sealed since it started.</summary>
        public Int64 BlocksSealed { get; set; }

        /// <summary>The last time a sync with a peer happened, and how it went, per peer URL.</summary>
        public Dictionary<String, String> PeerStatus { get; } = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Who signed the request: Valid with the address; Signed = false when there are no COG headers; otherwise the error.
        /// Reads (and buffers) the body to check its hash.
        /// </summary>
        public async Task<CogRequestVerification> AuthenticateAsync(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (context.Items.TryGetValue(nameof(CogRequestVerification), out Object? cached) && cached is CogRequestVerification known)
            {
                return known;
            }
            Byte[] body = Array.Empty<Byte>();
            if (context.Request.ContentLength > 0 || context.Request.Headers.ContainsKey("Transfer-Encoding"))
            {
                context.Request.EnableBuffering();
                using MemoryStream copy = new MemoryStream();
                await context.Request.Body.CopyToAsync(copy, context.RequestAborted).ConfigureAwait(false);
                context.Request.Body.Position = 0;
                body = copy.ToArray();
            }
            String target = context.Features.Get<IHttpRequestFeature>()?.RawTarget ?? (context.Request.Path + context.Request.QueryString).ToString();
            CogRequestVerification verification = CogRequestSigner.Verify(context.Request.Method, target,
                name => context.Request.Headers.TryGetValue(name, out Microsoft.Extensions.Primitives.StringValues values) ? values.ToString() : null,
                body, DateTimeOffset.UtcNow, TimeSpan.FromSeconds(Options.MaxRequestSkewSeconds), _replay);
            context.Items[nameof(CogRequestVerification)] = verification;
            return verification;
        }
    }
}
