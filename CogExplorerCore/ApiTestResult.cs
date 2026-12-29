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
