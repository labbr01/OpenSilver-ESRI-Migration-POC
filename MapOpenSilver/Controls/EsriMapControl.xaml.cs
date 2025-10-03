using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using MapOpenSilver.Services;

namespace MapOpenSilver.Controls
{
    public partial class EsriMapControl : UserControl
    {
        private EsriRestService _eeeService;
        private HttpBridgeService _httpBridge; // ✅ HTTP au lieu de TCP
        private bool _isMapLoaded = false;
        private bool _eeeLayerVisible = false;

        // Événements pour communiquer avec le parent (MainPage)
        public event EventHandler<string> StatusChanged;
        public event EventHandler<MapClickEventArgs> MapClicked;
        public event EventHandler<string> IdentificationResultsReceived; // Nouvel événement

        public EsriMapControl()
        {
            this.InitializeComponent();
            
            // Initialiser le service EEE
            _eeeService = new EsriRestService("https://geo.environnement.gouv.qc.ca/donnees/rest/services/Biodiversite/EEE/MapServer");
            
            // Initialiser le HTTP Bridge pour communication avec JavaScript
            InitializeHttpBridge();
        }

        private async void InitializeHttpBridge()
        {
            try
            {
                _httpBridge = new HttpBridgeService(8081);
                
                // S'abonner aux événements du HTTP Bridge
                _httpBridge.StatusChanged += OnHttpStatusChanged;
                _httpBridge.MessageReceived += OnHttpMessageReceived;
                
                // Démarrer le HTTP Bridge
                await _httpBridge.StartAsync();
                StatusChanged?.Invoke(this, "🌐 HTTP Bridge démarré sur localhost:8081");
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"❌ Erreur initialisation HTTP: {ex.Message}");
            }
        }

        private void OnHttpStatusChanged(object sender, string status)
        {
            StatusChanged?.Invoke(this, $"HTTP: {status}");
        }

        private async void OnHttpMessageReceived(object sender, string message)
        {
            try
            {
                StatusChanged?.Invoke(this, $"📨 Message reçu via HTTP: {message}");
                
                // Parser et traiter les commandes JSON
                if (message.Contains("toggleEee"))
                {
                    // Traiter la commande toggle EEE
                    StatusChanged?.Invoke(this, "🌿 Commande Toggle EEE reçue via HTTP");
                    // NE PAS répondre ici - c'est une commande de JS vers C#, pas l'inverse
                }
                else if (message.Contains("zoomToQuebec"))
                {
                    StatusChanged?.Invoke(this, "🏠 Commande Zoom Québec reçue via HTTP");
                    // NE PAS répondre ici - c'est une commande de JS vers C#, pas l'inverse
                }
                else if (message.Contains("identifyResults"))
                {
                    StatusChanged?.Invoke(this, "🔍 Résultats d'identification reçus via HTTP");
                    
                    // DEBUG: Log le message complet
                    System.Diagnostics.Debug.WriteLine($"DEBUG HTTP: Message identifyResults complet: {message}");
                    
                    // Déclencher un événement avec les données JSON complètes pour le TreeView
                    IdentificationResultsReceived?.Invoke(this, message);
                    
                    // Log pour confirmer que l'événement est déclenché
                    StatusChanged?.Invoke(this, "✅ Événement IdentificationResultsReceived déclenché");
                }
                else if (message.Contains("Hello"))
                {
                    StatusChanged?.Invoke(this, "👋 Hello World reçu via HTTP!");
                    await _httpBridge.SendToJavaScriptAsync(new { response = "Hello from C#!", echo = message });
                }
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"❌ Erreur traitement message HTTP: {ex.Message}");
            }
        }

        private void OnMapLoaded(object sender, RoutedEventArgs e)
        {
            InitializeMapLibre();
        }

        private void InitializeMapLibre()
        {
            try
            {
                // Charger le template HTML depuis les ressources embarquées
                var mapHtml = EmbeddedResourceHelper.LoadMapTemplate();
                
                MapWebBrowser.NavigateToString(mapHtml);
                _isMapLoaded = true;
                StatusChanged?.Invoke(this, "🌐 Carte chargée depuis template HTML embarqué");
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"❌ Erreur chargement template HTML: {ex.Message}");
                
                // Fallback vers la version string (pour debug)
                LoadFallbackHtml();
            }
        }
        
        private void LoadFallbackHtml()
        {
            // Version de secours avec HTML minimal en cas de problème
            var fallbackHtml = @"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>ESRI Map - Fallback</title>
</head>
<body>
    <div style='padding: 20px; font-family: Arial, sans-serif;'>
        <h3>❌ Erreur de chargement du template</h3>
        <p>Impossible de charger le template HTML embarqué.</p>
        <p>Vérifiez que les ressources sont correctement embarquées dans le projet.</p>
    </div>
</body>
</html>";
            
            MapWebBrowser.NavigateToString(fallbackHtml);
            StatusChanged?.Invoke(this, "⚠️ Template fallback chargé");
        }

        // API publique pour tests HTTP - CORRIGÉ
        public async void ToggleEeeLayer(bool visible)
        {
            try
            {
                StatusChanged?.Invoke(this, $"🌿 ToggleEeeLayer via HTTP: {visible}");
                _eeeLayerVisible = visible;
                
                // CORRECTION: Vérifier que le bridge est prêt et envoyer vraiment
                if (_httpBridge != null)
                {
                    StatusChanged?.Invoke(this, $"📤 Envoi commande Toggle EEE via HTTP Bridge...");
                    await _httpBridge.SendToggleEeeAsync(visible);
                    StatusChanged?.Invoke(this, $"✅ Commande Toggle EEE envoyée");
                }
                else
                {
                    StatusChanged?.Invoke(this, $"❌ HTTP Bridge non disponible");
                }
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"❌ Erreur ToggleEeeLayer: {ex.Message}");
            }
        }

        public async void ZoomToQuebec()
        {
            try
            {
                StatusChanged?.Invoke(this, "🏠 ZoomToQuebec via HTTP");
                
                // CORRECTION: Vérifier que le bridge est prêt et envoyer vraiment
                if (_httpBridge != null)
                {
                    StatusChanged?.Invoke(this, $"📤 Envoi commande Zoom Québec via HTTP Bridge...");
                    await _httpBridge.SendZoomToQuebecAsync();
                    StatusChanged?.Invoke(this, $"✅ Commande Zoom Québec envoyée");
                }
                else
                {
                    StatusChanged?.Invoke(this, $"❌ HTTP Bridge non disponible");
                }
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"❌ Erreur ZoomToQuebec: {ex.Message}");
            }
        }

        public async void TestNativeCommunication()
        {
            try
            {
                StatusChanged?.Invoke(this, "🧪 Test communication HTTP - Début du test...");
                
                // CORRECTION: Vraiment tester la communication HTTP
                if (_httpBridge != null)
                {
                    StatusChanged?.Invoke(this, "📤 Envoi test de communication...");
                    await _httpBridge.SendToJavaScriptAsync(new { 
                        action = "test", 
                        message = "Test de communication C# → JavaScript", 
                        timestamp = DateTime.Now.ToString("HH:mm:ss")
                    });
                    StatusChanged?.Invoke(this, "✅ Test de communication envoyé");
                }
                else
                {
                    StatusChanged?.Invoke(this, "❌ HTTP Bridge non disponible pour test");
                }
                
                StatusChanged?.Invoke(this, "🔍 Regardez l'interface de test dans la carte pour voir la réponse");
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"❌ Erreur test communication: {ex.Message}");
            }
        }

        public async void ToggleDebugInterface(bool visible)
        {
            try
            {
                StatusChanged?.Invoke(this, $"🐛 Toggle interface debug: {visible}");
                
                if (_httpBridge != null)
                {
                    await _httpBridge.SendToJavaScriptAsync(new { 
                        action = "toggleDebug", 
                        visible = visible 
                    });
                }
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"❌ Erreur toggle debug: {ex.Message}");
            }
        }

        public async void EnableIdentifyMode(bool enabled)
        {
            try
            {
                StatusChanged?.Invoke(this, $"🔍 Mode identification: {(enabled ? "Activé" : "Désactivé")}");
                
                if (_httpBridge != null)
                {
                    await _httpBridge.SendToJavaScriptAsync(new { 
                        action = "enableIdentify", 
                        enabled = enabled 
                    });
                }
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"❌ Erreur mode identification: {ex.Message}");
            }
        }

        // Nettoyage des ressources
        public async void Dispose()
        {
            try
            {
                if (_httpBridge != null)
                {
                    await _httpBridge.StopAsync();
                }
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"❌ Erreur arrêt HTTP: {ex.Message}");
            }
        }
    }

    // Classe pour les événements de clic sur la carte
    public class MapClickEventArgs : EventArgs
    {
        public double Longitude { get; }
        public double Latitude { get; }

        public MapClickEventArgs(double longitude, double latitude)
        {
            Longitude = longitude;
            Latitude = latitude;
        }
    }
}