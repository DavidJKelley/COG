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

namespace CogExplorerCore
{
    /// <summary>What the middle pane shows for an open item: a heading, facts, links to related items and the raw JSON.</summary>
    public sealed class ExplorerDetail
    {
        /// <summary>block, transaction, resource, account, grant or lease.</summary>
        public String Kind { get; init; } = String.Empty;
        /// <summary>The item's id (index, hash, address...).</summary>
        public String Id { get; init; } = String.Empty;
        /// <summary>The heading.</summary>
        public String Title { get; init; } = String.Empty;
        /// <summary>The line above the heading (kind and state).</summary>
        public String Caption { get; init; } = String.Empty;
        /// <summary>"Name: value" facts.</summary>
        public List<String> Facts { get; init; } = new List<String>();
        /// <summary>Related items.</summary>
        public List<ExplorerLink> Links { get; init; } = new List<ExplorerLink>();
        /// <summary>The item as JSON.</summary>
        public String Json { get; init; } = String.Empty;
        /// <summary>For a resource with an HTTP endpoint: it can be tried in the API tester.</summary>
        public Boolean CanTestApi { get; init; }
    }
}
