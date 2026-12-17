# Amartha — plan de travail (nom de code : constructs2)

Jeu à la première personne sous **s&box (Source 2), en C#**.
L'univers : la planète fictive **Amartha**, son **pôle Nord**, une époque équivalente à **2010**, un style **rétrofuturiste**.
Le reste de l'histoire (ton, lieu précis, rôle du joueur) est encore à écrire.

L'ancien projet Source 1 (`B:\repos\ProjetVenus`, nom « Venus », abandonné) sert d'**archive**. On y reprend les idées, les réglages trouvés en jeu et les ressources avec licences, pas le code C++.

## Vision

- **Un jeu autonome à part entière**, exporté depuis le moteur s&box (Source 2) : pas un jeu de la plateforme s&box. Il démarre sur son propre menu, sans rien d's&box autour.
- **Sortie sur Steam** visée, peut-être payante un jour.
- Il faut donc **tous les systèmes d'un jeu solo** : menu principal, pause, options, sauvegarde, chargement, sous-titres, crédits.

**À prévoir avant une sortie :**
- la licence d'export de Facepunch ;
- une page Steamworks avec un vrai App ID (l'App ID de test 480 sert en attendant) ;
- remplacer les modèles et vêtements par défaut d's&box, obligatoire pour un jeu autonome.

## Principes

- **On avance petit à petit :** un système à la fois, testé en jeu avant de passer au suivant.
- **On utilise d'abord ce que s&box fournit,** et on refait seulement ce qui manque.
- **Pas de HUD :** les interfaces sont dans le monde (façon Routine), les effets passent par la vue (vignette, flou, souffle).
- **Recherche avant de coder :** chercher l'existant, montrer liens et licences, attendre l'accord.
- **Pas d'images ni de sons générés :** des ressources trouvées en ligne (CC0 de préférence), téléchargées seulement après accord.

## Ce que devient chaque système de l'ancien projet

### Fourni par s&box : on l'utilise et on le règle

| Ancien système (Source 1) | Dans s&box |
|---|---|
| Mouvements HL2 (marche, saut, accroupi, échelles) | `PlayerController` (à personnaliser) |
| Touche Utiliser, point d'interaction | `PlayerController` (pressing) + `IPressable` |
| Triggers (`trigger_once`…), sorties/entrées Hammer | Colliders en trigger + `ITriggerListener`, Action Graph |
| Rendu deferred maison (lumières, ombres) | Lumières dynamiques et ombres natives |
| SSAO maison (SAO + passe détail) | `AmbientOcclusion` natif (à régler) |
| Brouillard de tempête | `VolumetricFogVolume` + brouillard natif |
| Sons Steam Audio + miniaudio branchés à la main | Audio Source 2 (Steam Audio intégré) |
| Sous-titres « close caption » | `SubtitlesGameObjectSystem` + `SubtitleTrack` (mot par mot, édités dans l'éditeur de sons) |
| Charnières, glissières des portes et tiroirs | `HingeJoint`, `SliderJoint` |
| IA, nœuds de déplacement | `NavMeshAgent` |
| Écrans VGUI dans le monde | `WorldPanel` (Razor) |
| Textes traduisibles | Localisation (`Language`) |
| Fichiers de config | `FileSystem.Data` + JSON |

### À refaire nous-mêmes en C#

| Système | Notes de l'ancien projet à reprendre |
|---|---|
| **Sauvegarde / chargement** | Rien d'intégré : composants « sauvegardables », fichier JSON dans `FileSystem.Data`, points de sauvegarde, petit logo qui tourne pendant la sauvegarde |
| **Affichage des sous-titres** | Le moteur sait quels mots sont dits ; à nous l'affichage (couleur par personnage, police) |
| **Course avec endurance** | Ralentit au lieu de bloquer ; les sauts coûtent de l'endurance ; effets sans HUD (vignette, bords flous, cœur, souffle) |
| **Se pencher (Q / E)** | Courbe douce, pas de tête à travers les murs, roulis |
| **Secousse (trauma)** | trauma² × bruit de Perlin |
| **Lampe façon Black Mesa** | Source tenue en bas à droite, retard sur la vue, faisceau qui converge vers le point visé, ombres |
| **Interactions façon Amnesia** | Prendre/porter (E maintenu), portes, tiroirs, leviers, planches, interrupteurs à la souris ; arme baissée pendant l'interaction |
| **Écran de chargement** | Barre blanche en bas, chapitre en haut à gauche, logo qui tourne |
| **Menu principal, options** | Sans Solo ni Succès ; options vidéo et touches |
| **Numéro de build** | En jeu et au menu, en orange |
| **Contrôle scripté du joueur** | Réveil couché, regarder un point, bloquer la caméra, ralentir |
| **Cycle jour / nuit** | Avec la nuit et le jour polaires |
| **Neige et tempête** | À refaire en mieux avec les outils de Source 2 : neige au sol, traces, chutes, blizzard, vent |
| **Sons dynamiques** | Réverbération selon la pièce, ambiances : vérifier d'abord ce que fait l'audio Source 2 |
| **Terminaux** | Win7, console BIOS/ASCII, écrans de porte, en `WorldPanel` |
| **Inventaire** | Écran d'inventaire, objets |
| **Bruit et discrétion, stress** | Prévus dans l'ancienne feuille de route |

### Abandonné (ancien univers ou propre à Source 1)

Station sur Vénus, `a1_arrival`, cryostase, caméra Instructor parlante, Infector, outil CND, projecteur vidéo VGUI, correctifs propres à Source 1 (mode lampe vue de dessus d'Alien Swarm, compilation des shaders `.fxc`, `vrad -both`, etc.).

## Étapes

1. **Organisation** *(en cours)* : dépôt, projet s&box qui se lance, ce plan, README pour les agents.
2. **Le joueur :** `PlayerController` personnalisé (vitesses, endurance, sauts, se pencher, secousse, lampe).
3. **Les interactions :** prendre, porter, lancer ; portes, tiroirs, leviers, boutons.
4. **Les systèmes de base :** sauvegarde, sous-titres, écran de chargement, menu et options, numéro de build.
5. **L'ambiance :** post-traitement, occlusion ambiante, brouillard, neige et tempête, jour/nuit polaire, sons.
6. **L'univers et la première map :** document de conception d'Amartha, puis première map dans Hammer.
7. **Plus tard :** terminaux, inventaire, bruit et discrétion, stress, ennemis.
