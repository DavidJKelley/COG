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
    /// <summary>What an API test returned.</summary>
    public sealed class ApiTestResult
    {
        /// <summary>The URL called.</summary>
        public String Url { get; set; } = String.Empty;

        /// <summary>The HTTP status code (0 when no answer came).</summary>
        public Int32 StatusCode { get; set; }

        /// <summary>The status line, for example "200 OK", or the error when no answer came.</summary>
        public String Status { get; set; } = String.Empty;

        /// <summary>Whether the request was signed with a wallet key (and by which address).</summary>
        public String SignedBy { get; set; } = String.Empty;

        /// <summary>How long it took.</summary>
        public TimeSpan Elapsed { get; set; }

        /// <summary>Response headers, "Name: value" per line.</summary>
        public String Headers { get; set; } = String.Empty;

        /// <summary>The body (indented when JSON).</summary>
        public String Body { get; set; } = String.Empty;

        /// <summary>Whether the call succeeded (2xx).</summary>
        public Boolean Success => StatusCode >= 200 && StatusCode < 300;

        /// <summary>One line for the result panel.</summary>
        public String Summary => $"{Status} · {Elapsed.TotalMilliseconds:0} ms · {(SignedBy.Length > 0 ? "signed by " + ExplorerFormat.Short(SignedBy, 16) : "unsigned")}";
    }
}
