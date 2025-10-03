using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using System.Threading;

namespace MapOpenSilver.Services
{
    /// <summary>
    /// Communication HTTP simple pour JavaScript ? C# 
    /// Compatible .NET Standard 2.0 avec HttpListener
    /// </summary>
    public class HttpBridgeService
    {
        private readonly int _port;
        private HttpListener _listener;
        private readonly ConcurrentQueue<string> _jsToCs = new ConcurrentQueue<string>();
        private readonly ConcurrentQueue<string> _csToJs = new ConcurrentQueue<string>();
        private bool _isRunning;
        private CancellationTokenSource _cancellationTokenSource;

        public event EventHandler<string> MessageReceived;
        public event EventHandler<string> StatusChanged;

        public HttpBridgeService(int port = 8081)
        {
            _port = port;
        }

        public async Task StartAsync()
        {
            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add($"http://localhost:{_port}/");
                _listener.Start();
                _isRunning = true;
                _cancellationTokenSource = new CancellationTokenSource();

                StatusChanged?.Invoke(this, $"?? HTTP Bridge démarré sur http://localhost:{_port}");

                // Traiter les requêtes en arrière-plan
                _ = Task.Run(ProcessRequestsAsync);
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"? Erreur HTTP bridge: {ex.Message}");
            }
        }

        private async Task ProcessRequestsAsync()
        {
            while (_isRunning && _listener.IsListening)
            {
                try
                {
                    var context = await _listener.GetContextAsync();
                    _ = Task.Run(() => HandleRequestAsync(context));
                }
                catch (ObjectDisposedException)
                {
                    // Normal lors de l'arrêt
                    break;
                }
                catch (Exception ex)
                {
                    if (_isRunning)
                    {
                        StatusChanged?.Invoke(this, $"? Erreur requête HTTP: {ex.Message}");
                    }
                }
            }
        }

        private async Task HandleRequestAsync(HttpListenerContext context)
        {
            try
            {
                var request = context.Request;
                var response = context.Response;

                // Configurer CORS
                response.Headers.Add("Access-Control-Allow-Origin", "*");
                response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
                response.Headers.Add("Access-Control-Allow-Headers", "Content-Type");

                // Gérer les requêtes OPTIONS (CORS preflight)
                if (request.HttpMethod == "OPTIONS")
                {
                    response.StatusCode = 200;
                    response.Close();
                    return;
                }

                var path = request.Url.AbsolutePath.ToLower();

                switch (path)
                {
                    case "/":
                        await HandleRootRequestAsync(response);
                        break;
                    case "/js-to-cs":
                        await HandleJsToCsAsync(request, response);
                        break;
                    case "/cs-to-js":
                        await HandleCsToJsAsync(response);
                        break;
                    default:
                        response.StatusCode = 404;
                        break;
                }

                response.Close();
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"? Erreur traitement requête: {ex.Message}");
                try
                {
                    context.Response.StatusCode = 500;
                    context.Response.Close();
                }
                catch { }
            }
        }

        private async Task HandleRootRequestAsync(HttpListenerResponse response)
        {
            var html = GetTestPage();
            var buffer = Encoding.UTF8.GetBytes(html);
            
            response.ContentType = "text/html; charset=utf-8";
            response.ContentLength64 = buffer.Length;
            
            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        }

        private async Task HandleJsToCsAsync(HttpListenerRequest request, HttpListenerResponse response)
        {
            if (request.HttpMethod != "POST")
            {
                response.StatusCode = 405; // Method Not Allowed
                return;
            }

            // Lire le body de la requête (compatible C# 7.3)
            string body;
            using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
            {
                body = await reader.ReadToEndAsync();
            }
            
            _jsToCs.Enqueue(body);
            StatusChanged?.Invoke(this, $"?? HTTP reçu de JS: {body}");
            MessageReceived?.Invoke(this, body);

            // Répondre avec succès
            var responseJson = JsonSerializer.Serialize(new { status = "received" });
            var buffer = Encoding.UTF8.GetBytes(responseJson);
            
            response.ContentType = "application/json; charset=utf-8";
            response.ContentLength64 = buffer.Length;
            
            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        }

        private async Task HandleCsToJsAsync(HttpListenerResponse response)
        {
            object responseData;
            
            if (_csToJs.TryDequeue(out var message))
            {
                StatusChanged?.Invoke(this, $"?? HTTP envoyé vers JS: {message}");
                responseData = new { message = message, hasMessage = true };
            }
            else
            {
                responseData = new { message = "", hasMessage = false };
            }

            var responseJson = JsonSerializer.Serialize(responseData);
            var buffer = Encoding.UTF8.GetBytes(responseJson);
            
            response.ContentType = "application/json; charset=utf-8";
            response.ContentLength64 = buffer.Length;
            
            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        }

        public async Task SendToJavaScriptAsync(object message)
        {
            try
            {
                var json = JsonSerializer.Serialize(message);
                _csToJs.Enqueue(json);
                StatusChanged?.Invoke(this, $"?? Message mis en queue pour JS: {json}");
                await Task.CompletedTask; // Pour compatibilité async
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"? Erreur envoi HTTP: {ex.Message}");
            }
        }

        public async Task SendToggleEeeAsync(bool visible)
        {
            await SendToJavaScriptAsync(new { action = "toggleEee", visible = visible });
        }

        public async Task SendZoomToQuebecAsync()
        {
            await SendToJavaScriptAsync(new { action = "zoomToQuebec" });
        }

        public async Task StopAsync()
        {
            try
            {
                _isRunning = false;
                _cancellationTokenSource?.Cancel();
                _listener?.Stop();
                _listener?.Close();
                
                StatusChanged?.Invoke(this, "?? HTTP Bridge arrêté");
                await Task.CompletedTask; // Pour compatibilité async
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"? Erreur arrêt HTTP: {ex.Message}");
            }
        }

        private string GetTestPage()
        {
            return @"
<!DOCTYPE html>
<html>
<head>
    <title>HTTP Bridge Test - OpenSilver Compatible</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 20px; }
        button { margin: 5px; padding: 10px 15px; }
        #status { border: 1px solid #ccc; padding: 10px; margin-top: 10px; height: 300px; overflow-y: auto; }
    </style>
</head>
<body>
    <h1>?? HTTP Bridge Communication Test</h1>
    <p>Compatible avec .NET Standard 2.0 et OpenSilver</p>
    
    <button onclick='sendToCs(""Hello from HTTP Bridge!"")'>?? Send to C#</button>
    <button onclick='sendToggleEee()'>?? Toggle EEE</button>
    <button onclick='sendZoomQuebec()'>?? Zoom Quebec</button>
    <button onclick='pollFromCs()'>?? Poll from C#</button>
    <button onclick='clearStatus()'>??? Clear</button>
    
    <div id='status'></div>
    
    <script>
        let statusDiv = document.getElementById('status');
        let isPolling = false;
        
        function addStatus(message) {
            const time = new Date().toLocaleTimeString();
            statusDiv.innerHTML = `${time}: ${message}<br>` + statusDiv.innerHTML;
        }
        
        async function sendToCs(message) {
            try {
                const response = await fetch('/js-to-cs', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ message: message, timestamp: new Date().toISOString() })
                });
                
                if (response.ok) {
                    addStatus('? Sent to C#: ' + message);
                } else {
                    addStatus('? Error sending: ' + response.status);
                }
            } catch (error) {
                addStatus('? Network error: ' + error.message);
            }
        }
        
        async function sendToggleEee() {
            await sendToCs(JSON.stringify({ action: 'toggleEee', visible: true }));
        }
        
        async function sendZoomQuebec() {
            await sendToCs(JSON.stringify({ action: 'zoomToQuebec' }));
        }
        
        async function pollFromCs() {
            try {
                const response = await fetch('/cs-to-js');
                if (response.ok) {
                    const data = await response.json();
                    if (data.hasMessage) {
                        addStatus('?? Received from C#: ' + data.message);
                    }
                }
            } catch (error) {
                addStatus('? Poll error: ' + error.message);
            }
        }
        
        function clearStatus() {
            statusDiv.innerHTML = '';
        }
        
        // Démarrer le polling automatique
        function startPolling() {
            if (!isPolling) {
                isPolling = true;
                addStatus('?? Polling started (every 500ms)');
                setInterval(pollFromCs, 500);
            }
        }
        
        // Démarrer automatiquement
        window.onload = function() {
            addStatus('?? HTTP Bridge Test Page loaded');
            startPolling();
        };
    </script>
</body>
</html>";
        }

        // Méthode de nettoyage
        public void Dispose()
        {
            StopAsync().GetAwaiter().GetResult();
        }
    }
}