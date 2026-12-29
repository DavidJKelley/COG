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
using System.Text;
using CogSdk.Client;
using CogSdk.Crypto;
using CogSdk.Hosting;
using CogSdk.Models;
using CogSdk.Payloads;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CogTests
{
    /// <summary>
    /// A small API protected with the SDK (AddCogAccess, UseCogAccess, RequireCogPermission) against an in-process COG
    /// node: anonymous paths stay open, unsigned and tampered requests get 401, callers without a grant 403, callers with
    /// one get through (CogCaller tells the API who they are), endpoint permissions are enforced, CogClient.CallResourceAsync
    /// finds the API by its endpoint on the chain, and a node that cannot be reached gives 503.
    /// </summary>
    public sealed class CogAccessMiddlewareTests : TestBase
    {
        /// <summary>Runs the middleware checks.</summary>
        protected override void Execute()
        {
            using CogTestNode node = CogTestNode.Start();
            String folder = Path.Combine(Path.GetTempPath(), "cog-access-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                using CogKeyPair ownerKey = CogKeyPair.Create("weather-service");
                String ownerFile = Path.Combine(folder, "owner.cogkey");
                ownerKey.Save(ownerFile);
                using CogClient owner = node.Client(ownerKey);
                owner.RegisterSelfAsync("weather-service").GetAwaiter().GetResult();

                String apiUrl = $"http://127.0.0.1:{CogTestNode.FreePort()}/";
                owner.RegisterResourceAsync(new ResourceRegistration { ResourceId = "api:weather", Kind = CogResourceKinds.Api, Endpoint = apiUrl }).GetAwaiter().GetResult();

                using WebApplication api = StartApi(apiUrl, node.Url, ownerFile);
                using CogKeyPair callerKey = CogKeyPair.Create("caller");
                using CogClient caller = node.Client(callerKey);
                caller.RegisterSelfAsync("caller").GetAwaiter().GetResult();
                using HttpClient plain = new HttpClient { BaseAddress = new Uri(apiUrl) };

                CheckEqual(HttpStatusCode.OK, plain.GetAsync("health").GetAwaiter().GetResult().StatusCode, "/health is open (AnonymousPaths)");
                CheckEqual(HttpStatusCode.OK, plain.GetAsync("public/info").GetAwaiter().GetResult().StatusCode, "An endpoint marked \"none\" is open");
                HttpResponseMessage unsigned = plain.GetAsync("forecast?city=Oslo").GetAwaiter().GetResult();
                CheckEqual(HttpStatusCode.Unauthorized, unsigned.StatusCode, "Unsigned: 401");
                Check(unsigned.Content.ReadAsStringAsync().GetAwaiter().GetResult().Contains("not signed"), "...saying the request is not signed");

                HttpResponseMessage noGrant = Send(caller, apiUrl + "forecast?city=Oslo");
                CheckEqual(HttpStatusCode.Forbidden, noGrant.StatusCode, "Signed but without a grant: 403");
                Check(noGrant.Content.ReadAsStringAsync().GetAwaiter().GetResult().Contains("no-grant"), "...with the chain's reason");

                owner.GrantAsync("api:weather", callerKey.Address, new[] { CogPermissions.Use }).GetAwaiter().GetResult();
                HttpResponseMessage allowed = Send(caller, apiUrl + "forecast?city=Oslo%20Nord");
                String body = allowed.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                CheckEqual(HttpStatusCode.OK, allowed.StatusCode, "With a use grant: 200 (the denial was not cached past CacheSeconds=0)");
                Check(body.Contains(callerKey.Address) && body.Contains("grant-"), "The API sees the caller's address and grant (CogCaller)");
                Check(body.Contains("Oslo Nord"), "The query reached the API unchanged");

                HttpResponseMessage posted = Send(caller, apiUrl + "forecast", HttpMethod.Post, "{\"city\":\"Bergen\",\"days\":3}");
                CheckEqual(HttpStatusCode.OK, posted.StatusCode, "A signed POST with a body is allowed");
                Check(posted.Content.ReadAsStringAsync().GetAwaiter().GetResult().Contains("Bergen"), "...and the body is still readable by the API");
                CheckEqual(HttpStatusCode.Forbidden, Send(caller, apiUrl + "admin/reset", HttpMethod.Post).StatusCode, "An endpoint that needs manage: 403 with use only");
                CheckEqual(HttpStatusCode.OK, Send(owner, apiUrl + "admin/reset", HttpMethod.Post).StatusCode, "...200 for the owner");

                using (HttpRequestMessage tampered = new HttpRequestMessage(HttpMethod.Post, apiUrl + "forecast") { Content = new StringContent("{\"city\":\"Oslo\"}", Encoding.UTF8, "application/json") })
                {
                    CogRequestSigner.SignAsync(tampered, callerKey).GetAwaiter().GetResult();
                    tampered.Content = new StringContent("{\"city\":\"Paris\"}", Encoding.UTF8, "application/json");
                    CheckEqual(HttpStatusCode.Unauthorized, plain.SendAsync(tampered).GetAwaiter().GetResult().StatusCode, "A body changed after signing: 401");
                }
                using (HttpRequestMessage once = new HttpRequestMessage(HttpMethod.Get, apiUrl + "forecast?city=Oslo"))
                {
                    CogRequestSigner.SignAsync(once, callerKey).GetAwaiter().GetResult();
                    HttpRequestMessage again = new HttpRequestMessage(HttpMethod.Get, apiUrl + "forecast?city=Oslo");
                    foreach (KeyValuePair<String, IEnumerable<String>> header in once.Headers)
                    {
                        again.Headers.TryAddWithoutValidation(header.Key, header.Value);
                    }
                    CheckEqual(HttpStatusCode.OK, plain.SendAsync(once).GetAwaiter().GetResult().StatusCode, "A signed request works once");
                    CheckEqual(HttpStatusCode.Unauthorized, plain.SendAsync(again).GetAwaiter().GetResult().StatusCode, "...and is refused when replayed");
                }

                using HttpResponseMessage viaChain = caller.CallResourceAsync("api:weather", HttpMethod.Get, "/forecast?city=Tromso").GetAwaiter().GetResult();
                Check(viaChain.IsSuccessStatusCode && viaChain.Content.ReadAsStringAsync().GetAwaiter().GetResult().Contains("Tromso"), "CallResourceAsync finds the endpoint on the chain and signs the call");

                String deadUrl = $"http://127.0.0.1:{CogTestNode.FreePort()}/";
                String orphanUrl = $"http://127.0.0.1:{CogTestNode.FreePort()}/";
                using WebApplication orphan = StartApi(orphanUrl, deadUrl, ownerFile);
                CheckEqual(HttpStatusCode.ServiceUnavailable, Send(caller, orphanUrl + "forecast?city=Oslo").StatusCode, "COG cannot be reached: 503");
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        /// <summary>A signed request from the client's key.</summary>
        private static HttpResponseMessage Send(CogClient client, String url, HttpMethod? method = null, String? json = null)
        {
            using HttpRequestMessage request = new HttpRequestMessage(method ?? HttpMethod.Get, url);
            if (json != null)
            {
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }
            CogRequestSigner.SignAsync(request, client.Key!).GetAwaiter().GetResult();
            using HttpClient http = new HttpClient();
            return http.SendAsync(request).GetAwaiter().GetResult();
        }

        /// <summary>Starts the protected weather API on the URL, asking the COG node at cogUrl with the owner's key file.</summary>
        private static WebApplication StartApi(String url, String cogUrl, String keyFile)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls(url);
            builder.Logging.ClearProviders();
            builder.Services.AddCogAccess(configure: options =>
            {
                options.CogUrl = cogUrl;
                options.ResourceId = "api:weather";
                options.KeyFile = keyFile;
                options.CacheSeconds = 0;
            });
            WebApplication app = builder.Build();
            app.UseRouting();
            app.UseCogAccess();
            app.MapGet("/health", () => "ok");
            app.MapGet("/public/info", () => "weather").RequireCogPermission("none");
            app.MapGet("/forecast", (HttpContext context, String city) =>
            {
                CogCaller? who = CogCaller.From(context);
                return Results.Ok(new { city, caller = who?.Address, grant = who?.GrantId });
            });
            app.MapPost("/forecast", async (HttpContext context) =>
            {
                using StreamReader reader = new StreamReader(context.Request.Body);
                return Results.Text(await reader.ReadToEndAsync());
            });
            app.MapPost("/admin/reset", () => "reset").RequireCogPermission(CogPermissions.Manage);
            app.StartAsync().GetAwaiter().GetResult();
            return app;
        }
    }
}
