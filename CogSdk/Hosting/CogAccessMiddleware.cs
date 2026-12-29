// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Collections.Concurrent;
using CogSdk.Client;
using CogSdk.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;

namespace CogSdk.Hosting
{
    /// <summary>
    /// Protects an API with COG: every request must be signed with a COG key (CogSigningHandler, CogClient.CallResourceAsync,
    /// CogExplorer), and the signer must hold the endpoint's permission on this API's resource on
    /// the chain. Answers 401 for unsigned or badly signed requests and 403 when COG says no. The caller is put in
    /// HttpContext.Items (CogCaller.From(context)). Register with services.AddCogAccess(...) and app.UseCogAccess().
    /// </summary>
    public sealed class CogAccessMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly CogAccessOptions _options;
        private readonly CogClient _cog;
        private readonly CogReplayGuard _replay;
        private readonly ILogger<CogAccessMiddleware> _logger;
        private readonly ConcurrentDictionary<String, (CogAccessDecision Decision, DateTimeOffset Until)> _cache = new ConcurrentDictionary<String, (CogAccessDecision, DateTimeOffset)>(StringComparer.Ordinal);

        /// <summary>Creates the middleware.</summary>
        public CogAccessMiddleware(RequestDelegate next, CogAccessOptions options, CogAccessClient client, ILogger<CogAccessMiddleware> logger)
        {
            _next = next ?? throw new ArgumentNullException(nameof(next));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _cog = client?.Client ?? throw new ArgumentNullException(nameof(client));
            _logger = logger;
            _replay = new CogReplayGuard(TimeSpan.FromSeconds(Math.Max(60, _options.MaxClockSkewSeconds) * 2));
            if (String.IsNullOrWhiteSpace(_options.ResourceId))
            {
                throw new InvalidOperationException("CogAccess:ResourceId must name this API's resource on COG.");
            }
        }

        /// <summary>Checks the request, then calls the rest of the pipeline.</summary>
        public async Task InvokeAsync(HttpContext context)
        {
            String path = context.Request.Path.Value ?? "/";
            String permission = context.GetEndpoint()?.Metadata.GetMetadata<CogPermissionAttribute>()?.Permission ?? _options.Permission;
            if (String.Equals(permission, "none", StringComparison.OrdinalIgnoreCase)
                || _options.AnonymousPaths.Any(prefix => !String.IsNullOrEmpty(prefix) && path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            {
                await _next(context).ConfigureAwait(false);
                return;
            }

            // 1. Who is calling: check the signature over the request as it arrived.
            Byte[] body = await ReadBodyAsync(context).ConfigureAwait(false);
            String target = context.Features.Get<IHttpRequestFeature>()?.RawTarget ?? (context.Request.PathBase + context.Request.Path + context.Request.QueryString).ToString();
            CogRequestVerification verification = CogRequestSigner.Verify(context.Request.Method, target,
                name => context.Request.Headers.TryGetValue(name, out Microsoft.Extensions.Primitives.StringValues values) ? values.ToString() : null,
                body, DateTimeOffset.UtcNow, TimeSpan.FromSeconds(_options.MaxClockSkewSeconds), _replay);
            if (!verification.Valid)
            {
                await DenyAsync(context, StatusCodes.Status401Unauthorized, verification.Error).ConfigureAwait(false);
                return;
            }

            // 2. May they: ask the chain (cached briefly).
            CogAccessDecision decision;
            try
            {
                decision = await DecideAsync(verification.Address, permission, context.RequestAborted).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is HttpRequestException || exception is CogApiException || exception is TaskCanceledException)
            {
                _logger.LogWarning("COG access check failed for {Address}: {Error}", verification.Address, exception.Message);
                await DenyAsync(context, StatusCodes.Status503ServiceUnavailable, "COG could not be asked: " + exception.Message).ConfigureAwait(false);
                return;
            }
            if (!decision.Allowed)
            {
                await DenyAsync(context, StatusCodes.Status403Forbidden, $"COG: {verification.Address} may not {permission} {_options.ResourceId} ({decision.Reason}).").ConfigureAwait(false);
                return;
            }

            context.Items[CogCaller.ItemKey] = new CogCaller { Address = verification.Address, Permission = permission, GrantId = decision.GrantId, Reason = decision.Reason };
            await _next(context).ConfigureAwait(false);
        }

        /// <summary>The chain's answer, from the cache when fresh.</summary>
        private async Task<CogAccessDecision> DecideAsync(String address, String permission, CancellationToken cancellationToken)
        {
            String key = address + "|" + permission;
            DateTimeOffset now = DateTimeOffset.UtcNow;
            if (_options.CacheSeconds > 0 && _cache.TryGetValue(key, out (CogAccessDecision Decision, DateTimeOffset Until) cached) && cached.Until > now)
            {
                return cached.Decision;
            }
            CogAccessDecision decision = await _cog.CheckAccessAsync(_options.ResourceId, address, permission, cancellationToken).ConfigureAwait(false);
            if (_options.CacheSeconds > 0)
            {
                _cache[key] = (decision, now.AddSeconds(_options.CacheSeconds));
            }
            return decision;
        }

        /// <summary>Reads the body (keeping it readable for the endpoint).</summary>
        private async Task<Byte[]> ReadBodyAsync(HttpContext context)
        {
            if (context.Request.ContentLength == 0 || (context.Request.ContentLength == null && !context.Request.Headers.ContainsKey("Transfer-Encoding")))
            {
                return Array.Empty<Byte>();
            }
            context.Request.EnableBuffering(bufferThreshold: 64 * 1024, bufferLimit: _options.MaxBodyBytes);
            using MemoryStream copy = new MemoryStream();
            await context.Request.Body.CopyToAsync(copy, context.RequestAborted).ConfigureAwait(false);
            context.Request.Body.Position = 0;
            return copy.ToArray();
        }

        /// <summary>Answers with a status and a JSON error.</summary>
        private static Task DenyAsync(HttpContext context, Int32 status, String error)
        {
            context.Response.StatusCode = status;
            return context.Response.WriteAsJsonAsync(new { error });
        }
    }
}
