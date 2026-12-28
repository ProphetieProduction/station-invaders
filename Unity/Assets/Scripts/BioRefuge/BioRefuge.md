# BioRefuge — Zone de refuge biologique dynamique

*Station Invaders · PICO Space Program · tâche T-000819 (morceau pico:sys-refuge-biologique)*
*Source de conception : \`Docs/station-invaders-level-design.md\` v3, §7 (fait foi), \`Docs/BRIEF.md\`.*

## Principe

La glue ne survit dans l'espace que près de matière biologique. Une **aura vitale mobile** entoure
chaque astronaute ; les plantes en bocal et les serres sont de petits **refuges-relais** permanents.
Hors de toute zone, la glue perd progressivement son énergie. Rien n'est expliqué par un texte :
le malaise se lit sur le corps de la glue et s'entend dans son battement.

| Source | Composant | Rayon (v3 §7.1) |
|---|---|---|
| Astronaute | \`BioRefugeSource\` (type \`Human\`) | ~3 m, suit l'humain |
| Plante en bocal \`Prop_BioPlant\` | \`BioRefugeSource\` (type \`BioPlant\`) | ~1 m |
| Mini-serre / serre verticale \`Zone_Greenhouse\` | \`BioRefugeSource\` (type \`Greenhouse\`) | ~2,5 m |
| Pip (Guardian CP-04) | aucun | — |

## Scripts (\`Unity/Assets/Scripts/BioRefuge/\`)

| Fichier | Rôle |
|---|---|
| \`BioRefugeSource.cs\` | Source de refuge posée sur un objet ; s'enregistre dans la liste des sources actives. Rayon, décalage du centre, activation. Gizmos dans l'éditeur seulement. |
| \`BioRefugeField.cs\` | Requête du champ en un point : dans un refuge ou non, source la plus proche, distance signée. Simple calcul de distance (budget PICO). |
| \`GlueVitality.cs\` | Énergie vitale invisible (0–1). Stable dans un refuge (remonte doucement si elle avait baissé), baisse dehors (~20 s de 1 à 0). Expose \`SpeedMultiplier\`, \`Distress\`, \`InRefuge\`. À 0, retour en douceur au dernier refuge sûr (pas de mort). |
| \`GlueVitalityFeedback.cs\` | Retour diégétique : la glue **ternit** (couleur désaturée/refroidie, lueur interne atténuée, via MaterialPropertyBlock), **tremble** (petit jitter de l'objet visuel enfant), son battement **ralentit et faiblit** (pitch et volume). |
| \`GlueHeartbeatSynth.cs\` | Battement organique « boum-boum » synthétisé à l'exécution : aucun fichier son, donc aucun son tiers. |
| \`DummyAstronautMover.cs\` | Humain factice de test : va-et-vient lent entre deux points. |
| \`BioRefugeTestGlueDriver.cs\` | Pilotage clavier de la glue dans la scène de test (ZQSD/WASD, E pour monter) ; la vitesse suit \`SpeedMultiplier\`. |
| \`Editor/BioRefugeTestSceneBuilder.cs\` | Construit la scène de test (menu *Station Invaders > BioRefuge > Construire la scène de test*). |
| \`Editor/BioRefugeVerification.cs\` | Vérification automatique en mode Play. |

**Aucun HUD** : pas de Canvas, de jauge ni de texte à l'écran. Les gizmos des zones ne s'affichent que dans la vue Scène de l'éditeur.

## Accrocher une aura à un humain piloté ailleurs

Les routines des astronautes sont une autre tâche. Pour donner son aura à un humain :

\`\`\`csharp
using StationInvaders.BioRefuge;
BioRefugeSource.AttachToHuman(astronaute);          // aura de 3 m
BioRefugeSource.AttachToHuman(astronaute, 3f);      // rayon explicite
\`\`\`

L'aura suit ensuite le transform de l'astronaute. \`source.RefugeActive = false\` la désactive
(humain absent). Pour la locomotion de la glue, lire \`glueVitality.SpeedMultiplier\`.

## Scène de test

\`Unity/Assets/Scenes/BioRefugeTest.unity\` : \`Dummy_Astronaut\` (modèle \`Astronaut_Equipage\`, mobile),
\`Prop_BioPlant\` (modèle du kit de props), \`Zone_Greenhouse\`, \`Glue\` (modèle \`Glue_CandidatA\`, 6 cm),
sol, lumière chaude. Les FBX ont été copiés depuis \`Assets/Models/\` du projet vers \`Unity/Assets/Models/\`
(lecture seule des originaux). La glue se pilote au clavier ; ouvrir la scène et lancer Play.

Reconstruction :
\`\`\`
Unity.exe -batchmode -quit -projectPath Unity -executeMethod StationInvaders.BioRefuge.EditorTools.BioRefugeTestSceneBuilder.Build
\`\`\`

## Vérification (Unity 6000.3.31f1, mode Play en batchmode)

\`\`\`
Unity.exe -batchmode -projectPath Unity -executeMethod StationInvaders.BioRefuge.EditorTools.BioRefugeVerification.Run -bioRefugeReport <fichier>
\`\`\`

Résultat obtenu :

- compilation sans erreur ni avertissement ;
- l'humain factice porte une aura de 3 m, \`Prop_BioPlant\` un refuge de 1 m, \`Zone_Greenhouse\` un refuge de 2,5 m ;
- glue à 1 m de l'humain : dans l'aura, énergie stable pendant 4 s (1,000 → 1,000) ;
- humain déplacé de 9 m : l'aura le suit, la glue se retrouve hors refuge ;
- hors zone, l'énergie baisse (0,985 → 0,785 en 4 s) et la glue ralentit (multiplicateur 0,92) ;
- glue à 0,4 m de la plante, loin de l'humain : dans le refuge de la plante, énergie stable (1,000 → 1,000) ;
- loin de la plante et de l'humain : l'énergie baisse (0,985 → 0,835 en 3 s) ;
- humain factice en mouvement (3,10 m en 3 s) : la glue placée près de lui reste dans son aura ;
- aucun Canvas/HUD dans la scène.

Non vérifié ici : rendu sur casque ou émulateur PICO, écoute du battement, aspect exact du ternissement en VR.

## Hors périmètre

Routines des astronautes, locomotion complète de la glue, vignette de confort VR, quarts de bord.
