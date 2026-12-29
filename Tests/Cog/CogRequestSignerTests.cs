// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Text;
using CogSdk.Client;
using CogSdk.Crypto;

namespace CogTests
{
    /// <summary>
    /// Signed HTTP requests (X-Cog-* headers): a signed request verifies as its address, unsigned ones are told apart from
    /// broken ones, and a changed body, path, method, old timestamp, foreign public key or replayed nonce are refused.
    /// </summary>
    public sealed class CogRequestSignerTests : TestBase
    {
        /// <summary>Runs the request signing checks.</summary>
        protected override void Execute()
        {
            using CogKeyPair key = CogKeyPair.Create("caller");
            DateTimeOffset now = DateTimeOffset.UtcNow;
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "http://server:8080/api/forecast?city=Oslo%20N")
            {
                Content = new StringContent("{\"days\":3}", Encoding.UTF8, "application/json")
            };
            CogRequestSigner.SignAsync(request, key, now).GetAwaiter().GetResult();
            Byte[] body = Encoding.UTF8.GetBytes("{\"days\":3}");
            Func<String, String?> headers = name => request.Headers.TryGetValues(name, out IEnumerable<String>? values) ? values.First() : null;

            CheckEqual(key.Address, headers(CogRequestHeaders.Address), "X-Cog-Address is the key's address");
            CogRequestVerification ok = CogRequestSigner.Verify("POST", "/api/forecast?city=Oslo%20N", headers, body, now);
            Check(ok.Signed && ok.Valid, "The signed request verifies" + (ok.Error.Length > 0 ? ": " + ok.Error : ""));
            CheckEqual(key.Address, ok.Address, "...as the caller's address");

            Check(!CogRequestSigner.Verify("POST", "/api/forecast?city=Oslo%20N", headers, Encoding.UTF8.GetBytes("{\"days\":30}"), now).Valid, "A changed body is refused");
            Check(!CogRequestSigner.Verify("POST", "/api/forecast?city=Bergen", headers, body, now).Valid, "A changed query is refused");
            Check(!CogRequestSigner.Verify("DELETE", "/api/forecast?city=Oslo%20N", headers, body, now).Valid, "A changed method is refused");
            CogRequestVerification late = CogRequestSigner.Verify("POST", "/api/forecast?city=Oslo%20N", headers, body, now.AddMinutes(10));
            Check(!late.Valid && late.Error.Contains("clock"), "A request older than the allowed clock skew is refused");

            using CogKeyPair other = CogKeyPair.Create();
            Func<String, String?> swapped = name => name == CogRequestHeaders.PublicKey ? other.PublicKey : headers(name);
            Check(CogRequestSigner.Verify("POST", "/api/forecast?city=Oslo%20N", swapped, body, now).Error.Contains("does not match"), "A public key that is not the address's is refused");

            CogRequestVerification unsigned = CogRequestSigner.Verify("GET", "/", _ => null, ReadOnlySpan<Byte>.Empty, now);
            Check(!unsigned.Signed && !unsigned.Valid, "No headers: unsigned (not an error)");
            Func<String, String?> partial = name => name == CogRequestHeaders.Address ? key.Address : null;
            Check(CogRequestSigner.Verify("GET", "/", partial, ReadOnlySpan<Byte>.Empty, now).Error.Contains("missing"), "Some headers only: a header is missing");

            CogReplayGuard guard = new CogReplayGuard(TimeSpan.FromMinutes(10));
            Check(CogRequestSigner.Verify("POST", "/api/forecast?city=Oslo%20N", headers, body, now, replayGuard: guard).Valid, "First use with a replay guard: accepted");
            CogRequestVerification replay = CogRequestSigner.Verify("POST", "/api/forecast?city=Oslo%20N", headers, body, now, replayGuard: guard);
            Check(!replay.Valid && replay.Error.Contains("replay"), "The same request again: refused as a replay");

            using HttpRequestMessage relative = new HttpRequestMessage(HttpMethod.Get, "/relative");
            CheckThrows<ArgumentException>(() => CogRequestSigner.SignAsync(relative, key).GetAwaiter().GetResult(), "A relative URI cannot be signed");
        }
    }
}
