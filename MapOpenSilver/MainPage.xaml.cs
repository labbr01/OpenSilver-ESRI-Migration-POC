using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using MapOpenSilver.Controls;

namespace MapOpenSilver
{
    public partial class MainPage : Page
    {
        public MainPage()
        {
            this.InitializeComponent();
        }

        // Gestionnaires d'événements pour les couches
        private void OnEeeLayerChecked(object sender, RoutedEventArgs e)
        {
            MapControl.ToggleEeeLayer(true);
            UpdateStatusTextBlock("🌿 Couche EEE activée");
        }

        private void OnEeeLayerUnchecked(object sender, RoutedEventArgs e)
        {
            MapControl.ToggleEeeLayer(false);
            UpdateStatusTextBlock("Couche EEE désactivée");
        }

        // Gestionnaires d'événements pour les outils
        private void OnIdentifyClick(object sender, RoutedEventArgs e)
        {
            // Toggle du mode identification
            var button = sender as Button;
            var buttonText = button.Content.ToString();
            
            if (buttonText.Contains("(ON)"))
            {
                // Actuellement ON → Désactiver
                button.Content = "🔍 Identifier";
                MapControl.EnableIdentifyMode(false);
                UpdateStatusTextBlock("🔍 Mode identification désactivé");
                IdentificationResults.ClearResults();
            }
            else
            {
                // Actuellement OFF → Activer
                button.Content = "🔍 Identifier (ON)";
                MapControl.EnableIdentifyMode(true);
                UpdateStatusTextBlock("🔍 Mode identification activé - Cliquez sur la carte pour identifier");
                
                // Effacer les anciens résultats
                IdentificationResults.ClearResults();
            }
        }

        private void OnMeasureClick(object sender, RoutedEventArgs e)
        {
            UpdateStatusTextBlock("📐 Mode mesure activé");
        }

        private void OnZoomToQuebecClick(object sender, RoutedEventArgs e)
        {
            MapControl.ZoomToQuebec();
            UpdateStatusTextBlock("🏠 Zoom vers Québec");
        }

        private void OnTestCommunicationClick(object sender, RoutedEventArgs e)
        {
            MapControl.TestNativeCommunication();
            UpdateStatusTextBlock("🧪 Test de communication HTTP lancé");
        }

        private void OnDebugInterfaceChecked(object sender, RoutedEventArgs e)
        {
            MapControl.ToggleDebugInterface(true);
            UpdateStatusTextBlock("🐛 Interface de debug activée");
        }

        private void OnDebugInterfaceUnchecked(object sender, RoutedEventArgs e)
        {
            MapControl.ToggleDebugInterface(false);
            UpdateStatusTextBlock("Interface de debug masquée");
        }

        // TEMPORAIRE: Bouton de test du TreeView
        private void OnTestTreeViewClick(object sender, RoutedEventArgs e)
        {
            IdentificationResults.TestWithSampleData();
            UpdateStatusTextBlock("🧪 Test TreeView avec données ESRI échantillon");
        }

        // Gestionnaires d'événements du MapControl
        private void OnMapStatusChanged(object sender, string status)
        {
            // Afficher tous les messages de statut dans le TextBlock simple
            UpdateStatusTextBlock(status);
        }
        
        private void OnMapClicked(object sender, MapClickEventArgs e)
        {
            UpdateStatusTextBlock($"📍 Clic carte: {e.Longitude:F4}, {e.Latitude:F4}");
        }

        /// <summary>
        /// Gestionnaire DÉDIÉ pour les résultats d'identification - SEULEMENT pour le TreeView
        /// </summary>
        private void OnIdentificationResultsReceived(object sender, string identificationData)
        {
            try
            {
                // Log pour debug
                System.Diagnostics.Debug.WriteLine($"DEBUG: Reçu données identification: {identificationData}");
                
                // Afficher SEULEMENT dans le TreeView dédié
                IdentificationResults.DisplayResults(identificationData);
                
                // Message de statut séparé
                UpdateStatusTextBlock("🔍 Résultats d'identification reçus et affichés");
            }
            catch (Exception ex)
            {
                UpdateStatusTextBlock($"❌ Erreur affichage résultats: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"DEBUG: Erreur identification: {ex}");
            }
        }

        /// <summary>
        /// Méthode simple pour mettre à jour le TextBlock de statut
        /// </summary>
        private void UpdateStatusTextBlock(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            var newMessage = $"[{timestamp}] {message}";
            
            // Ajouter au début et garder les 10 derniers messages
            var currentText = StatusMessagesTextBlock.Text;
            var lines = currentText.Split('\n').ToList();
            
            lines.Insert(0, newMessage);
            
            // Garder seulement les 10 derniers messages
            if (lines.Count > 10)
            {
                lines = lines.Take(10).ToList();
            }
            
            StatusMessagesTextBlock.Text = string.Join("\n", lines);
        }
    }
}
