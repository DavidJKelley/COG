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
using CogExplorerCore;
using CogSdk.Client;
using CogSdk.Hosting;
using CogSdk.Payloads;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CogTests
{
    /// <summary>
    /// CogExplorer's API tester against an in-process COG node and a COG-protected API: the target URL is worked out
    /// (resource endpoint on the chain, the node, any URL), unsigned calls are refused by the API, calls signed with the
    /// open wallet key and a grant get through, JSON answers are indented, headers and bodies are sent, and failures come
    /// back in the result instead of as exceptions.
    /// </summary>
    public sealed class ApiTesterTests : TestBase
    {
        /// <summary>Runs the API tester checks.</summary>
        protected override void Execute()
        {
            using CogTestNode node = CogTestNode.Start();
            String folder = Path.Combine(Path.GetTempPath(), "cog-tester-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                String ownerFile = Path.Combine(folder, "owner.cogkey");
                using CogSdk.Crypto.CogKeyPair ownerKey = CogSdk.Crypto.CogKeyPair.Create("echo-owner");
                ownerKey.Save(ownerFile);
                String apiUrl = $"http://127.0.0.1:{CogTestNode.FreePort()}/";
                using (CogClient owner = node.Client(ownerKey))
                {
                    owner.RegisterSelfAsync("echo-owner").GetAwaiter().GetResult();
                    owner.RegisterResourceAsync(new ResourceRegistration { ResourceId = "api:echo", Kind = "api", Endpoint = apiUrl + "v1" }).GetAwaiter().GetResult();
                    owner.RegisterResourceAsync(new ResourceRegistration { ResourceId = "server:no-http", Endpoint = "ssh://box" }).GetAwaiter().GetResult();
                }
                using WebApplication api = StartEcho(apiUrl, node.Url, ownerFile);

                using CogExplorerSession session = new CogExplorerSession(new CogExplorerOptions { CogApiUrl = node.Url, WalletFolder = Path.Combine(folder, "wallet"), TimeoutSeconds = 5, ConfirmationTimeoutSeconds = 15 });
                ApiTester tester = new ApiTester(session);

                CheckEqual(apiUrl + "v1/echo?x=1", tester.ResolveAsync(new ApiTestRequest { ResourceId = "api:echo", Path = "/echo?x=1" }).GetAwaiter().GetResult().ToString(), "resource: the endpoint on the chain + path");
                CheckEqual(node.Url + "api/cog/status", tester.ResolveAsync(new ApiTestRequest { Target = "node", Path = "api/cog/status" }).GetAwaiter().GetResult().ToString(), "node: the COG node + path");
                CheckThrows<InvalidOperationException>(() => tester.ResolveAsync(new ApiTestRequest { Target = "url", Path = "ftp://x" }).GetAwaiter().GetResult(), "url: only http and https");
                CheckThrows<InvalidOperationException>(() => tester.ResolveAsync(new ApiTestRequest { ResourceId = "server:no-http" }).GetAwaiter().GetResult(), "A resource without an HTTP endpoint is reported");
                CheckThrows<InvalidOperationException>(() => tester.ResolveAsync(new ApiTestRequest { ResourceId = "api:nothing" }).GetAwaiter().GetResult(), "...and an unknown resource");

                ApiTestResult status = tester.SendAsync(new ApiTestRequest { Target = "node", Path = "api/cog/status" }).GetAwaiter().GetResult();
                Check(status.Success && status.Body.Contains("\n  \"chainId\": \"cog-test\""), "The node's status, JSON indented");
                Check(status.Summary.Contains("200 OK") && status.Summary.Contains("unsigned"), "Summary: status, time, unsigned");

                ApiTestResult unsigned = tester.SendAsync(new ApiTestRequest { ResourceId = "api:echo", Path = "/echo" }).GetAwaiter().GetResult();
                CheckEqual(401, unsigned.StatusCode, "The protected API refuses an unsigned call (no wallet open)");

                WalletEntry entry = session.Wallet.Create("tester");
                session.OpenWalletAsync(entry, null).GetAwaiter().GetResult();
                session.Client.RegisterSelfAsync("tester").GetAwaiter().GetResult();
                ApiTestResult noGrant = tester.SendAsync(new ApiTestRequest { ResourceId = "api:echo", Path = "/echo" }).GetAwaiter().GetResult();
                Check(noGrant.StatusCode == 403 && noGrant.SignedBy == entry.Address, "Signed with the wallet key but without a grant: 403");
                using (CogClient owner = node.Client(ownerKey))
                {
                    owner.GrantAsync("api:echo", entry.Address, new[] { "use" }).GetAwaiter().GetResult();
                }
                ApiTestResult echoed = tester.SendAsync(new ApiTestRequest { ResourceId = "api:echo", Method = "post", Path = "/echo?mode=test", Body = "{\"hello\":\"cog\"}", Headers = "X-Test: yes\nContent-Language: en" }).GetAwaiter().GetResult();
                CheckEqual(200, echoed.StatusCode, "With a grant, the signed call gets through");
                Check(echoed.Body.Contains("\"hello\": \"cog\"") || echoed.Body.Contains("hello"), "The body was sent");
                Check(echoed.Body.Contains("yes") && echoed.Body.Contains(entry.Address), "Headers were sent and the API saw the caller");
                Check(echoed.Headers.Contains("Content-Type"), "Response headers are shown");
                ApiTestResult unsignedAgain = tester.SendAsync(new ApiTestRequest { ResourceId = "api:echo", Path = "/echo", Sign = false }).GetAwaiter().GetResult();
                CheckEqual(401, unsignedAgain.StatusCode, "Sign off: unsigned even with a wallet open");
                CheckThrows<FormatException>(() => tester.SendAsync(new ApiTestRequest { Target = "node", Path = "/", Headers = "broken" }).GetAwaiter().GetResult(), "A header line without : is refused");

                ApiTestResult down = tester.SendAsync(new ApiTestRequest { Target = "url", Path = $"http://127.0.0.1:{CogTestNode.FreePort()}/" }).GetAwaiter().GetResult();
                Check(down.StatusCode == 0 && down.Status.StartsWith("Failed"), "No answer: the failure is in the result");
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        /// <summary>A COG-protected API that echoes the request.</summary>
        private static WebApplication StartEcho(String url, String cogUrl, String keyFile)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls(url);
            builder.Logging.ClearProviders();
            builder.Services.AddCogAccess(configure: options =>
            {
                options.CogUrl = cogUrl;
                options.ResourceId = "api:echo";
                options.KeyFile = keyFile;
                options.CacheSeconds = 0;
            });
            WebApplication app = builder.Build();
            app.UseRouting();
            app.UseCogAccess();
            app.Map("/v1/echo", async (HttpContext context) =>
            {
                using StreamReader reader = new StreamReader(context.Request.Body);
                String body = await reader.ReadToEndAsync();
                return Results.Json(new { method = context.Request.Method, test = context.Request.Headers["X-Test"].ToString(), caller = CogCaller.From(context)?.Address, body });
            });
            app.StartAsync().GetAwaiter().GetResult();
            return app;
        }
    }
}
