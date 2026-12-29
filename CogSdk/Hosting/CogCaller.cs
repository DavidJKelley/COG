// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using Microsoft.AspNetCore.Http;

namespace CogSdk.Hosting
{
    /// <summary>Who called a COG-protected endpoint: set by the access middleware in HttpContext.Items.</summary>
    public sealed class CogCaller
    {
        /// <summary>The key of HttpContext.Items the caller is kept under.</summary>
        public const String ItemKey = "CogCaller";

        /// <summary>The caller's address.</summary>
        public String Address { get; init; } = String.Empty;

        /// <summary>The permission that was checked.</summary>
        public String Permission { get; init; } = String.Empty;

        /// <summary>The grant that allowed it (empty for the owner or an admin).</summary>
        public String GrantId { get; init; } = String.Empty;

        /// <summary>Why it was allowed (owner, admin, grant).</summary>
        public String Reason { get; init; } = String.Empty;

        /// <summary>The caller of the current request, or null when the endpoint is not protected.</summary>
        public static CogCaller? From(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.Items.TryGetValue(ItemKey, out Object? value) ? value as CogCaller : null;
        }
    }
}
