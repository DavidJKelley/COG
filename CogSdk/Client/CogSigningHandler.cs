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

using CogSdk.Crypto;

namespace CogSdk.Client
{
    /// <summary>
    /// A DelegatingHandler that signs every request with a COG key. Put it in an HttpClient to call any API protected by
    /// COG (UseCogAccess), for example: new HttpClient(new CogSigningHandler(key) { InnerHandler = new HttpClientHandler() }).
    /// </summary>
    public sealed class CogSigningHandler : DelegatingHandler
    {
        private readonly CogKeyPair _key;

        /// <summary>Creates the handler for the key.</summary>
        public CogSigningHandler(CogKeyPair key)
        {
            _key = key ?? throw new ArgumentNullException(nameof(key));
        }

        /// <summary>Signs the request, then sends it on.</summary>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await CogRequestSigner.SignAsync(request, _key, cancellationToken: cancellationToken).ConfigureAwait(false);
            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
    }
}
