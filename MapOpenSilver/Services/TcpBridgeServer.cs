using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace MapOpenSilver.Services
{
    /// <summary>
    /// Serveur TCP simple pour communication C# ? JavaScript
    /// Port localhost:7777 pour éviter les conflits
    /// </summary>
    public class TcpBridgeServer
    {
        private TcpListener _listener;
        private bool _isRunning;
        private readonly int _port;

        public event EventHandler<string> MessageReceived;
        public event EventHandler<string> StatusChanged;

        public TcpBridgeServer(int port = 7777)
        {
            _port = port;
        }

        public async Task StartAsync()
        {
            try
            {
                _listener = new TcpListener(IPAddress.Loopback, _port);
                _listener.Start();
                _isRunning = true;

                StatusChanged?.Invoke(this, $"?? Serveur TCP démarré sur localhost:{_port}");

                // Accepter les connexions en arrière-plan
                _ = Task.Run(AcceptClientsAsync);
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"? Erreur démarrage serveur TCP: {ex.Message}");
            }
        }

        public void Stop()
        {
            try
            {
                _isRunning = false;
                _listener?.Stop();
                StatusChanged?.Invoke(this, "?? Serveur TCP arrêté");
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"? Erreur arrêt serveur TCP: {ex.Message}");
            }
        }

        private async Task AcceptClientsAsync()
        {
            while (_isRunning)
            {
                try
                {
                    var client = await _listener.AcceptTcpClientAsync();
                    StatusChanged?.Invoke(this, "?? Client JavaScript connecté");

                    // Gérer le client en arrière-plan
                    _ = Task.Run(() => HandleClientAsync(client));
                }
                catch (Exception ex) when (_isRunning)
                {
                    StatusChanged?.Invoke(this, $"? Erreur acceptation client: {ex.Message}");
                }
            }
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            try
            {
                var buffer = new byte[1024];
                var stream = client.GetStream();

                while (client.Connected && _isRunning)
                {
                    var bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                    if (bytesRead > 0)
                    {
                        var message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                        StatusChanged?.Invoke(this, $"?? Reçu de JS: {message}");
                        MessageReceived?.Invoke(this, message);

                        // Répondre automatiquement pour test
                        await SendToClientAsync(stream, $"Hello from C#! Echo: {message}");
                    }
                }
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"? Erreur communication client: {ex.Message}");
            }
            finally
            {
                client?.Close();
                StatusChanged?.Invoke(this, "?? Client JavaScript déconnecté");
            }
        }

        private async Task SendToClientAsync(NetworkStream stream, string message)
        {
            try
            {
                var data = Encoding.UTF8.GetBytes(message);
                await stream.WriteAsync(data, 0, data.Length);
                StatusChanged?.Invoke(this, $"?? Envoyé vers JS: {message}");
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"? Erreur envoi vers JS: {ex.Message}");
            }
        }

        public async Task SendMessageAsync(string message)
        {
            // TODO: Maintenir une liste de clients connectés pour broadcast
            StatusChanged?.Invoke(this, $"?? Diffusion message: {message}");
        }
    }
}