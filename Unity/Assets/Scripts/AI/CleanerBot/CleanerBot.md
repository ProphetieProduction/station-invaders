# Robot nettoyeur magnétique — IA et rondes (T-000821)

Station Invaders · PICO Space Program · scripts dans `Unity/Assets/Scripts/AI/CleanerBot/`.
Source de conception : `Docs/station-invaders-level-design.md` v3, sections 8, 9.5, 9.6 et 10 (fait foi), `Docs/BRIEF.md`.
Le robot est un robot nettoyeur générique de la station, sans nom ni logo de marque. Le modèle 3D est une autre tâche : ici un placeholder (disque d'environ 0,45 m, hauteur 0,15 m, brosse avant, aimants dessous, voyant).

## Scripts

| Fichier | Rôle |
|---|---|
| `CleanerBot.cs` | Machine à états, perception des flaques et de la glue, aspiration, capture, recrachage, court-circuit. |
| `CleanerBotMotor.cs` | Déplacement magnétique sur les surfaces : reste collé à la surface, garde son haut le long de la normale, passe du sol au mur et du mur au sol. Cinématique, quelques raycasts par image. |
| `CleanerBotGlueTarget.cs` | Vue de la glue pour le robot. Lit `GluePresence` (équipage) et `GlueMorphController` (morphing) s'ils sont présents, sans les modifier. |
| `CleanerBotPlaceholderVisual.cs` | Placeholder, couleur et clignotement du voyant selon l'état, brosse qui tourne, étiquette d'état (scène de test), bips synthétisés. |
| `CleanerBotChargeReceiver.cs` | `ChargeReceiver` (chimie, T-000820) posé sur le robot : une glue chargée qui le touche le court-circuite. |
| `CleanerBotCheck.cs` | Vérification automatique en mode Play (`-cleanerBotCheck`). |
| `Editor/CleanerBotTestSceneBuilder.cs` | Construit `Assets/Scenes/CleanerBotTest.unity`. |
| `Editor/CleanerBotCheckLauncher.cs` | Ouvre la scène de test en Play pour la vérification. |

## États

| État | Ce qu'on voit | Suite |
|---|---|---|
| `Patrouille` | Voyant aqua-menthe, brosse lente. Suit les points de ronde `patrolPoints` en boucle, sur le sol, les murs et les surfaces reliées. | Flaque détectée : `VersFlaque`. Glue vue : `VersGlue`. |
| `VersFlaque` | Voyant brun café, accélère vers la flaque. | Arrivé : `AspireFlaque`. Glue vue en route : `VersGlue`. Flaque disparue : `RepriseRonde`. |
| `AspireFlaque` | Voyant brun qui pulse, brosse rapide, petit bip satisfait à l'arrivée. | Après `puddleSuckSeconds` : `ICoffeePuddle.Clean()`, puis `RepriseRonde`. |
| `VersGlue` | Voyant orange sombre, fonce vers la glue. | Assez près : `PrepareAspiration`. Glue cachée, aplatie, camouflée ou hors de portée : échappée, `RepriseRonde`. |
| `PrepareAspiration` | S'arrête, vise la glue, voyant qui clignote orange/ivoire : l'avertissement lisible. | Après `telegraphSeconds` : `AspireGlue`. Glue partie, aplatie ou cachée : échappée. |
| `AspireGlue` | Voyant orange, brosse très rapide. Tire la glue vers lui à `suctionPullSpeed`. | Glue sous `catchDistance` : attrapée, `GlueRecrachee`. Glue sortie du cône, aplatie, camouflée, cachée, ou fin de `suctionSeconds` : échappée. |
| `GlueRecrachee` | Voyant ivoire, la glue est recrachée sur le côté à `spitDistance` avec un petit arc. Événement `GlueCaught`. | `RepriseRonde`. |
| `RepriseRonde` | Voyant aqua atténué, courte pause (`resumeSeconds`). | `Patrouille`, vers le point de ronde le plus proche. |
| `CourtCircuite` | Immobile, voyant qui grésille. | Après `stunSeconds` : `RepriseRonde`. |

La glue peut s'échapper de quatre façons : ramper hors du cône d'aspiration (la traction, 0,07 m/s, est plus lente que sa marche, environ 0,15 m/s), s'aplatir, se camoufler, ou se cacher. Après une perte, le robot ignore la glue pendant `glueCooldownSeconds`, un répit comique.

Jamais mortel : une prise déclenche seulement `GlueCaught`. Le retour au dernier refuge sûr appartient au déroulement du jeu.

## Paramètres par défaut

| Paramètre | Valeur | Note |
|---|---|---|
| `patrolSpeed` | 0,22 m/s | |
| `puddleDetectRange` | 2,2 m | Flaques lues seulement par `CoffeePuddleRegistry.FindNearest` (T-000820). |
| `puddleChaseSpeed` | 0,34 m/s | |
| `puddleSuckSeconds` | 1,4 s | |
| `glueDetectRange` | 1,1 m | Glue à découvert seulement (`CleanerBotGlueTarget.IsDetectable`). |
| `glueFieldOfView` | 150° | Demi-angle autour du cap. |
| `glueChaseSpeed` | 0,36 m/s | |
| `suctionStartDistance` | 0,36 m | Depuis le centre du robot. |
| `telegraphSeconds` | 1,0 s | |
| `suctionSeconds` | 3,2 s | |
| `suctionConeHalfAngle` / `suctionReach` | 55° / 0,55 m | Cône devant le robot, dessiné en gizmos. |
| `suctionPullSpeed` | 0,10 m/s | Plus lente que la marche de la glue (environ 0,15 m/s), donc la glue peut sortir du cône. |
| `catchDistance` | 0,21 m | |
| `spitDistance` / `spitSeconds` | 0,6 m / 0,7 s | |
| `glueCooldownSeconds` | 3 s | |
| `stunSeconds` | 4 s | |
| `watchShift` | 1 | Quart 3 (veille) : vitesse et portées × `nightActivityMultiplier` (1,3), le robot nettoyeur est plus actif pendant la veille (level design, section 8). |

Valeurs publiques utiles : `State`, `StateTime`, `WaypointsReached`, `PuddlesCleaned`, `GlueDetections`, `GlueCaughtCount`, `GlueEscapes`, `LastEscapeReason`, `Suction01`, `Telegraph01`, `HasVisited(état)`. Événements : `StateChanged`, `PuddleCleaned`, `GlueCaught`, `GlueEscaped`. Moteur : `SurfaceNormal`, `Heading`, `SurfaceChanges`.

## Points de ronde

Chaque point est un Transform dont l'axe haut (`up`) est la normale de la surface : `Vector3.up` au sol, `Vector3.back` sur le mur arrière. Le robot va vers la projection du point sur sa surface courante, puis bascule sur la nouvelle surface quand il rencontre le mur ou le sol.

## Scène de test

`Unity/Assets/Scenes/CleanerBotTest.unity` : sol, mur arrière, plaque de plafond, caisse, six points de ronde (trois au sol, deux sur le mur, un retour au sol), glue placeholder inactive au départ (la vérification la pose), robot `Prop_CleanerBot` placeholder avec étiquette d'état, lumière chaude côté baie.

## Vérification

```
Unity.exe -batchmode -quit -projectPath Unity -executeMethod CleanerBotTestSceneBuilder.Build -logFile Logs/cleanerbot-build.log
Unity.exe -batchmode -projectPath Unity -executeMethod CleanerBotCheckLauncher.Run -cleanerBotCheck -logFile Logs/cleanerbot-check.log
```

Rapport : `Unity/Library/CleanerBotCheck/cleanerbot-check-report.txt`, captures dans le même dossier. Code de sortie 0 = PASS, 3 = échec.

## Résultat

Unity 6000.3.31f1, mode Play en batchmode : **PASS**, compilation sans erreur ni avertissement.

- départ en patrouille ; 7,4 m parcourus, 5 points de ronde atteints ;
- monte sur le mur arrière (1 changement de surface, hauteur max 0,455 m), longe le mur, redescend sur le sol et poursuit la ronde ;
- flaque de café posée et lue par `CoffeePuddleRegistry` ; le robot quitte sa ronde, rejoint la flaque, l'aspire, la flaque est nettoyée, puis il reprend la ronde ;
- glue à découvert détectée ; le robot s'arrête et prévient avant d'aspirer ; la glue qui rampe sort du cône d'aspiration et s'échappe ; reprise de la ronde ;
- glue immobile aspirée et attrapée dès la première aspiration, recrachée plus loin (0,635 m), puis reprise de la ronde ;
- glue aplatie pendant l'aspiration : elle glisse hors de l'aspiration ;
- court-circuit : robot immobile pendant la pause, puis reprise de la ronde.

Non vérifié ici : rendu sur casque ou émulateur PICO, plafond et voûte, écoute des bips.

## Hors périmètre

Modèle 3D du robot, chimie du café, locomotion VR, assemblage de la scène principale.
