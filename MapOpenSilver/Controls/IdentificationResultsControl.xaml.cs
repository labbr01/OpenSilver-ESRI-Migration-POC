using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Text.Json;

namespace MapOpenSilver.Controls
{
    public partial class IdentificationResultsControl : UserControl
    {
        public IdentificationResultsControl()
        {
            this.InitializeComponent();
        }

        /// <summary>
        /// Affiche les résultats d'identification dans le TreeView
        /// </summary>
        /// <param name="identificationData">Données JSON des résultats d'identification</param>
        public void DisplayResults(string identificationData)
        {
            try
            {
                // Debug : voir les premières lignes JSON reçues
                System.Diagnostics.Debug.WriteLine($"DEBUG JSON reçu (300 premiers chars): {identificationData.Substring(0, Math.Min(300, identificationData.Length))}");
                
                // Parser les données JSON
                var jsonDoc = JsonDocument.Parse(identificationData);
                
                // Structure attendue: {"action":"identifyResults", "results":{"featureCount":X, "features":[...]}}\n
                JsonElement resultsObject;
                if (jsonDoc.RootElement.TryGetProperty("results", out resultsObject))
                {
                    System.Diagnostics.Debug.WriteLine("DEBUG: Propriété 'results' trouvée");
                    
                    // Extraire featureCount
                    int featureCount = 0;
                    if (resultsObject.TryGetProperty("featureCount", out var countElement))
                    {
                        featureCount = countElement.GetInt32();
                        System.Diagnostics.Debug.WriteLine($"DEBUG: featureCount = {featureCount}");
                    }
                    
                    // Extraire le tableau features
                    if (resultsObject.TryGetProperty("features", out var featuresArray))
                    {
                        System.Diagnostics.Debug.WriteLine($"DEBUG: Tableau 'features' trouvé avec {featuresArray.GetArrayLength()} éléments");
                        
                        // Mettre à jour le résumé
                        SummaryTextBlock.Text = $"({featureCount} espèce(s) trouvée(s))";

                        if (featureCount == 0)
                        {
                            SummaryTextBlock.Text = "(Aucune espèce trouvée)";
                            var noResultItem = new TreeViewItemModel
                            {
                                Icon = "??",
                                Title = "Aucun résultat",
                                Value = "Aucune espèce envahissante trouvée à cet endroit",
                                FontWeight = FontWeights.Normal
                            };
                            ResultsTreeView.ItemsSource = new List<TreeViewItemModel> { noResultItem };
                            return;
                        }

                        // Créer la structure hiérarchique à partir des features Leaflet
                        var treeItems = CreateTreeFromLeafletFeatures(featuresArray);
                        
                        // Assigner au TreeView
                        ResultsTreeView.ItemsSource = treeItems;

                        // Expansion automatique
                        ExpandTreeViewAutomatically(treeItems);
                        
                        System.Diagnostics.Debug.WriteLine($"DEBUG: TreeView assigné avec {treeItems.Count} couches");
                    }
                    else
                    {
                        throw new Exception("Propriété 'features' non trouvée dans results");
                    }
                }
                else
                {
                    throw new Exception("Propriété 'results' non trouvée dans le JSON");
                }
            }
            catch (Exception ex)
            {
                // En cas d'erreur, afficher les détails
                SummaryTextBlock.Text = "(Erreur lors du traitement)";
                System.Diagnostics.Debug.WriteLine($"DEBUG Erreur: {ex}");
                
                var errorItem = new TreeViewItemModel
                {
                    Icon = "?",
                    Title = "Erreur de traitement",
                    Value = ex.Message,
                    FontWeight = FontWeights.Bold,
                    IsExpanded = true,
                    Children = new ObservableCollection<TreeViewItemModel>
                    {
                        new TreeViewItemModel
                        {
                            Icon = "??",
                            Title = "JSON reçu",
                            Value = identificationData.Length > 500 ? identificationData.Substring(0, 500) + "..." : identificationData,
                            FontWeight = FontWeights.Normal
                        }
                    }
                };
                
                ResultsTreeView.ItemsSource = new List<TreeViewItemModel> { errorItem };
            }
        }

        /// <summary>
        /// Crée l'arborescence à partir des features Leaflet (format GeoJSON-like)
        /// </summary>
        private List<TreeViewItemModel> CreateTreeFromLeafletFeatures(JsonElement featuresArray)
        {
            var treeItems = new List<TreeViewItemModel>();
            
            // Créer un nœud de couche unique (toutes les espèces ensemble)
            var layerNode = new TreeViewItemModel
            {
                Icon = "??",
                Title = "Espèces Exotiques Envahissantes",
                Value = $"({featuresArray.GetArrayLength()} observation(s))",
                FontWeight = FontWeights.Bold,
                IsExpanded = true,
                Children = new ObservableCollection<TreeViewItemModel>()
            };

            // Ajouter chaque feature
            foreach (var feature in featuresArray.EnumerateArray())
            {
                var observationNode = CreateObservationFromLeafletFeature(feature);
                layerNode.Children.Add(observationNode);
            }

            treeItems.Add(layerNode);
            return treeItems;
        }

        /// <summary>
        /// Crée un nœud d'observation à partir d'un feature Leaflet
        /// </summary>
        private TreeViewItemModel CreateObservationFromLeafletFeature(JsonElement feature)
        {
            // Dans le format Leaflet, les attributs sont dans "properties"
            if (!feature.TryGetProperty("properties", out var properties))
            {
                return new TreeViewItemModel
                {
                    Icon = "?",
                    Title = "Feature sans propriétés",
                    FontWeight = FontWeights.Normal
                };
            }

            // Extraire les informations principales
            var espece = "Espèce inconnue";
            var numeroObs = "";
            
            if (properties.TryGetProperty("Nom français de l'espèce", out var nomFrancais))
            {
                var nom = nomFrancais.GetString();
                if (!string.IsNullOrEmpty(nom) && nom != "Null")
                {
                    espece = nom;
                }
            }
            
            if (properties.TryGetProperty("No de l'observation", out var noObs))
            {
                numeroObs = $" (#{noObs.GetString()})";
            }

            var observationNode = new TreeViewItemModel
            {
                Icon = "??",
                Title = espece + numeroObs,
                FontWeight = FontWeights.Normal,
                IsExpanded = false,
                Children = new ObservableCollection<TreeViewItemModel>()
            };

            // Ajouter tous les attributs (properties)
            foreach (var property in properties.EnumerateObject())
            {
                var value = property.Value.ValueKind == JsonValueKind.Null ? "Non spécifié" : property.Value.GetString();
                
                var attrNode = new TreeViewItemModel
                {
                    Icon = GetAttributeIcon(property.Name),
                    Title = property.Name,
                    Value = value ?? "Non spécifié",
                    FontWeight = FontWeights.Normal
                };
                
                observationNode.Children.Add(attrNode);
            }

            return observationNode;
        }

        /// <summary>
        /// Génère un titre pour une observation
        /// </summary>
        private string GetObservationTitle(JsonElement result)
        {
            if (result.TryGetProperty("attributes", out var attributes))
            {
                // Chercher le nom français
                if (attributes.TryGetProperty("Nom français de l'espèce", out var nomFrancais))
                {
                    var nom = nomFrancais.GetString();
                    if (!string.IsNullOrEmpty(nom) && nom != "Null")
                    {
                        return nom;
                    }
                }
            }
            
            // Utiliser la valeur par défaut
            if (result.TryGetProperty("value", out var valueElement))
            {
                return $"Observation {valueElement.GetString()}";
            }
            
            return "Observation inconnue";
        }

        /// <summary>
        /// Extrait le nom de la couche
        /// </summary>
        private string GetLayerName(JsonElement result)
        {
            if (result.TryGetProperty("layerName", out var layerName))
            {
                return layerName.GetString() ?? "Couche inconnue";
            }
            
            if (result.TryGetProperty("layerId", out var layerId))
            {
                return $"Couche {layerId.GetInt32()}";
            }
            
            return "Couche inconnue";
        }
        
        /// <summary>
        /// Retourne une icône appropriée selon l'attribut
        /// </summary>
        private string GetAttributeIcon(string attributeName)
        {
            switch (attributeName.ToLower())
            {
                case "nom français de l'espèce":
                case "nom latin de l'espèce":
                case "code de l'espèce":
                    return "???";
                case "date de l'observation":
                    return "??";
                case "latitude":
                case "longitude":
                    return "??";
                case "superficie (m²)":
                case "nombre d'individus":
                    return "??";
                case "catégorie":
                    return "??";
                case "région administrative":
                case "nom de la région administrative":
                    return "???";
                default:
                    return "??";
            }
        }
        
        /// <summary>
        /// Retourne un nom d'attribut plus convivial
        /// </summary>
        private string GetFriendlyAttributeName(string attributeName)
        {
            // Les noms sont déjà en français et lisibles
            return attributeName;
        }

        /// <summary>
        /// Efface les résultats et affiche un message par défaut
        /// </summary>
        public void ClearResults()
        {
            SummaryTextBlock.Text = "";
            ResultsTreeView.ItemsSource = null;
            
            // Afficher un message d'aide
            var helpItem = new TreeViewItemModel
            {
                Icon = "??",
                Title = "Mode identification",
                Value = "Cliquez sur la carte pour identifier des éléments",
                FontWeight = FontWeights.Normal
            };
            ResultsTreeView.ItemsSource = new List<TreeViewItemModel> { helpItem };
        }

        /// <summary>
        /// Méthode de test pour valider le parsing avec des données Leaflet-ESRI réelles
        /// </summary>
        public void TestWithSampleData()
        {
            var sampleLeafletJson = @"{
                ""action"": ""identifyResults"",
                ""results"": {
                    ""point"": {""lat"": 46.8207372616496, ""lng"": -71.2301193148587},
                    ""featureCount"": 2,
                    ""features"": [
                        {
                            ""type"": ""Feature"",
                            ""geometry"": {
                                ""type"": ""Point"",
                                ""coordinates"": [-71.230119, 46.820737]
                            },
                            ""properties"": {
                                ""No de l'observation"": ""605"",
                                ""Date de l'observation"": ""2013-09-27"",
                                ""Catégorie"": ""Plantes émergentes"",
                                ""Code de l'espèce"": ""ALPIS"",
                                ""Nom français de l'espèce"": ""Alpiste roseau"",
                                ""Nom latin de l'espèce"": ""Phalaris arundinacea"",
                                ""Superficie (m²)"": ""6"",
                                ""Latitude"": ""46,820738"",
                                ""Longitude"": ""-71,230119"",
                                ""Région administrative"": ""Capitale-Nationale""
                            }
                        },
                        {
                            ""type"": ""Feature"",
                            ""properties"": {
                                ""No de l'observation"": ""1234"",
                                ""Nom français de l'espèce"": ""Roseau commun"",
                                ""Date de l'observation"": ""2021-08-15""
                            }
                        }
                    ]
                }
            }";
            
            System.Diagnostics.Debug.WriteLine("DEBUG: Test avec données Leaflet-ESRI échantillon");
            DisplayResults(sampleLeafletJson);
        }

        /// <summary>
        /// Expansion automatique selon les règles métier
        /// </summary>
        private void ExpandTreeViewAutomatically(List<TreeViewItemModel> treeItems)
        {
            if (treeItems.Count == 1)
            {
                // Une seule couche ? expansion au niveau features
                var layerNode = treeItems[0];
                layerNode.IsExpanded = true;

                if (layerNode.Children.Count == 1)
                {
                    // Un seul feature ? expansion au niveau attributs
                    layerNode.Children[0].IsExpanded = true;
                }
            }
            else
            {
                // Plusieurs couches ? expansion au niveau couches seulement
                foreach (var layerNode in treeItems)
                {
                    layerNode.IsExpanded = true;
                }
            }
        }
    }

    /// <summary>
    /// Modèle de données pour les éléments du TreeView
    /// </summary>
    public class TreeViewItemModel
    {
        public string Icon { get; set; } = "";
        public string Title { get; set; } = "";
        public string Value { get; set; } = "";
        public FontWeight FontWeight { get; set; } = FontWeights.Normal;
        public bool IsExpanded { get; set; } = false;
        public ObservableCollection<TreeViewItemModel> Children { get; set; } = new ObservableCollection<TreeViewItemModel>();
    }
}