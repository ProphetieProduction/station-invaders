# Chimie de la glue — café et électricité (T-000820)

Station Invaders · PICO Space Program · scripts dans `Unity/Assets/Scripts/Chemistry/`.
Source de conception : `Docs/station-invaders-level-design.md` v3, sections 9.5 et 9.6 (fait foi).

## Café

La glue absorbe le café quand elle touche la surface d'une source (`CoffeeSource` : tasse d'environ 12 cm, goutte, réservoir de `Prop_CoffeeStation`).

- **Volume** : la glue grossit légèrement, échelle linéaire **+20 %** (`coffeeVolumeScale`). Le volume revient à la normale en 30 s (`volumeDurationSeconds`).
- **Boost** : multiplicateur de vitesse **×1,5** à plein boost (`coffeeBoostMultiplier`), qui redescend à ×1 en **15 s** (`boostDurationSeconds`).
- **Flaques** : tant qu'il reste du café, la glue laisse une flaque (`Prop_CoffeePuddle`, rayon 0,05 m, donc environ 0,10 m de large) tous les 0,14 m parcourus, derrière elle. Au plus **6 flaques** vivantes (budget PICO OS 6) ; la plus ancienne est recyclée. Une flaque sèche en 90 s.
- **Drainage** : être dans une flaque retire 0,45 de boost par seconde, en plus de la baisse naturelle (1/15 par seconde). Chaque flaque déposée coûte aussi 0,03 de boost.

Valeurs publiques sur `GlueChemistry` : `Coffee01`, `Boost01`, `VolumeScale`, `SpeedMultiplier`, `InsidePuddle`, `PuddlesDropped`, `BoostDrainedByPuddles`.

### Interface publique des flaques

Les autres systèmes, dont le robot nettoyeur magnétique (T-000821), lisent seulement la liste des flaques :

- `ICoffeePuddle` : `Position`, `SurfaceNormal`, `Radius`, `Amount01`, `IsActive`, `Transform`, `Contains(point)`, `Clean()`.
- `CoffeePuddleRegistry.ActivePuddles` : liste en lecture seule, la plus ancienne d'abord.
- `CoffeePuddleRegistry.Count`, `FindNearest(point, maxDistance)`, `IsInsideAnyPuddle(point)`.
- Événements `PuddleAdded` et `PuddleRemoved`.

## Électricité

- `Prop_ElecNode` (`ElecNode`) : panneau, câble ou contact de rack. Au contact, la glue se charge comme un petit condensateur : de 0 à 1 en **2,5 s** (`chargeSeconds`).
- La charge fuit lentement : une charge pleine tient environ **25 s** (`chargeHoldSeconds`).
- `ChargeReceiver` : serrure, panneau d'accès ou appareil à court-circuiter. La glue chargée s'y décharge en le touchant (ou par `GlueChemistry.TryDischarge()`). Si la charge atteint `requiredCharge` (0,6), le récepteur est déclenché.
- `LockedDoor` : porte verrouillée de test. Une décharge suffisante la déverrouille et le panneau coulisse.
- `GlueChargeCrackle` : petit crépitement dans le corps de la glue tant qu'elle est chargée, avec un éclair à la décharge.

Valeurs publiques : `Charge01`, `IsCharging`, `HasCharge`, `DischargeCount`, `Crackle01`, événement `Discharged`.

## Lien avec la locomotion

`GlueChemistry.SpeedMultiplier` est la valeur à lire. Si `GlueSurfaceLocomotion` (T-000817) est sur le même objet, son champ public `speedMultiplier` est piloté d'ici par réflexion, seulement pendant le boost, sans modifier les fichiers de cette tâche. À l'assemblage (T-000825), si un autre système écrit aussi ce champ, les multiplicateurs devront être combinés.

## Scène de test

`Unity/Assets/Scenes/ChemistryTest.unity` : `Glue` (6 cm), `Prop_CoffeeCup` avec une goutte à hauteur de glue, `Prop_ElecNode`, `Door_Locked`, sol, mur, lumière chaude côté baie.

Au clavier : flèches ou WASD pour déplacer la glue, E pour décharger. Ouvrir la scène et lancer Play.

Reconstruction :

```
Unity.exe -batchmode -quit -projectPath Unity -executeMethod ChemistryTestSceneBuilder.Build
```

## Vérification

```
Unity.exe -batchmode -projectPath Unity -executeMethod ChemistryCheckLauncher.Run -chemistryCheck -logFile Logs/chemistry-check.log
```

Rapport : `Unity/Library/ChemistryCheck/chemistry-check-report.txt`, captures dans le même dossier. Code de sortie 0 = PASS, 3 = échec.

Résultat obtenu (Unity 6000.3.31f1, mode Play en batchmode) : **PASS**, compilation sans erreur ni avertissement.

- avant le café : volume 1,000, multiplicateur de vitesse 1,000, porte verrouillée, aucune flaque ;
- café absorbé : volume 1,199, boost 1,494 ;
- 4 flaques laissées derrière la glue, au plus 6, lisibles par `CoffeePuddleRegistry` ;
- perte de boost en 1 s : 0,067 hors flaque, 0,207 dans une flaque (0,180 drainé par la flaque) ;
- charge accumulée sur `Prop_ElecNode` : 0,950, porte encore verrouillée ;
- décharge dans la serrure, porte déverrouillée puis ouverte, charge retombée à 0,000.

Non vérifié ici : rendu sur casque ou émulateur PICO, sons du café et de la charge.

## Hors périmètre

IA et rondes du robot nettoyeur magnétique, locomotion VR, vessie de flottaison, assemblage de la scène principale.
