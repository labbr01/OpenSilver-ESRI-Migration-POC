using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MapOpenSilver.Services
{
    /// <summary>
    /// Wrapper pour les services REST ESRI ArcGIS Server
    /// Supporte Export Map et Query (extensible pour d'autres services)
    /// </summary>
    public class EsriRestService
    {
        private readonly string _baseUrl;

        public EsriRestService(string mapServerUrl)
        {
            _baseUrl = mapServerUrl.TrimEnd('/');
        }

        /// <summary>
        /// Génère une URL pour l'export d'une carte (Export Map)
        /// </summary>
        /// <param name="bbox">Bounding box [minX, minY, maxX, maxY]</param>
        /// <param name="width">Largeur en pixels</param>
        /// <param name="height">Hauteur en pixels</param>
        /// <param name="spatialReference">SRID (ex: 4326 pour WGS84)</param>
        /// <param name="format">Format de l'image (png, png32, jpg)</param>
        /// <param name="transparent">Image transparente</param>
        /// <returns>URL complète pour l'export</returns>
        public string GetExportMapUrl(double[] bbox, int width, int height, 
                                    int spatialReference = 4326, 
                                    string format = "png32", 
                                    bool transparent = true)
        {
            if (bbox == null || bbox.Length != 4)
                throw new ArgumentException("bbox doit contenir [minX, minY, maxX, maxY]");

            var bboxStr = $"{bbox[0]},{bbox[1]},{bbox[2]},{bbox[3]}";

            var parameters = new Dictionary<string, string>
            {
                ["bbox"] = bboxStr,
                ["size"] = $"{width},{height}",
                ["format"] = format,
                ["transparent"] = transparent.ToString().ToLower(),
                ["bboxSR"] = spatialReference.ToString(),
                ["imageSR"] = spatialReference.ToString(),
                ["f"] = "image"
            };

            var queryString = string.Join("&", 
                parameters.Select(kvp => $"{kvp.Key}={Uri.EscapeDataString(kvp.Value)}"));

            return $"{_baseUrl}/export?{queryString}";
        }

        /// <summary>
        /// Génère une URL pour une requête Query (Identify)
        /// TODO: À implémenter dans la prochaine étape
        /// </summary>
        /// <param name="geometry">Géométrie de la requête (point, polygon)</param>
        /// <param name="spatialReference">SRID</param>
        /// <param name="layers">Couches à interroger</param>
        /// <returns>URL pour la requête</returns>
        public string GetQueryUrl(string geometry, int spatialReference = 4326, string layers = "all")
        {
            // TODO: Implémenter dans la prochaine étape pour l'identification
            throw new NotImplementedException("Query sera implémenté dans la prochaine étape");
        }

        /// <summary>
        /// Convertit des coordonnées Web Mercator (MapLibre) vers WGS84
        /// </summary>
        public static double[] WebMercatorToWgs84(double[] webMercatorBbox)
        {
            const double earthRadius = 6378137.0;
            const double originShift = Math.PI * earthRadius;

            double[] wgs84Bbox = new double[4];
            
            // minX, minY
            wgs84Bbox[0] = (webMercatorBbox[0] / originShift) * 180.0;
            wgs84Bbox[1] = (webMercatorBbox[1] / originShift) * 180.0;
            wgs84Bbox[1] = 180.0 / Math.PI * (2.0 * Math.Atan(Math.Exp(wgs84Bbox[1] * Math.PI / 180.0)) - Math.PI / 2.0);

            // maxX, maxY  
            wgs84Bbox[2] = (webMercatorBbox[2] / originShift) * 180.0;
            wgs84Bbox[3] = (webMercatorBbox[3] / originShift) * 180.0;
            wgs84Bbox[3] = 180.0 / Math.PI * (2.0 * Math.Atan(Math.Exp(wgs84Bbox[3] * Math.PI / 180.0)) - Math.PI / 2.0);

            return wgs84Bbox;
        }
    }
}