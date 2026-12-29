// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogSdk.Client;
using CogSdk.Crypto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CogSdk.Hosting
{
    /// <summary>Registration helpers for applications that use COG.</summary>
    public static class CogServiceCollectionExtensions
    {
        /// <summary>
        /// Registers a CogClient from the "Cog" configuration section (CogClientOptions: Url, KeyFile, TimeoutSeconds,
        /// WaitForConfirmation, ConfirmationTimeoutSeconds). The key file must exist when one is named.
        /// </summary>
        public static IServiceCollection AddCogClient(this IServiceCollection services, IConfiguration configuration, String sectionName = "Cog")
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            CogClientOptions options = new CogClientOptions();
            configuration.GetSection(sectionName).Bind(options);
            services.AddSingleton(options);
            services.AddSingleton(_ => CreateClient(options.Url, options.KeyFile, options.TimeoutSeconds, options.WaitForConfirmation, options.ConfirmationTimeoutSeconds, createKey: false));
            return services;
        }

        /// <summary>
        /// Protects this API with COG grants (configure CogAccessOptions in code or from the "CogAccess" section); then call
        /// app.UseCogAccess() after routing so endpoint permissions (RequireCogPermission) are seen.
        /// </summary>
        public static IServiceCollection AddCogAccess(this IServiceCollection services, IConfiguration? configuration = null, Action<CogAccessOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            CogAccessOptions options = new CogAccessOptions();
            configuration?.GetSection("CogAccess").Bind(options);
            configure?.Invoke(options);
            services.AddSingleton(options);
            services.AddSingleton(_ => new CogAccessClient(CreateClient(options.CogUrl, options.KeyFile, 15, false, 0, createKey: false)));
            return services;
        }

        /// <summary>Adds the COG access middleware.</summary>
        public static IApplicationBuilder UseCogAccess(this IApplicationBuilder app)
        {
            ArgumentNullException.ThrowIfNull(app);
            return app.UseMiddleware<CogAccessMiddleware>();
        }

        /// <summary>Sets the COG permission an endpoint needs ("none": anyone).</summary>
        public static TBuilder RequireCogPermission<TBuilder>(this TBuilder builder, String permission) where TBuilder : IEndpointConventionBuilder
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.WithMetadata(new CogPermissionAttribute(permission));
            return builder;
        }

        /// <summary>
        /// Runs the COG resource agent in this host (CogAgentOptions from the "CogAgent" section, changed by configure).
        /// The agent's key file is created when missing.
        /// </summary>
        public static IServiceCollection AddCogResourceAgent(this IServiceCollection services, IConfiguration? configuration = null, Action<CogAgentOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            CogAgentOptions options = new CogAgentOptions();
            configuration?.GetSection("CogAgent").Bind(options);
            configure?.Invoke(options);
            services.AddSingleton(options);
            services.AddSingleton<ServerResourceProbe>();
            services.AddSingleton(provider => new CogResourceAgent(options,
                CreateClient(options.CogUrl, options.KeyFile, 30, true, 120, createKey: true, name: String.IsNullOrWhiteSpace(options.AccountName) ? Environment.MachineName : options.AccountName),
                provider.GetRequiredService<ServerResourceProbe>(), null,
                provider.GetService<ILogger<CogResourceAgent>>()));
            services.AddHostedService(provider => provider.GetRequiredService<CogResourceAgent>());
            return services;
        }

        /// <summary>A client for the URL with the key file (loaded, created when createKey, or none when empty).</summary>
        private static CogClient CreateClient(String url, String keyFile, Int32 timeoutSeconds, Boolean wait, Int32 confirmationSeconds, Boolean createKey, String name = "")
        {
            CogKeyPair? key = null;
            if (!String.IsNullOrWhiteSpace(keyFile))
            {
                key = createKey ? CogKeyPair.LoadOrCreate(keyFile, name) : CogKeyPair.Load(keyFile);
            }
            CogClient client = new CogClient(new Uri(String.IsNullOrWhiteSpace(url) ? "http://localhost:5192/" : url), key, TimeSpan.FromSeconds(Math.Max(1, timeoutSeconds)))
            {
                WaitForConfirmation = wait
            };
            if (confirmationSeconds > 0)
            {
                client.ConfirmationTimeout = TimeSpan.FromSeconds(confirmationSeconds);
            }
            return client;
        }
    }
}
