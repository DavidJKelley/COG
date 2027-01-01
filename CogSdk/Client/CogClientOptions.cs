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

namespace CogSdk.Client
{
    /// <summary>Settings of a CogClient (configuration section "Cog" for AddCogClient).</summary>
    public sealed class CogClientOptions
    {
        /// <summary>The COG node's address (CogApi). Default http://localhost:5192/.</summary>
        public String Url { get; set; } = "http://localhost:5192/";

        /// <summary>The account's key file. Empty: reads, unsigned calls only.</summary>
        public String KeyFile { get; set; } = String.Empty;

        /// <summary>HTTP timeout in seconds. Default 30.</summary>
        public Int32 TimeoutSeconds { get; set; } = 30;

        /// <summary>How long WaitForConfirmationAsync waits for a block, in seconds. Default 60.</summary>
        public Int32 ConfirmationTimeoutSeconds { get; set; } = 60;

        /// <summary>Whether the high-level calls wait until their transaction is in a block. Default true.</summary>
        public Boolean WaitForConfirmation { get; set; } = true;
    }
}
