// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Net;
using System.Net.Http.Json;
using System.Text;
using CogSdk.Crypto;
using CogSdk.Models;
using CogSdk.Payloads;
using CogSdk.Transactions;

namespace CogSdk.Client
{
    /// <summary>
    /// Typed client for a COG node (CogApi). With a key, every request is signed (so the node knows the caller) and the
    /// high-level calls (RegisterSelfAsync, RegisterResourceAsync, GrantAsync, LeaseAsync...) build, sign and submit
    /// transactions, using the right nonce and, by default, waiting until the transaction is in a block. Without a key it
    /// can read public data only. Example:
    /// <code>
    /// using CogKeyPair key = CogKeyPair.Load("server.cogkey");
    /// using CogClient cog = new CogClient(new Uri("http://localhost:5192/"), key);
    /// await cog.RegisterSelfAsync("web-01", CogAccountKinds.Server);
    /// await cog.RegisterResourceAsync(new ResourceRegistration { ResourceId = "server:web-01", Kind = "server", Capacity = { ["cores"] = 16 } });
    /// CogAccessDecision access = await cog.CheckAccessAsync("server:web-01", someAddress, CogPermissions.Use);
    /// </code>
    /// </summary>
    public sealed class CogClient : IDisposable
    {
        #region Fields and construction

        private readonly HttpClient _http;
        private readonly Boolean _ownsHttp;
        private readonly CogKeyPair? _key;
        private readonly CogTransactionBuilder? _builder;
        private readonly SemaphoreSlim _submitLock = new SemaphoreSlim(1, 1);
        private Int64 _lastNonce;

        /// <summary>Creates a client for the node at baseUrl, signing with the key when one is given.</summary>
        public CogClient(Uri baseUrl, CogKeyPair? key = null, TimeSpan? timeout = null)
            : this(new HttpClient { BaseAddress = EnsureSlash(baseUrl), Timeout = timeout ?? TimeSpan.FromSeconds(30) }, key, ownsHttp: true)
        {
        }

        /// <summary>Creates a client on an HttpClient whose BaseAddress is the node (it is not disposed with the client unless ownsHttp).</summary>
        public CogClient(HttpClient http, CogKeyPair? key = null, Boolean ownsHttp = false)
        {
            _http = http ?? throw new ArgumentNullException(nameof(http));
            if (_http.BaseAddress == null)
            {
                throw new ArgumentException("The HttpClient needs a BaseAddress (the COG node).", nameof(http));
            }
            _http.BaseAddress = EnsureSlash(_http.BaseAddress);
            _ownsHttp = ownsHttp;
            _key = key;
            _builder = key != null && key.HasPrivateKey ? new CogTransactionBuilder(key) : null;
        }

        /// <summary>The node's address.</summary>
        public Uri BaseUrl => _http.BaseAddress!;

        /// <summary>The caller's address, or empty without a key.</summary>
        public String Address => _key?.Address ?? String.Empty;

        /// <summary>The key, when there is one.</summary>
        public CogKeyPair? Key => _key;

        /// <summary>Whether the high-level calls wait until their transaction is in a block. Default true.</summary>
        public Boolean WaitForConfirmation { get; set; } = true;

        /// <summary>How long to wait for a block. Default 60 seconds.</summary>
        public TimeSpan ConfirmationTimeout { get; set; } = TimeSpan.FromSeconds(60);

        /// <summary>The transaction builder (needs a key with its private key).</summary>
        public CogTransactionBuilder Builder => _builder ?? throw new InvalidOperationException("This COG client has no private key, so it cannot sign transactions.");

        #endregion

        #region Chain and blocks

        /// <summary>The node's view of the chain.</summary>
        public Task<CogChainStatus> GetStatusAsync(CancellationToken cancellationToken = default)
        {
            return GetAsync<CogChainStatus>("api/cog/status", cancellationToken);
        }

        /// <summary>Blocks from an index on (at most limit).</summary>
        public Task<List<CogBlock>> GetBlocksAsync(Int64 from = 0, Int32 limit = 50, CancellationToken cancellationToken = default)
        {
            return GetAsync<List<CogBlock>>($"api/cog/blocks?from={from}&limit={limit}", cancellationToken);
        }

        /// <summary>The newest blocks, newest first.</summary>
        public Task<List<CogBlock>> GetLatestBlocksAsync(Int32 limit = 20, CancellationToken cancellationToken = default)
        {
            return GetAsync<List<CogBlock>>($"api/cog/blocks/latest?limit={limit}", cancellationToken);
        }

        /// <summary>A block by index or hash, or null.</summary>
        public Task<CogBlock?> GetBlockAsync(String indexOrHash, CancellationToken cancellationToken = default)
        {
            return GetOrNullAsync<CogBlock>("api/cog/blocks/" + Uri.EscapeDataString(indexOrHash), cancellationToken);
        }

        /// <summary>The validators.</summary>
        public Task<List<CogValidatorInfo>> GetValidatorsAsync(CancellationToken cancellationToken = default)
        {
            return GetAsync<List<CogValidatorInfo>>("api/cog/validators", cancellationToken);
        }

        /// <summary>Has the node check its whole chain.</summary>
        public Task<CogChainVerification> VerifyChainAsync(CancellationToken cancellationToken = default)
        {
            return GetAsync<CogChainVerification>("api/cog/verify", cancellationToken);
        }

        #endregion

        #region Transactions

        /// <summary>Sends a signed transaction to the node. Rejections come back as Accepted = false with the error.</summary>
        public async Task<CogSubmitResult> SubmitAsync(CogTransaction transaction, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "api/cog/transactions")
            {
                Content = new StringContent(CogJson.Serialize(transaction), Encoding.UTF8, "application/json")
            };
            using HttpResponseMessage response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
            String body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.BadRequest || response.IsSuccessStatusCode)
            {
                try
                {
                    return CogJson.Deserialize<CogSubmitResult>(body);
                }
                catch (InvalidDataException) when (!response.IsSuccessStatusCode)
                {
                    // Not a submit result: fall through to the error below.
                }
            }
            throw Error(response, body);
        }

        /// <summary>A transaction (pending or confirmed), or null.</summary>
        public Task<CogTransactionInfo?> GetTransactionAsync(String transactionId, CancellationToken cancellationToken = default)
        {
            return GetOrNullAsync<CogTransactionInfo>("api/cog/transactions/" + Uri.EscapeDataString(transactionId), cancellationToken);
        }

        /// <summary>Confirmed transactions, newest first, of an address (sent by it) and/or a type.</summary>
        public Task<List<CogTransactionInfo>> GetTransactionsAsync(String? address = null, String? type = null, Int32 limit = 50, CancellationToken cancellationToken = default)
        {
            return GetAsync<List<CogTransactionInfo>>($"api/cog/transactions?address={Escape(address)}&type={Escape(type)}&limit={limit}", cancellationToken);
        }

        /// <summary>Transactions waiting for the next block.</summary>
        public Task<List<CogTransaction>> GetPendingAsync(CancellationToken cancellationToken = default)
        {
            return GetAsync<List<CogTransaction>>("api/cog/pending", cancellationToken);
        }

        /// <summary>Waits until the transaction is in a block; throws TimeoutException after ConfirmationTimeout.</summary>
        public async Task<CogTransactionInfo> WaitForConfirmationAsync(String transactionId, CancellationToken cancellationToken = default)
        {
            DateTimeOffset until = DateTimeOffset.UtcNow + ConfirmationTimeout;
            TimeSpan delay = TimeSpan.FromMilliseconds(200);
            while (true)
            {
                CogTransactionInfo? info = await GetTransactionAsync(transactionId, cancellationToken).ConfigureAwait(false);
                if (info != null && info.Status == "confirmed")
                {
                    return info;
                }
                if (DateTimeOffset.UtcNow > until)
                {
                    throw new TimeoutException($"Transaction {transactionId} was not confirmed within {ConfirmationTimeout.TotalSeconds:0} seconds" + (info == null ? " (the node no longer knows it)." : "."));
                }
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
                delay = TimeSpan.FromMilliseconds(Math.Min(delay.TotalMilliseconds * 1.5, 2000));
            }
        }

        /// <summary>
        /// Builds a transaction with the next nonce, signs, submits and (when WaitForConfirmation) waits for its block.
        /// Throws CogApiException when the node rejects it.
        /// </summary>
        public async Task<CogSubmitResult> SendAsync(Func<CogTransactionBuilder, Int64, CogTransaction> build, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(build);
            CogTransactionBuilder builder = Builder;
            CogSubmitResult result;
            await _submitLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                CogNonceInfo nonce = await GetNonceAsync(builder.Address, cancellationToken).ConfigureAwait(false);
                Int64 next = Math.Max(nonce.Next, _lastNonce + 1);
                CogTransaction transaction = build(builder, next);
                result = await SubmitAsync(transaction, cancellationToken).ConfigureAwait(false);
                if (!result.Accepted)
                {
                    throw new CogApiException(HttpStatusCode.BadRequest, "COG rejected the " + transaction.Type + " transaction: " + result.Error);
                }
                _lastNonce = next;
            }
            finally
            {
                _submitLock.Release();
            }
            if (WaitForConfirmation && result.Status != "confirmed")
            {
                CogTransactionInfo info = await WaitForConfirmationAsync(result.TransactionId, cancellationToken).ConfigureAwait(false);
                result.Status = "confirmed";
                result.Block = info.Block;
            }
            return result;
        }

        #endregion

        #region Accounts

        /// <summary>Accounts, optionally of one kind.</summary>
        public Task<List<CogAccount>> GetAccountsAsync(String? kind = null, Int32 limit = 200, CancellationToken cancellationToken = default)
        {
            return GetAsync<List<CogAccount>>($"api/cog/accounts?kind={Escape(kind)}&limit={limit}", cancellationToken);
        }

        /// <summary>An account, or null when it is not registered.</summary>
        public Task<CogAccount?> GetAccountAsync(String address, CancellationToken cancellationToken = default)
        {
            return GetOrNullAsync<CogAccount>("api/cog/accounts/" + Uri.EscapeDataString(address), cancellationToken);
        }

        /// <summary>An account's nonces (works for unregistered addresses too: next is 1).</summary>
        public Task<CogNonceInfo> GetNonceAsync(String address, CancellationToken cancellationToken = default)
        {
            return GetAsync<CogNonceInfo>("api/cog/accounts/" + Uri.EscapeDataString(address) + "/nonce", cancellationToken);
        }

        /// <summary>The grants an account holds (the caller must be that account, an admin or a validator).</summary>
        public Task<List<CogGrant>> GetAccountGrantsAsync(String address, CancellationToken cancellationToken = default)
        {
            return GetAsync<List<CogGrant>>("api/cog/accounts/" + Uri.EscapeDataString(address) + "/grants", cancellationToken);
        }

        /// <summary>The leases an account holds (the caller must be that account, an admin or a validator).</summary>
        public Task<List<CogLease>> GetAccountLeasesAsync(String address, CancellationToken cancellationToken = default)
        {
            return GetAsync<List<CogLease>>("api/cog/accounts/" + Uri.EscapeDataString(address) + "/leases", cancellationToken);
        }

        /// <summary>Registers this key's account, unless it is registered already (then returns null).</summary>
        public async Task<CogSubmitResult?> RegisterSelfAsync(String name, String kind = CogAccountKinds.Software, String description = "", Dictionary<String, String>? metadata = null, CancellationToken cancellationToken = default)
        {
            if (await GetAccountAsync(Builder.Address, cancellationToken).ConfigureAwait(false) != null)
            {
                return null;
            }
            return await SendAsync((builder, nonce) => builder.RegisterSelf(nonce, name, kind, description, metadata), cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Registers another account (from a validator or an admin, or anyone when registration is open).</summary>
        public Task<CogSubmitResult> RegisterAccountAsync(AccountRegistration registration, CancellationToken cancellationToken = default)
        {
            return SendAsync((builder, nonce) => builder.RegisterAccount(nonce, registration), cancellationToken);
        }

        /// <summary>Changes an account.</summary>
        public Task<CogSubmitResult> UpdateAccountAsync(AccountUpdate update, CancellationToken cancellationToken = default)
        {
            return SendAsync((builder, nonce) => builder.UpdateAccount(nonce, update), cancellationToken);
        }

        #endregion

        #region Resources

        /// <summary>Resources matching the query (private ones only when the caller may read them).</summary>
        public Task<List<CogResource>> GetResourcesAsync(CogResourceQuery? query = null, CancellationToken cancellationToken = default)
        {
            CogResourceQuery q = query ?? new CogResourceQuery();
            return GetAsync<List<CogResource>>($"api/cog/resources?kind={Escape(q.Kind)}&owner={Escape(q.Owner)}&tag={Escape(q.Tag)}&status={Escape(q.Status)}&q={Escape(q.Text)}&includeRetired={(q.IncludeRetired ? "true" : "false")}&limit={q.Limit}", cancellationToken);
        }

        /// <summary>A resource, or null.</summary>
        public Task<CogResource?> GetResourceAsync(String resourceId, CancellationToken cancellationToken = default)
        {
            return GetOrNullAsync<CogResource>("api/cog/resources/" + Uri.EscapeDataString(resourceId), cancellationToken);
        }

        /// <summary>The grants on a resource (owner, managers, admins).</summary>
        public Task<List<CogGrant>> GetResourceGrantsAsync(String resourceId, CancellationToken cancellationToken = default)
        {
            return GetAsync<List<CogGrant>>("api/cog/resources/" + Uri.EscapeDataString(resourceId) + "/grants", cancellationToken);
        }

        /// <summary>The leases on a resource (owner, managers, admins).</summary>
        public Task<List<CogLease>> GetResourceLeasesAsync(String resourceId, Boolean activeOnly = true, CancellationToken cancellationToken = default)
        {
            return GetAsync<List<CogLease>>("api/cog/resources/" + Uri.EscapeDataString(resourceId) + "/leases?active=" + (activeOnly ? "true" : "false"), cancellationToken);
        }

        /// <summary>The usage reported for a resource, newest first.</summary>
        public Task<List<CogUsageRecord>> GetResourceUsageAsync(String resourceId, Int32 limit = 50, CancellationToken cancellationToken = default)
        {
            return GetAsync<List<CogUsageRecord>>("api/cog/resources/" + Uri.EscapeDataString(resourceId) + "/usage?limit=" + limit, cancellationToken);
        }

        /// <summary>Records a resource owned by this key's account.</summary>
        public Task<CogSubmitResult> RegisterResourceAsync(ResourceRegistration registration, CancellationToken cancellationToken = default)
        {
            return SendAsync((builder, nonce) => builder.RegisterResource(nonce, registration), cancellationToken);
        }

        /// <summary>Changes a resource.</summary>
        public Task<CogSubmitResult> UpdateResourceAsync(ResourceUpdate update, CancellationToken cancellationToken = default)
        {
            return SendAsync((builder, nonce) => builder.UpdateResource(nonce, update), cancellationToken);
        }

        /// <summary>Sends a heartbeat for a resource.</summary>
        public Task<CogSubmitResult> HeartbeatAsync(String resourceId, String status = CogResourceStatuses.Online, Dictionary<String, Double>? usage = null, CancellationToken cancellationToken = default)
        {
            return SendAsync((builder, nonce) => builder.Heartbeat(nonce, resourceId, status, usage), cancellationToken);
        }

        /// <summary>Retires a resource.</summary>
        public Task<CogSubmitResult> RetireResourceAsync(String resourceId, String reason = "", CancellationToken cancellationToken = default)
        {
            return SendAsync((builder, nonce) => builder.RetireResource(nonce, resourceId, reason), cancellationToken);
        }

        #endregion

        #region Access

        /// <summary>
        /// Whether an account may do something with a resource now. The caller must be that account, the resource's owner or
        /// a manager of it, an admin or a validator (a resource API asks about its callers with its own key).
        /// </summary>
        public Task<CogAccessDecision> CheckAccessAsync(String resourceId, String address, String permission = CogPermissions.Use, CancellationToken cancellationToken = default)
        {
            return GetAsync<CogAccessDecision>($"api/cog/access?resource={Escape(resourceId)}&address={Escape(address)}&permission={Escape(permission)}", cancellationToken);
        }

        /// <summary>A grant, or null (the caller must be its grantor, grantee, a manager of the resource or an admin).</summary>
        public Task<CogGrant?> GetGrantAsync(String grantId, CancellationToken cancellationToken = default)
        {
            return GetOrNullAsync<CogGrant>("api/cog/grants/" + Uri.EscapeDataString(grantId), cancellationToken);
        }

        /// <summary>Gives an account permissions on a resource; returns the grant id with the result.</summary>
        public async Task<(CogSubmitResult Result, String GrantId)> GrantAsync(String resourceId, String grantee, IEnumerable<String> permissions, DateTimeOffset? expiresUtc = null,
            Dictionary<String, Double>? quota = null, String note = "", CancellationToken cancellationToken = default)
        {
            AccessGrant grant = new AccessGrant
            {
                GrantId = CogTransactionBuilder.NewId("grant"),
                ResourceId = resourceId,
                Grantee = grantee,
                Permissions = permissions.ToList(),
                ExpiresUtc = expiresUtc,
                Quota = quota ?? new Dictionary<String, Double>(),
                Note = note ?? String.Empty
            };
            CogSubmitResult result = await SendAsync((builder, nonce) => builder.Grant(nonce, grant), cancellationToken).ConfigureAwait(false);
            return (result, grant.GrantId);
        }

        /// <summary>Withdraws a grant.</summary>
        public Task<CogSubmitResult> RevokeAsync(String grantId, String reason = "", CancellationToken cancellationToken = default)
        {
            return SendAsync((builder, nonce) => builder.Revoke(nonce, grantId, reason), cancellationToken);
        }

        #endregion

        #region Leases and usage

        /// <summary>A lease, or null.</summary>
        public Task<CogLease?> GetLeaseAsync(String leaseId, CancellationToken cancellationToken = default)
        {
            return GetOrNullAsync<CogLease>("api/cog/leases/" + Uri.EscapeDataString(leaseId), cancellationToken);
        }

        /// <summary>Reserves capacity of a resource; returns the lease id with the result.</summary>
        public async Task<(CogSubmitResult Result, String LeaseId)> LeaseAsync(String resourceId, Dictionary<String, Double>? amounts, TimeSpan duration, String purpose = "", CancellationToken cancellationToken = default)
        {
            LeaseRequest lease = new LeaseRequest
            {
                LeaseId = CogTransactionBuilder.NewId("lease"),
                ResourceId = resourceId,
                Amounts = amounts ?? new Dictionary<String, Double>(),
                DurationSeconds = (Int64)duration.TotalSeconds,
                Purpose = purpose ?? String.Empty
            };
            CogSubmitResult result = await SendAsync((builder, nonce) => builder.OpenLease(nonce, lease), cancellationToken).ConfigureAwait(false);
            return (result, lease.LeaseId);
        }

        /// <summary>Gives a lease back.</summary>
        public Task<CogSubmitResult> ReleaseAsync(String leaseId, CancellationToken cancellationToken = default)
        {
            return SendAsync((builder, nonce) => builder.ReleaseLease(nonce, leaseId), cancellationToken);
        }

        /// <summary>Records usage of a resource.</summary>
        public Task<CogSubmitResult> ReportUsageAsync(UsageReport report, CancellationToken cancellationToken = default)
        {
            return SendAsync((builder, nonce) => builder.ReportUsage(nonce, report), cancellationToken);
        }

        #endregion

        #region Instances and licenses

        /// <summary>Registered instances, optionally of one product and in one status.</summary>
        public Task<List<CogInstance>> GetInstancesAsync(String? product = null, String? status = null, Int32 limit = 200, CancellationToken cancellationToken = default)
        {
            return GetAsync<List<CogInstance>>($"api/cog/instances?product={Escape(product)}&status={Escape(status)}&limit={limit}", cancellationToken);
        }

        /// <summary>A registered instance, or null.</summary>
        public Task<CogInstance?> GetInstanceAsync(String instanceId, CancellationToken cancellationToken = default)
        {
            return GetOrNullAsync<CogInstance>("api/cog/instances/" + Uri.EscapeDataString(instanceId), cancellationToken);
        }

        /// <summary>Registers a licensed instance (validators and admins).</summary>
        public Task<CogSubmitResult> RegisterInstanceAsync(InstanceRegistration registration, CancellationToken cancellationToken = default)
        {
            return SendAsync((builder, nonce) => builder.RegisterInstance(nonce, registration), cancellationToken);
        }

        /// <summary>Renews, suspends, resumes, renames or re-keys an instance (validators and admins).</summary>
        public Task<CogSubmitResult> UpdateInstanceAsync(InstanceUpdate update, CancellationToken cancellationToken = default)
        {
            return SendAsync((builder, nonce) => builder.UpdateInstance(nonce, update), cancellationToken);
        }

        /// <summary>Withdraws an instance's license for good (validators and admins).</summary>
        public Task<CogSubmitResult> RevokeInstanceAsync(String instanceId, String reason = "", CancellationToken cancellationToken = default)
        {
            return SendAsync((builder, nonce) => builder.RevokeInstance(nonce, instanceId, reason), cancellationToken);
        }

        /// <summary>
        /// Whether this client's key is a good license for the product now. Make the client with the license key
        /// (new CogClient(url, license.Key)): the request is signed with it, and the key itself is never sent.
        /// </summary>
        public Task<CogLicenseDecision> CheckLicenseAsync(String product = CogInstance.IcomProduct, CancellationToken cancellationToken = default)
        {
            if (_key == null || !_key.HasPrivateKey)
            {
                throw new InvalidOperationException("A license check is signed with the license key, and this COG client has no key.");
            }
            return GetAsync<CogLicenseDecision>("api/cog/license?product=" + Escape(product), cancellationToken);
        }

        #endregion

        #region Calling resources

        /// <summary>
        /// Calls a resource's own API: resolves its endpoint on the chain and sends a request signed with this client's key to
        /// endpoint + path. The resource checks the caller's grant itself (UseCogAccess). The caller disposes the response.
        /// </summary>
        public async Task<HttpResponseMessage> CallResourceAsync(String resourceId, HttpMethod method, String path, String? jsonBody = null, CancellationToken cancellationToken = default)
        {
            CogResource resource = await GetResourceAsync(resourceId, cancellationToken).ConfigureAwait(false)
                ?? throw new CogApiException(HttpStatusCode.NotFound, "COG resource not found: " + resourceId);
            if (!Uri.TryCreate(resource.Endpoint, UriKind.Absolute, out Uri? endpoint) || (endpoint.Scheme != Uri.UriSchemeHttp && endpoint.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException($"COG resource {resourceId} has no HTTP endpoint (\"{resource.Endpoint}\").");
            }
            Uri target = new Uri(EnsureSlash(endpoint), (path ?? String.Empty).TrimStart('/'));
            HttpRequestMessage request = new HttpRequestMessage(method, target);
            if (jsonBody != null && method != HttpMethod.Get)
            {
                request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
            }
            using (request)
            {
                return await SendAsync(request, cancellationToken).ConfigureAwait(false);
            }
        }

        #endregion

        #region HTTP helpers

        /// <summary>Signs (with a key) and sends a request.</summary>
        private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (_key != null && _key.HasPrivateKey)
            {
                if (request.RequestUri != null && !request.RequestUri.IsAbsoluteUri)
                {
                    request.RequestUri = new Uri(_http.BaseAddress!, request.RequestUri);
                }
                await CogRequestSigner.SignAsync(request, _key, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            return await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>GET that throws on any failure.</summary>
        private async Task<T> GetAsync<T>(String path, CancellationToken cancellationToken)
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, path);
            using HttpResponseMessage response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
            String body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw Error(response, body);
            }
            return CogJson.Deserialize<T>(body);
        }

        /// <summary>GET that gives null on 404.</summary>
        private async Task<T?> GetOrNullAsync<T>(String path, CancellationToken cancellationToken) where T : class
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, path);
            using HttpResponseMessage response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
            String body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
            if (!response.IsSuccessStatusCode)
            {
                throw Error(response, body);
            }
            return CogJson.Deserialize<T>(body);
        }

        /// <summary>The node's error message from a failed response.</summary>
        private static CogApiException Error(HttpResponseMessage response, String body)
        {
            String message = $"COG node answered {(Int32)response.StatusCode} {response.ReasonPhrase}";
            try
            {
                using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(body);
                if (document.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    foreach (String name in new[] { "error", "detail", "title" })
                    {
                        if (document.RootElement.TryGetProperty(name, out System.Text.Json.JsonElement value) && value.ValueKind == System.Text.Json.JsonValueKind.String && value.GetString()!.Length > 0)
                        {
                            message += ": " + value.GetString();
                            break;
                        }
                    }
                }
            }
            catch (System.Text.Json.JsonException)
            {
                if (!String.IsNullOrWhiteSpace(body) && body.Length < 300)
                {
                    message += ": " + body.Trim();
                }
            }
            return new CogApiException(response.StatusCode, message, body);
        }

        /// <summary>Escapes a query value (empty for null).</summary>
        private static String Escape(String? value)
        {
            return String.IsNullOrEmpty(value) ? String.Empty : Uri.EscapeDataString(value);
        }

        /// <summary>The URI with a trailing slash, so relative paths append to it.</summary>
        internal static Uri EnsureSlash(Uri uri)
        {
            String text = uri.ToString();
            return text.EndsWith('/') ? uri : new Uri(text + "/");
        }

        #endregion

        /// <summary>Releases the HTTP client when this client created it.</summary>
        public void Dispose()
        {
            _submitLock.Dispose();
            if (_ownsHttp)
            {
                _http.Dispose();
            }
        }
    }
}
