// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Net;
using System.Net.Sockets;
using System.Text;

namespace CogTests
{
    /// <summary>
    /// A tiny HTTP server on localhost for the agent's tests, so they need no outside service.
    /// It answers every request with the same body and records the last request.
    /// </summary>
    public sealed class LocalHttpServer : IDisposable
    {
        private readonly HttpListener _listener = new HttpListener();
        private readonly String _responseBody;
        private readonly String _contentType;
        private readonly Int32 _statusCode;

        /// <summary>Base URL.</summary>
        public String Url { get; }
        /// <summary>Method of the last request.</summary>
        public String? LastMethod { get; private set; }
        /// <summary>Path of the last request.</summary>
        public String? LastPath { get; private set; }
        /// <summary>Query of the last request.</summary>
        public String? LastQuery { get; private set; }
        /// <summary>Body of the last request.</summary>
        public String? LastBody { get; private set; }
        /// <summary>SOAPAction of the last request.</summary>
        public String? LastSoapAction { get; private set; }

        /// <summary>Starts a server that answers every request with a fixed response.</summary>
        public LocalHttpServer(String responseBody, String contentType = "application/json", Int32 statusCode = 200)
        {
            _responseBody = responseBody;
            _contentType = contentType;
            _statusCode = statusCode;

            Url = $"http://localhost:{GetFreePort()}/";
            _listener.Prefixes.Add(Url);
            _listener.Start();

            _ = Task.Run(ServeAsync);
        }

        /// <summary>Answers requests until stopped.</summary>
        private async Task ServeAsync()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (Exception) when (!_listener.IsListening)
                {
                    return;
                }
                catch (HttpListenerException)
                {
                    return;
                }

                LastMethod = context.Request.HttpMethod;
                LastPath = context.Request.Url?.AbsolutePath;
                LastQuery = context.Request.Url?.Query;
                LastSoapAction = context.Request.Headers["SOAPAction"];
                using (StreamReader reader = new StreamReader(context.Request.InputStream, context.Request.ContentEncoding))
                {
                    LastBody = await reader.ReadToEndAsync();
                }

                Byte[] bytes = Encoding.UTF8.GetBytes(_responseBody);
                context.Response.StatusCode = _statusCode;
                context.Response.ContentType = _contentType;
                context.Response.ContentLength64 = bytes.Length;
                await context.Response.OutputStream.WriteAsync(bytes);
                context.Response.Close();
            }
        }

        /// <summary>A free local TCP port.</summary>
        private static Int32 GetFreePort()
        {
            TcpListener probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            Int32 port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            return port;
        }

        /// <summary>Stops the server.</summary>
        public void Dispose()
        {
            if (_listener.IsListening)
            {
                _listener.Stop();
            }
            _listener.Close();
        }
    }
}
