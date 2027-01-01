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

namespace CogSdk.Models
{
    /// <summary>The states of a registered instance's license.</summary>
    public static class CogInstanceStatuses
    {
        /// <summary>The license is good (until it expires).</summary>
        public const String Active = "active";
        /// <summary>Switched off for now; it can be made active again.</summary>
        public const String Suspended = "suspended";
        /// <summary>Withdrawn for good.</summary>
        public const String Revoked = "revoked";

        /// <summary>The states instance.update may set (instance.revoke sets revoked).</summary>
        public static IReadOnlyList<String> Settable { get; } = new[] { Active, Suspended };
    }
}
