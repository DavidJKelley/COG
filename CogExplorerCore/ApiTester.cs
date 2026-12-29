// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Diagnostics;
using System.Text;
using CogSdk.Client;
using CogSdk.Crypto;
using CogSdk.Models;

namespace CogExplorerCore
{
    /// <summary>
    /// CogExplorer's API tester: sends a request to a COG resource's API (found on the chain), to the COG node, or to any
    /// URL, signed with the open wallet key when asked, and shows what came back. Resources protected by the SDK's
    /// UseCogAccess check the signature against the caller's grants, so this is how a wallet holder tries an API.
    /// </summary>
    public sealed class ApiTester
    {
        /// <summary>The largest body shown (characters).</summary>
        public const Int32 MaxBodyLength = 200_000;

        private readonly CogExplorerSession _session;
        private readonly HttpMessageHandler? _handler;

        /// <summary>Creates the tester for the session; a handler can be given for tests.</summary>
        public ApiTester(CogExplorerSession session, HttpMessageHandler? handler = null)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _handler = handler;
        }

        /// <summary>The URL the request goes to. Throws InvalidOperationException when it cannot be worked out.</summary>
        public async Task<Uri> ResolveAsync(ApiTestRequest request, CancellationToken cancellationToken = default)
        {
            String path = (request.Path ?? String.Empty).Trim();
            switch ((request.Target ?? "resource").ToLowerInvariant())
            {
                case "url":
                    return Uri.TryCreate(path, UriKind.Absolute, out Uri? url) && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
                        ? url
                        : throw new InvalidOperationException("Type a full http:// or https:// address.");
                case "node":
                    return new Uri(EnsureSlash(new Uri(_session.Options.CogApiUrl)), path.TrimStart('/'));
                default:
                    String resourceId = (request.ResourceId ?? String.Empty).Trim();
                    if (resourceId.Length == 0)
                    {
                        throw new InvalidOperationException("Choose the resource whose API to call.");
                    }
                    CogResource resource = await _session.Client.GetResourceAsync(resourceId, cancellationToken).ConfigureAwait(false)
                        ?? throw new InvalidOperationException("COG has no resource " + resourceId + " (or it is private to others).");
                    if (!Uri.TryCreate(resource.Endpoint, UriKind.Absolute, out Uri? endpoint) || (endpoint.Scheme != Uri.UriSchemeHttp && endpoint.Scheme != Uri.UriSchemeHttps))
                    {
                        throw new InvalidOperationException($"{resourceId} has no HTTP endpoint on the chain (\"{resource.Endpoint}\").");
                    }
                    return new Uri(EnsureSlash(endpoint), path.TrimStart('/'));
            }
        }

        /// <summary>Sends the request. Never throws for HTTP or network failures: they come back in the result.</summary>
        public async Task<ApiTestResult> SendAsync(ApiTestRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            Uri url = await ResolveAsync(request, cancellationToken).ConfigureAwait(false);
            HttpMethod method = new HttpMethod(String.IsNullOrWhiteSpace(request.Method) ? "GET" : request.Method.Trim().ToUpperInvariant());
            using HttpRequestMessage message = new HttpRequestMessage(method, url);
            if (!String.IsNullOrWhiteSpace(request.Body) && method != HttpMethod.Get && method != HttpMethod.Head)
            {
                message.Content = new StringContent(request.Body, Encoding.UTF8, "application/json");
            }
            foreach (String line in (request.Headers ?? String.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                Int32 colon = line.IndexOf(':');
                if (colon <= 0)
                {
                    throw new FormatException($"\"{line}\" is not a header (use Name: value).");
                }
                String name = line[..colon].Trim();
                String value = line[(colon + 1)..].Trim();
                if (!message.Headers.TryAddWithoutValidation(name, value))
                {
                    message.Content ??= new ByteArrayContent(Array.Empty<Byte>());
                    message.Content.Headers.Remove(name);
                    message.Content.Headers.TryAddWithoutValidation(name, value);
                }
            }
            ApiTestResult result = new ApiTestResult { Url = url.ToString() };
            CogKeyPair? key = request.Sign ? _session.Key : null;
            if (key != null)
            {
                await CogRequestSigner.SignAsync(message, key, cancellationToken: cancellationToken).ConfigureAwait(false);
                result.SignedBy = key.Address;
            }
            using HttpClient http = _handler == null ? new HttpClient() : new HttpClient(_handler, disposeHandler: false);
            http.Timeout = TimeSpan.FromSeconds(Math.Max(1, _session.Options.TimeoutSeconds));
            Stopwatch watch = Stopwatch.StartNew();
            try
            {
                using HttpResponseMessage response = await http.SendAsync(message, cancellationToken).ConfigureAwait(false);
                String body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                watch.Stop();
                result.StatusCode = (Int32)response.StatusCode;
                result.Status = $"{(Int32)response.StatusCode} {response.ReasonPhrase}".Trim();
                result.Headers = String.Join("\n", response.Headers.Concat(response.Content.Headers).Select(header => header.Key + ": " + String.Join(", ", header.Value)));
                Boolean json = response.Content.Headers.ContentType?.MediaType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true;
                result.Body = Clip(json ? ExplorerFormat.Pretty(body) : body);
            }
            catch (Exception exception) when (exception is HttpRequestException || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                watch.Stop();
                result.Status = exception is TaskCanceledException ? "No answer within " + http.Timeout.TotalSeconds + " seconds" : "Failed: " + exception.Message;
            }
            result.Elapsed = watch.Elapsed;
            return result;
        }

        /// <summary>The body cut to MaxBodyLength.</summary>
        private static String Clip(String body)
        {
            return body.Length <= MaxBodyLength ? body : body[..MaxBodyLength] + $"\n… ({body.Length - MaxBodyLength:N0} more characters)";
        }

        /// <summary>The URI with a trailing slash, so relative paths add to it.</summary>
        private static Uri EnsureSlash(Uri uri)
        {
            return uri.AbsoluteUri.EndsWith('/') ? uri : new Uri(uri.AbsoluteUri + "/");
        }
    }
}
