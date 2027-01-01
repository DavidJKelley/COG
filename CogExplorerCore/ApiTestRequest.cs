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
    /// <summary>A request typed into CogExplorer's API tester.</summary>
    public sealed class ApiTestRequest
    {
        /// <summary>Where to send it: "resource" (ResourceId's endpoint + Path), "node" (the COG node + Path) or "url" (Path is a full URL).</summary>
        public String Target { get; set; } = "resource";

        /// <summary>The resource whose API is called (Target "resource").</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>The HTTP method.</summary>
        public String Method { get; set; } = "GET";

        /// <summary>The path (or full URL for Target "url").</summary>
        public String Path { get; set; } = "/";

        /// <summary>The JSON body (ignored for GET and HEAD).</summary>
        public String Body { get; set; } = String.Empty;

        /// <summary>Extra headers, "Name: value" per line.</summary>
        public String Headers { get; set; } = String.Empty;

        /// <summary>Whether to sign the request with the open wallet key (COG resources check the signature for access).</summary>
        public Boolean Sign { get; set; } = true;
    }
}
