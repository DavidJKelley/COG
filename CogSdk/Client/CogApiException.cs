using System.Net;

namespace CogSdk.Client
{
    /// <summary>A COG API call that failed: the HTTP status and the node's error message.</summary>
    public sealed class CogApiException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public CogApiException(HttpStatusCode statusCode, String message, String? body = null) : base(message)
        {
            StatusCode = statusCode;
            Body = body ?? String.Empty;
        }

        /// <summary>The HTTP status.</summary>
        public HttpStatusCode StatusCode { get; }

        /// <summary>The response body.</summary>
        public String Body { get; }
    }
}
