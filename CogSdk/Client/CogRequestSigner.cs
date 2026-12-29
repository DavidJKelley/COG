// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Net.Http.Headers;
using System.Security.Cryptography;
using CogSdk.Crypto;

namespace CogSdk.Client
{
    /// <summary>
    /// Signs and checks HTTP requests with a COG key, so a server can tell which COG account is calling it.
    /// The signature covers "COG-REQ/1", the method, the path and query exactly as sent, the timestamp, a one-time nonce and
    /// the SHA-256 of the body, so a request cannot be changed, moved to another path or replayed.
    /// </summary>
    public static class CogRequestSigner
    {
        /// <summary>Default most a request's timestamp may differ from the server's clock.</summary>
        public static readonly TimeSpan DefaultMaxClockSkew = TimeSpan.FromMinutes(5);

        /// <summary>The text that is signed.</summary>
        public static String SigningText(String method, String pathAndQuery, Int64 timestampMs, String nonce, String contentHash)
        {
            return "COG-REQ/1\n" + (method ?? String.Empty).ToUpperInvariant() + "\n" + pathAndQuery + "\n" + timestampMs + "\n" + nonce + "\n" + contentHash;
        }

        /// <summary>Adds the COG headers to a request (call after its content is set).</summary>
        public static async Task SignAsync(HttpRequestMessage request, CogKeyPair key, DateTimeOffset? now = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            ArgumentNullException.ThrowIfNull(key);
            if (request.RequestUri == null || !request.RequestUri.IsAbsoluteUri)
            {
                throw new ArgumentException("The request needs an absolute URI to be signed.", nameof(request));
            }
            Byte[] body = request.Content == null ? Array.Empty<Byte>() : await request.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
            String contentHash = CogHash.Sha256Hex(body);
            Int64 timestamp = (now ?? DateTimeOffset.UtcNow).ToUnixTimeMilliseconds();
            String nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
            String text = SigningText(request.Method.Method, request.RequestUri.PathAndQuery, timestamp, nonce, contentHash);

            HttpRequestHeaders headers = request.Headers;
            foreach (String name in new[] { CogRequestHeaders.Address, CogRequestHeaders.PublicKey, CogRequestHeaders.Timestamp, CogRequestHeaders.Nonce, CogRequestHeaders.ContentHash, CogRequestHeaders.Signature })
            {
                headers.Remove(name);
            }
            headers.Add(CogRequestHeaders.Address, key.Address);
            headers.Add(CogRequestHeaders.PublicKey, key.PublicKey);
            headers.Add(CogRequestHeaders.Timestamp, timestamp.ToString(System.Globalization.CultureInfo.InvariantCulture));
            headers.Add(CogRequestHeaders.Nonce, nonce);
            headers.Add(CogRequestHeaders.ContentHash, contentHash);
            headers.Add(CogRequestHeaders.Signature, key.Sign(text));
        }

        /// <summary>
        /// Checks a signed request. getHeader reads a header (null when missing); pathAndQuery is the raw request target;
        /// body is the request body. A replay guard, when given, refuses a nonce seen before.
        /// </summary>
        public static CogRequestVerification Verify(String method, String pathAndQuery, Func<String, String?> getHeader, ReadOnlySpan<Byte> body,
            DateTimeOffset now, TimeSpan? maxClockSkew = null, CogReplayGuard? replayGuard = null)
        {
            ArgumentNullException.ThrowIfNull(getHeader);
            String? address = getHeader(CogRequestHeaders.Address);
            String? signature = getHeader(CogRequestHeaders.Signature);
            if (String.IsNullOrWhiteSpace(address) && String.IsNullOrWhiteSpace(signature))
            {
                return CogRequestVerification.Unsigned;
            }
            String? publicKey = getHeader(CogRequestHeaders.PublicKey);
            String? timestampText = getHeader(CogRequestHeaders.Timestamp);
            String? nonce = getHeader(CogRequestHeaders.Nonce);
            String? contentHash = getHeader(CogRequestHeaders.ContentHash);
            if (String.IsNullOrWhiteSpace(address) || String.IsNullOrWhiteSpace(publicKey) || String.IsNullOrWhiteSpace(timestampText)
                || String.IsNullOrWhiteSpace(nonce) || String.IsNullOrWhiteSpace(contentHash) || String.IsNullOrWhiteSpace(signature))
            {
                return CogRequestVerification.Fail("A COG header is missing.");
            }
            if (!Int64.TryParse(timestampText, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out Int64 timestamp))
            {
                return CogRequestVerification.Fail("The COG timestamp is not a number.");
            }
            TimeSpan skew = maxClockSkew ?? DefaultMaxClockSkew;
            if (Math.Abs(now.ToUnixTimeMilliseconds() - timestamp) > skew.TotalMilliseconds)
            {
                return CogRequestVerification.Fail("The request's timestamp is too far from the server's clock.");
            }
            if (!CogAddress.Matches(address, publicKey))
            {
                return CogRequestVerification.Fail("The public key does not match the address.");
            }
            if (!String.Equals(CogHash.Sha256Hex(body), contentHash, StringComparison.OrdinalIgnoreCase))
            {
                return CogRequestVerification.Fail("The body does not match its hash.");
            }
            String text = SigningText(method, pathAndQuery, timestamp, nonce, contentHash.ToLowerInvariant());
            if (!CogKeyPair.Verify(publicKey, text, signature))
            {
                return CogRequestVerification.Fail("The request signature is not valid.");
            }
            if (replayGuard != null && !replayGuard.TryUse(address, nonce, now))
            {
                return CogRequestVerification.Fail("The request was already used (replay).");
            }
            return new CogRequestVerification { Signed = true, Valid = true, Address = address, PublicKey = publicKey };
        }
    }
}
