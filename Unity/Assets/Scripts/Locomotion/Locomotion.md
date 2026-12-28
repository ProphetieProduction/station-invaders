# Locomotion VR de la glue — déplacement doux en surface et lancers

*Station Invaders · PICO Space Program · tâche T-000817 (morceau pico:sys-locomotion-vr)*
*Source de conception : `Docs/station-invaders-level-design.md` v3, §9.4 et §11 (fait foi), `Docs/BRIEF.md` (caméra, confort), `Docs/station-invaders-astra-blender-prompt.md` (palette), ref-04 (forme et matière de la glue), ref-06 (glue taille œuf), ref-03 (vue depuis le plafond).*

## Principe

La glue de 6 cm se déplace lentement et doucement, collée aux sols, aux murs et aux plafonds
(adhérence 360°). Pour traverser la nef, elle se lance : on maintient le bouton pour charger,
on relâche pour partir dans la direction visée, et elle se recolle à la première surface touchée.
La caméra est à hauteur des yeux de la glue, à environ 5 cm de la surface.

- **Au contact** : croisière 0,15 m/s, accélération douce 0,35 m/s² (départs et arrêts sans secousse).
  En poussant contre un mur, la glue monte du sol sur le mur, puis du mur au plafond.
  En passant un rebord (arête convexe), elle contourne l'arête et reste collée.
- **Lancers** : petit bond 0,6 m/s sans charge, jusqu'au grand lancer 4,5 m/s après 1,2 s de charge
  (valeurs du §11 ; la charge est continue entre les deux). Gravité réglée à 2,4 m/s² pour qu'un grand
  lancer à 45° porte environ 8,5 m (conception : 7 à 10 m). Le départ garde toujours une composante
  qui quitte la surface. Aucune rotation artificielle de la caméra pendant le vol.
- **Recollage** : à l'atterrissage, l'orientation du corps rejoint celle de la nouvelle surface en 0,7 s.

## Scripts (`Unity/Assets/Scripts/Locomotion/`)

| Fichier | Rôle |
|---|---|
| `GlueSurfaceLocomotion.cs` | États Attaché / En vol / Recollage, reptation sur la surface, montée des arêtes concaves, contournement des arêtes convexes, lancers chargés, rotation par crans, plafond de vitesse de réalignement. |
| `GlueLocomotionInput.cs` | Lit les manettes PICO (Input System, dispositions XR) et, sans manette active, le clavier et la souris. Produit une intention commune. |
| `GlueComfort.cs` | Vignette de confort (pendant les lancers, le recollage, les crans et la charge) ; `GlueDesktopView` place la caméra aux yeux de la glue hors casque. |
| `Resources/ComfortVignette.shader` | Shader URP de la vignette, placé dans `Resources` pour être inclus dans la build Android. |
| `LocomotionSelfTest.cs` | Vérification automatique sans casque (voir plus bas). |
| `Materials/` | Matériaux de la scène de test (palette du level design : émail, graphite, acier, ivoire, glue aqua-menthe). |
| `Editor/LocomotionTestSetup.cs` | Construit `LocomotionTest` (`BuildScene`) et une APK Android de test (`BuildAndroid`). |
| `Editor/LocomotionTestLauncher.cs` | Ouvre `LocomotionTest` et passe en mode Play pour la vérification automatique. |

Le `speedMultiplier` de `GlueSurfaceLocomotion` est laissé à 1 : le boost du café appartient à la tâche chimie.

## Contrôles PICO

| Action | Manette |
|---|---|
| Se déplacer sur la surface (relatif au regard) | Stick gauche |
| Rotation par crans de 30° (ou rotation douce si `snapTurn` est désactivé) | Stick droit, gauche / droite (impulsion ; revient au centre pour réarmer) |
| Charger un lancer | Maintenir la gâchette droite ou gauche (ou la prise de la manette droite) |
| Lancer | Relâcher ; direction = orientation de la manette droite |

## Repli clavier / souris (éditeur Unity, émulateur sans manette)

| Action | Touche |
|---|---|
| Se déplacer | ZQSD / WASD ou flèches |
| Rotation par crans de 30° | Q (gauche), E (droite) |
| Regarder autour | Bouton droit de la souris + déplacement |
| Charger puis lancer | Maintenir Espace ou le bouton gauche de la souris, puis relâcher ; direction = regard |
| Recentrer le cap sur le regard | R |

## Réglages de confort

| Réglage | Défaut | Effet |
|---|---|---|
| `snapTurn` | activé | Rotation par crans plutôt que continue. |
| `snapAngle` | 30° | Angle d'un cran. |
| `snapDuration` | 0,12 s | Le cran est étalé sur plusieurs images (environ 3,5° par image à 72 Hz), jamais un saut d'une seule image. |
| `smoothTurnSpeed` | 45°/s | Vitesse de rotation douce si les crans sont désactivés. |
| `maxRealignSpeed` | 75°/s | Vitesse maximale de réalignement du corps (donc de la vue) vers une nouvelle surface, crans exclus. |
| `reattachBlendSeconds` | 0,7 s | Durée du réalignement doux après un lancer. |
| `crawlSpeed`, `crawlAcceleration` | 0,15 m/s, 0,35 m/s² | Déplacement lent et doux. |
| `eyeHeight` | 0,05 m | Hauteur des yeux au-dessus de la surface (conception : 4 à 6 cm). |
| Plan de coupe proche | 0,005 m | Réglé au démarrage (conception : environ 0,5 cm). |
| `vignetteEnabled`, `flightVignette`, `snapVignette`, `chargeVignette` | oui, 0,75, 0,45, 0,20 | Vignette de confort. |

## Scène de test

`Unity/Assets/Scenes/LocomotionTest.unity` : salle simple avec sol, murs, plafond, rampe, pilier,
plateforme-perchoir (arêtes convexes), silhouette humaine de 1,75 m pour l'échelle, et `Glue_Player`
(corps de 6 cm, XR Origin enfant, caméra aux yeux de la glue).

Reconstruction :
```
Unity.exe -batchmode -quit -projectPath Unity -executeMethod LocomotionTestSetup.BuildScene
```

## Test dans l'éditeur ou l'émulateur PICO, sans casque

1. Dans Unity 6, ouvrir `Assets/Scenes/LocomotionTest.unity` et lancer le mode Play.
2. Jouer au clavier et à la souris (tableau ci-dessus) : avancer vers le mur du fond, monter le mur,
   continuer jusqu'au plafond ; charger un lancer avec Espace et le relâcher pour traverser la salle.
3. Pour l'émulateur PICO OS 6 : construire l'APK de test, l'installer dans l'émulateur, et utiliser le
   repli clavier / souris si aucune manette n'est simulée :
```
Unity.exe -batchmode -quit -projectPath Unity -executeMethod LocomotionTestSetup.BuildAndroid
adb install -r Unity/Builds/LocomotionTest.apk
```

Vérification automatique (mode Play en batchmode, pilote la glue avec des entrées simulées,
écrit un rapport et des captures, puis quitte) :
```
$env:GLUE_LOCO_TEST='1'; $env:GLUE_LOCO_OUT='<dossier de sortie>'
Unity.exe -batchmode -projectPath Unity -executeMethod LocomotionTestLauncher.Run -logFile <journal>
```

## Résultat obtenu (Unity 6000.3.31f1, mode Play en batchmode, XR inactif)

- compilation sans erreur ;
- sol : 0,452 m parcourus en 3 s, vitesse maximale 0,150 m/s, toujours collée au sol ;
- mur : la glue monte du sol sur le mur et progresse vers le haut, normale vers −Z ;
- plafond : passage du mur au plafond, collée (normale vers −Y), 0,375 m parcourus au plafond, le haut du corps suit la normale du plafond ;
- grand lancer : 4,50 m/s, sommet 2,12 m, vol 1,56 s, portée 4,93 m, recollée au mur ;
- petit bond sans charge : 0,60 m/s, recollée ; lancer vers le mur : finit collée à une surface ;
- rebord convexe de la plateforme : contourné, sans chute ;
- cran : 30,0° en 8 images, pas maximal 3,5° ;
- vitesse maximale de réalignement hors crans : 75,0°/s (plafond 75).

Avant correction, la vérification mesurait 76 à 78°/s pendant la montée au mur : `Quaternion.RotateTowards`
dépassait légèrement sa limite. Le plafond est maintenant appliqué exactement après la rotation.

Non vérifié ici : rendu et confort sur casque ou dans l'émulateur PICO, manettes PICO réelles, APK Android.

## Hors périmètre

Morphing et vessie de flottaison, chimie (café, électricité), autres systèmes, décor de la nef.
