using System;
using System.IO;
using System.Reflection;

namespace MapOpenSilver.Services
{
    /// <summary>
    /// Helper pour charger les ressources embarquées (HTML, JS, CSS)
    /// </summary>
    public static class EmbeddedResourceHelper
    {
        /// <summary>
        /// Charge une ressource embarquée comme string
        /// </summary>
        /// <param name="resourcePath">Chemin de la ressource (ex: "Content.map-template.html")</param>
        /// <returns>Contenu de la ressource</returns>
        public static string LoadEmbeddedResource(string resourcePath)
        {
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                var fullResourceName = $"MapOpenSilver.{resourcePath}";
                
                using (var stream = assembly.GetManifestResourceStream(fullResourceName))
                {
                    if (stream == null)
                    {
                        throw new FileNotFoundException($"Ressource embarquée non trouvée: {fullResourceName}");
                    }
                    
                    using (var reader = new StreamReader(stream))
                    {
                        return reader.ReadToEnd();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Erreur lors du chargement de la ressource {resourcePath}: {ex.Message}", ex);
            }
        }
        
        /// <summary>
        /// Charge le template HTML principal avec injection de JavaScript
        /// </summary>
        /// <returns>HTML complet prêt à utiliser</returns>
        public static string LoadMapTemplate()
        {
            var htmlTemplate = LoadEmbeddedResource("Content.map-template.html");
            var jsContent = LoadEmbeddedResource("Content.scripts.map-communication.js");
            
            // Injecter le JavaScript directement dans le HTML pour éviter les problèmes de chemins
            var htmlWithJs = htmlTemplate.Replace(
                "<script src='./scripts/map-communication.js'></script>", 
                $"<script>\n{jsContent}\n</script>"
            );
            
            return htmlWithJs;
        }
        
        /// <summary>
        /// Liste toutes les ressources embarquées (pour debug)
        /// </summary>
        /// <returns>Liste des noms de ressources</returns>
        public static string[] ListEmbeddedResources()
        {
            var assembly = Assembly.GetExecutingAssembly();
            return assembly.GetManifestResourceNames();
        }
    }
}