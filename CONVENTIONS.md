# Conventions — constructs2 (Amartha)

## Noms

- **Tout en anglais** : code, composants, fichiers, commandes console, actions de touches.
- **C#** : classes, composants et méthodes en `PascalCase`, champs privés en `_camelCase`, un type principal par fichier, fichier nommé comme le type (`PlayerStamina.cs`). Pas de préfixe de projet.
- **Assets** : dossiers et fichiers en `snake_case` (`door_metal_01.vmdl`, `lights_on_big.sound`).
- **Commandes console et réglages** : `snake_case`, groupés par thème (`stamina_run_time`, `lean_dist`, `flashlight_lag`).
- **Actions de touches** (ProjectSettings/Input.config) : `PascalCase` (`LeanLeft`, `Flashlight`).

## Dossiers

```
Code/
  Player/        mouvements, caméra, endurance, se pencher, lampe
  Interaction/   prendre, porter, portes, tiroirs, leviers, boutons
  Systems/       sauvegarde, sous-titres, chargement, réglages du jeu
  UI/            menus, écrans dans le monde (Razor)
  World/         météo, jour/nuit, ambiances, sons du monde
  Debug/         outils de test et de mise au point
Editor/          outils d'éditeur
Assets/
  scenes/        scènes (.scene), dont la scène de démarrage
  maps/          maps Hammer (.vmap), dont gym/ (map d'essai)
  prefabs/
  materials/  models/  sounds/  textures/  ui/  fonts/
ProjectSettings/ réglages du projet (touches, collisions…)
```

## Règles

- Une fonction = un composant ou un système clair, réglable depuis l'inspecteur (`[Property]`) et, si utile, par commande console.
- Les valeurs trouvées en jeu dans l'ancien projet Source 1 servent de valeurs par défaut quand elles existent.
- Chaque ressource venue d'Internet a sa licence notée dans `LICENSES.md`.
- Pas de HUD : interfaces dans le monde, effets dans la vue.
- Commits : `Build N : phrase courte`, poussés sur GitHub à chaque build.
