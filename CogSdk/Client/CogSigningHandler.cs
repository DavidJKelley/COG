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
