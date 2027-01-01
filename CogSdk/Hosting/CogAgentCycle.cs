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
    /// <summary>What one pass of the resource agent did.</summary>
    public sealed class CogAgentCycle
    {
        /// <summary>Whether the account was registered in this pass.</summary>
        public Boolean RegisteredAccount { get; set; }
        /// <summary>Resources registered in this pass.</summary>
        public List<String> RegisteredResources { get; set; } = new List<String>();
        /// <summary>Resources whose capacity or endpoint was updated.</summary>
        public List<String> UpdatedResources { get; set; } = new List<String>();
        /// <summary>Heartbeats sent: resource id and status.</summary>
        public List<(String ResourceId, String Status)> Heartbeats { get; set; } = new List<(String, String)>();
        /// <summary>What went wrong, if anything.</summary>
        public String Error { get; set; } = String.Empty;
    }
}
