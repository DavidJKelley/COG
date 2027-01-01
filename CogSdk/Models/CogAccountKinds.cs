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
    /// <summary>What an account stands for.</summary>
    public static class CogAccountKinds
    {
        /// <summary>A server (it records its own resources, usually through CogAgent).</summary>
        public const String Server = "server";
        /// <summary>A software system or service (a service, an application, a script).</summary>
        public const String Software = "software";
        /// <summary>A person.</summary>
        public const String Person = "person";
        /// <summary>A COG node that seals blocks.</summary>
        public const String Validator = "validator";

        /// <summary>The kinds.</summary>
        public static IReadOnlyList<String> All { get; } = new[] { Server, Software, Person, Validator };
    }
}
