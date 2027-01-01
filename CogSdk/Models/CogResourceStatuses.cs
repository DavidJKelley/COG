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
    /// <summary>The states a resource can be in.</summary>
    public static class CogResourceStatuses
    {
        /// <summary>Working and available.</summary>
        public const String Online = "online";
        /// <summary>Not reachable or switched off.</summary>
        public const String Offline = "offline";
        /// <summary>Working, but not fully.</summary>
        public const String Degraded = "degraded";
        /// <summary>Taken out of use for a while.</summary>
        public const String Maintenance = "maintenance";
        /// <summary>Taken out of service for good (resource.retire); a retired resource cannot change again.</summary>
        public const String Retired = "retired";

        /// <summary>The statuses a resource may be given by update or heartbeat (everything but retired).</summary>
        public static IReadOnlyList<String> Settable { get; } = new[] { Online, Offline, Degraded, Maintenance };
    }
}
