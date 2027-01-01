// Copyright (c) 2026 iEmbodied.ai
//
// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

namespace CogSdk.Hosting
{
    /// <summary>
    /// Endpoint metadata: the COG permission a caller needs for this endpoint (instead of CogAccessOptions.Permission).
    /// Use [CogPermission("lease")] on a controller action, or .RequireCogPermission("lease") on a minimal API endpoint.
    /// "none" lets anyone call the endpoint.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class CogPermissionAttribute : Attribute
    {
        /// <summary>Creates the metadata.</summary>
        public CogPermissionAttribute(String permission)
        {
            Permission = permission ?? throw new ArgumentNullException(nameof(permission));
        }

        /// <summary>The permission (read, use, lease, manage, admin, or none).</summary>
        public String Permission { get; }
    }
}
