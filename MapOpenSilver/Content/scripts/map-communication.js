/**
 * ESRI Map Control - JavaScript Communication Layer
 * Gestion de la communication HTTP Bridge et des fonctionnalités cartographiques
 */

// Configuration et variables globales
const MAP_CONFIG = {
    center: [46.8, -71.2],
    zoom: 10,
    httpPort: 8081,
    httpPollingInterval: 2000, // Augmenter à 2 secondes au lieu de 500ms
    identifyTolerance: 5
};

// Variables d'état
let map = null;
let eeeLayer = null;
let httpStatus = null;
let isPolling = false;
let identifyMode = false;
let identifyResultsLayer = null; // Nouvelle couche pour les résultats d'identification

/**
 * Initialisation principale
 */
document.addEventListener('DOMContentLoaded', function() {
    httpStatus = document.getElementById('httpStatus');
    initializeMap();
    logStatus('?? Interface de communication chargée');
    
    // Auto-test de connexion après 2 secondes
    setTimeout(testConnection, 2000);
});

/**
 * Utilitaires de logging
 */
function logStatus(message) {
    console.log(message);
    
    if (httpStatus) {
        const time = new Date().toLocaleTimeString();
        httpStatus.innerHTML = `${time}: ${message}<br>` + httpStatus.innerHTML;
        
        // Garder seulement les 15 derniers messages
        const lines = httpStatus.innerHTML.split('<br>');
        if (lines.length > 15) {
            httpStatus.innerHTML = lines.slice(0, 15).join('<br>');
        }
    }
}

/**
 * Initialisation de la carte Leaflet
 */
function initializeMap() {
    logStatus('?? Initialisation Leaflet...');
    
    // Créer la carte centrée sur Québec
    map = L.map('map').setView(MAP_CONFIG.center, MAP_CONFIG.zoom);

    // Ajouter OpenStreetMap
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        attribution: '&copy; OpenStreetMap contributors'
    }).addTo(map);

    // Marqueur Québec
    L.marker([46.8139, -71.2076])
        .addTo(map)
        .bindPopup('<h3>Ville de Québec</h3><p>Communication HTTP</p>');
    
    // Gestion des clics sur la carte
    map.on('click', handleMapClick);
    
    logStatus('? Carte initialisée');
}

/**
 * Gestion des clics sur la carte
 */
function handleMapClick(e) {
    const lat = e.latlng.lat;
    const lng = e.latlng.lng;
    
    if (identifyMode) {
        // Mode identification : lancer l'identification
        const containerPoint = map.latLngToContainerPoint(e.latlng);
        identifyAtPoint(e.latlng, containerPoint);
    } else {
        // Mode normal : juste logger
        logStatus(`?? Clic: ${lat.toFixed(4)}, ${lng.toFixed(4)}`);
    }
}

/**
 * Contrôle de l'interface de debug
 */
function toggleDebugInterface(visible) {
    const debugInterface = document.getElementById('httpTest');
    if (debugInterface) {
        debugInterface.style.display = visible ? 'block' : 'none';
        logStatus(visible ? '??? Interface debug affichée' : '?? Interface debug masquée');
    }
}

// Exposer globalement
window.toggleDebugInterface = toggleDebugInterface;

/**
 * Mode identification
 */
function enableIdentifyMode(enabled) {
    identifyMode = enabled;
    
    if (enabled) {
        logStatus('?? Mode identification activé - Cliquez sur la carte');
        map.getContainer().style.cursor = 'crosshair';
    } else {
        logStatus('?? Mode identification désactivé');
        map.getContainer().style.cursor = '';
        
        // Effacer les résultats d'identification quand on désactive le mode
        clearIdentifyResults();
    }
}

/**
 * Identification ESRI au point cliqué
 */
async function identifyAtPoint(latlng, pixelPoint) {
    try {
        logStatus(`?? Identification: ${latlng.lat.toFixed(4)}, ${latlng.lng.toFixed(4)}`);
        
        if (!eeeLayer) {
            logStatus('? Aucune couche EEE active pour identification');
            return;
        }
        
        // Effacer les résultats précédents de la carte
        clearIdentifyResults();
        
        // Utiliser le plugin ESRI Leaflet pour l'identification
        const identifyService = L.esri.identifyFeatures({
            url: 'https://geo.environnement.gouv.qc.ca/donnees/rest/services/Biodiversite/EEE/MapServer'
        });
        
        identifyService
            .on(map)
            .at(latlng)
            .tolerance(MAP_CONFIG.identifyTolerance)
            .layers('all')
            .run(function (error, featureCollection) {
                if (error) {
                    logStatus('? Erreur identification: ' + error.message);
                    return;
                }
                
                const featureCount = featureCollection.features ? featureCollection.features.length : 0;
                logStatus(`? Identification: ${featureCount} élément(s) trouvé(s)`);
                
                // Afficher les résultats sur la carte
                if (featureCount > 0) {
                    displayIdentifyResultsOnMap(featureCollection);
                }
                
                // Envoyer les résultats vers C# pour le TreeView
                sendIdentifyResultsToCs({
                    point: { lat: latlng.lat, lng: latlng.lng },
                    featureCount: featureCount,
                    features: featureCollection.features || [],
                    timestamp: new Date().toISOString()
                });
            });
            
    } catch (error) {
        logStatus('? Erreur identification: ' + error.message);
    }
}

/**
 * Affiche les résultats d'identification sur la carte
 */
function displayIdentifyResultsOnMap(featureCollection) {
    try {
        logStatus('??? Affichage des résultats sur la carte...');
        
        // Créer une nouvelle couche pour les résultats
        identifyResultsLayer = L.geoJSON(featureCollection, {
            style: function(feature) {
                return {
                    color: '#ff6b35',        // Orange vif
                    weight: 3,
                    opacity: 0.8,
                    fillColor: '#ff6b35',
                    fillOpacity: 0.3
                };
            },
            pointToLayer: function(feature, latlng) {
                // Pour les points, créer un cercle coloré
                return L.circleMarker(latlng, {
                    radius: 8,
                    color: '#ff6b35',
                    weight: 3,
                    opacity: 0.8,
                    fillColor: '#ffab35',
                    fillOpacity: 0.6
                });
            },
            onEachFeature: function(feature, layer) {
                // Ajouter un popup avec les informations principales
                if (feature.properties) {
                    const props = feature.properties;
                    let popupContent = '<div style="max-width: 300px;">';
                    
                    // Titre avec nom d'espèce
                    if (props['Nom français de l\'espèce']) {
                        popupContent += `<h4 style="margin: 0 0 10px 0; color: #ff6b35;">?? ${props['Nom français de l\'espèce']}</h4>`;
                    }
                    
                    // Informations clés
                    if (props['No de l\'observation']) {
                        popupContent += `<p><strong>?? Observation:</strong> #${props['No de l\'observation']}</p>`;
                    }
                    if (props['Date de l\'observation']) {
                        popupContent += `<p><strong>?? Date:</strong> ${props['Date de l\'observation']}</p>`;
                    }
                    if (props['Nom latin de l\'espèce']) {
                        popupContent += `<p><strong>?? Nom latin:</strong> <em>${props['Nom latin de l\'espèce']}</em></p>`;
                    }
                    if (props['Superficie (m²)'] && props['Superficie (m²)'] !== 'Null') {
                        popupContent += `<p><strong>?? Superficie:</strong> ${props['Superficie (m²)']} m²</p>`;
                    }
                    
                    popupContent += '</div>';
                    layer.bindPopup(popupContent);
                }
                
                // Effet de survol
                layer.on('mouseover', function(e) {
                    layer.setStyle({
                        weight: 5,
                        opacity: 1.0,
                        fillOpacity: 0.7
                    });
                });
                
                layer.on('mouseout', function(e) {
                    identifyResultsLayer.resetStyle(layer);
                });
            }
        });
        
        // Ajouter la couche à la carte
        identifyResultsLayer.addTo(map);
        
        // Zoomer sur les résultats si il y en a plusieurs
        if (featureCollection.features.length > 1) {
            map.fitBounds(identifyResultsLayer.getBounds(), {
                padding: [20, 20],
                maxZoom: 15
            });
        }
        
        logStatus(`? ${featureCollection.features.length} résultat(s) affiché(s) sur la carte`);
        
    } catch (error) {
        logStatus('? Erreur affichage résultats: ' + error.message);
    }
}

/**
 * Efface les résultats d'identification précédents de la carte
 */
function clearIdentifyResults() {
    if (identifyResultsLayer) {
        map.removeLayer(identifyResultsLayer);
        identifyResultsLayer = null;
        logStatus('??? Résultats précédents effacés de la carte');
    }
}

/**
 * Gestion de la couche EEE
 */
function toggleEeeLayer(visible) {
    logStatus('?? Toggle EEE: ' + visible);
    
    try {
        if (visible) {
            if (!eeeLayer) {
                logStatus('?? Création couche EEE...');
                
                eeeLayer = L.esri.dynamicMapLayer({
                    url: 'https://geo.environnement.gouv.qc.ca/donnees/rest/services/Biodiversite/EEE/MapServer',
                    opacity: 0.8,
                    f: 'image'
                });
                
                eeeLayer.on('load', function() {
                    logStatus('? Couche EEE chargée');
                });
                
                eeeLayer.on('error', function(error) {
                    logStatus('? Erreur EEE: ' + error.message);
                });
            }
            
            if (!map.hasLayer(eeeLayer)) {
                map.addLayer(eeeLayer);
                logStatus('?? Couche EEE ajoutée');
            }
        } else {
            if (eeeLayer && map.hasLayer(eeeLayer)) {
                map.removeLayer(eeeLayer);
                logStatus('??? Couche EEE supprimée');
            }
        }
    } catch (error) {
        logStatus('? Erreur toggle EEE: ' + error.message);
    }
}

/**
 * Navigation
 */
function zoomToQuebec() {
    if (map) {
        map.setView(MAP_CONFIG.center, MAP_CONFIG.zoom);
        logStatus('?? Zoom Québec exécuté');
    }
}

/**
 * Communication HTTP avec C#
 */

// Test de connexion HTTP
async function testConnection() {
    try {
        logStatus('?? Test de connexion HTTP...');
        const response = await fetch(`http://localhost:${MAP_CONFIG.httpPort}/cs-to-js`);
        if (response.ok) {
            logStatus('? HTTP Bridge accessible !');
            startPolling();
        } else {
            logStatus('? HTTP Bridge non accessible: ' + response.status);
        }
    } catch (error) {
        logStatus('? Erreur connexion: ' + error.message);
    }
}

// Envoi générique vers C#
async function sendToCs(data) {
    try {
        const response = await fetch(`http://localhost:${MAP_CONFIG.httpPort}/js-to-cs`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });
        
        if (response.ok) {
            logStatus('?? Envoyé vers C#: ' + JSON.stringify(data).substring(0, 50));
        } else {
            logStatus('? Erreur envoi: ' + response.status);
        }
    } catch (error) {
        logStatus('? Erreur réseau: ' + error.message);
    }
}

// Fonctions de test spécifiques
async function sendHelloWorld() {
    await sendToCs({ 
        message: 'Hello World from JavaScript HTTP!', 
        timestamp: new Date().toISOString() 
    });
}

async function sendToggleEee() {
    const visible = !eeeLayer || !map.hasLayer(eeeLayer);
    await sendToCs({ 
        action: 'toggleEee', 
        visible: visible, 
        timestamp: new Date().toISOString() 
    });
    
    // Exécuter localement aussi
    toggleEeeLayer(visible);
}

async function sendZoomQuebec() {
    await sendToCs({ 
        action: 'zoomToQuebec', 
        timestamp: new Date().toISOString() 
    });
    
    // Exécuter localement aussi
    zoomToQuebec();
}

async function sendIdentifyResultsToCs(results) {
    // Log pour debug - affichage complet des données
    logStatus('?? Envoi résultats vers C#: ' + results.featureCount + ' feature(s)');
    console.log('Identify Results COMPLET:', results);
    console.log('Features array:', results.features);
    
    // Structure exacte envoyée vers C#
    const dataToSend = { 
        action: 'identifyResults', 
        results: results,
        summary: `${results.featureCount} élément(s) identifié(s)`,
        timestamp: new Date().toISOString()
    };
    
    console.log('Data envoyée vers C#:', dataToSend);
    
    await sendToCs(dataToSend);
}

// Traitement des commandes reçues de C#
function processCommandFromCs(command) {
    logStatus(`?? Traitement commande C#: ${command.action}`);
    
    switch (command.action) {
        case 'toggleEee':
            logStatus('?? Exécution Toggle EEE depuis C#: ' + command.visible);
            toggleEeeLayer(command.visible);
            break;
            
        case 'zoomToQuebec':
            logStatus('?? Exécution Zoom Québec depuis C#');
            zoomToQuebec();
            break;
            
        case 'test':
            logStatus('?? Test reçu de C#: ' + command.message);
            logStatus('? Communication C# ? JS fonctionne !');
            break;
            
        case 'toggleDebug':
            logStatus('?? Toggle debug depuis C#: ' + command.visible);
            toggleDebugInterface(command.visible);
            break;
            
        case 'enableIdentify':
            logStatus('?? Mode identification depuis C#: ' + command.enabled);
            enableIdentifyMode(command.enabled);
            break;
            
        default:
            logStatus('? Commande inconnue de C#: ' + command.action);
    }
}

// Polling des messages depuis C#
async function pollFromCs() {
    // Ne faire le polling que si on est vraiment connecté
    if (!isPolling) return;
    
    try {
        const response = await fetch(`http://localhost:${MAP_CONFIG.httpPort}/cs-to-js`);
        if (response.ok) {
            const data = await response.json();
            if (data.hasMessage) {
                logStatus('?? Reçu de C#: ' + data.message.substring(0, 60));
                
                // Traiter les commandes reçues de C#
                try {
                    const command = JSON.parse(data.message);
                    processCommandFromCs(command);
                } catch (parseError) {
                    // Pas une commande JSON, juste un message
                    logStatus('?? Message C#: ' + data.message.substring(0, 40));
                }
            }
        }
    } catch (error) {
        // En cas d'erreur de connexion, arrêter le polling temporairement
        logStatus('?? Erreur polling - Arrêt temporaire');
        isPolling = false;
        
        // Reprendre après 5 secondes
        setTimeout(() => {
            if (!isPolling) {
                logStatus('?? Reprise du polling après erreur');
                startPolling();
            }
        }, 5000);
    }
}

function startPolling() {
    if (!isPolling) {
        isPolling = true;
        logStatus(`?? Polling démarré (${MAP_CONFIG.httpPollingInterval}ms)`);
        
        // Utiliser setTimeout récursif au lieu de setInterval pour un meilleur contrôle
        const doPoll = () => {
            if (isPolling) {
                pollFromCs().finally(() => {
                    if (isPolling) {
                        setTimeout(doPoll, MAP_CONFIG.httpPollingInterval);
                    }
                });
            }
        };
        
        // Démarrer le premier poll
        setTimeout(doPoll, 1000); // Premier poll après 1 seconde
    }
}

// Utilitaires de l'interface de debug
function clearStatus() {
    if (httpStatus) {
        httpStatus.innerHTML = '';
    }
}

function openTestPage() {
    window.open(`http://localhost:${MAP_CONFIG.httpPort}/`, '_blank');
}