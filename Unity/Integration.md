# Station Invaders — Intégration de la scène Vertical Slice

*Station Invaders · 22 décembre 2026*
*Sources lues : Docs/station-invaders-level-design.md (v3, fait foi), Docs/BRIEF.md, Docs/station-invaders-astra-blender-prompt.md, Docs/refs/ref-01 à ref-07.*

## Livrables

| Élément | Chemin |
|---|---|
| Scène principale | Unity/Assets/Scenes/VerticalSlice.unity (ajoutée à EditorBuildSettings) |
| Prefabs | Unity/Assets/Prefabs/ : Glue_Player, Crew_Mara, Crew_Idris, Crew_Soojin, Prop_CleanerBot, LePetit, NefTerminus |
| Assets sources | Audio et modèles sources réunis dans Unity/Assets/ (sans .blend1, .log, __pycache__) |
| Exports de la nef | Blender/export/{NefTerminus, Exterior_Backdrop, Colliders}.fbx copiés dans Unity/Assets/Models/Nef/ (Blender/ non modifié) |
| Reconstruction | Unity/Assets/Editor/VerticalSliceBuilder.cs — menu « Station Invaders/Build Vertical Slice Scene » ou -executeMethod VerticalSliceBuilder.Build |
| Inspection / captures | Unity/Assets/Editor/VerticalSliceCheck.cs — VerticalSliceCheck.Inspect et VerticalSliceCheck.RunPlay |
| Scripts d'assemblage | Unity/Assets/Scripts/Integration/VerticalSliceFlow.cs, GlueSystemsBridge.cs |

Glue : la scène utilise maintenant le visuel **Glue_Squishy** (Unity/Assets/Scripts/Integration/GlueSquishyVisual.cs), et non le candidat A. Ce visuel reste une **sphère crème rigide** ; le nuage gélatineux, mou et à retour lent voulu pour la glue n'est pas encore obtenu. Les candidats A, B et C ont été écartés.

## Branché

- **Nef** : NefTerminus, Exterior_Backdrop et Colliders (307 boîtes COL_ avec BoxCollider, rendu désactivé). 21 MeshColliders ajoutés sur la géométrie visible de la nef, car le rebord du sas (H21) n'avait pas de boîte : la glue démarre maintenant posée sur Zone_SampleAirlock.
- **Repère** : l'import FBX place la nef en miroir (Unity = (-x, z, -y) par rapport à Blender). Vérifié sur les 24 perchoirs (H21 à (11,60 ; 1,20 ; 0,00)). Les points d'intérêt de l'équipage reprennent ceux de CrewRoutineTest, convertis avec ce miroir.
- **Glue (visuel Glue_Squishy)** avec locomotion VR et repli clavier, morphing (shape keys gonfle / ecrase), sursaut devant RF1–RF5 (composant ReflectiveSurface posé sur SM_REFL_RF1…RF5), chimie (café, flaques, charge), refuge biologique, XR Origin PICO, vignette de confort.
- **Refuge biologique** : aura humaine de 3 m sur Mara, Idris et Soo-jin ; 2 plantes en bocal (1 m) ; Zone_Greenhouse (2,5 m).
- **Chimie** : CoffeeSource sur Prop_CoffeeStation, ElecNode sur Prop_ElecNode, verrou de R-12 = ChargeReceiver + LockedDoor sur Prop_R12_Tank.
- **Robot nettoyeur magnétique** : modèle Prop_CleanerBot (remis à plat, l'import FBX le dressait sur la tranche) avec moteur, IA, récepteur de charge ; patrouille de 4 points près de R-12 ; bourdonnement en boucle. La pose de contrôle de la nef est désactivée.
- **Équipage** : Mara (Astronaut_Technique), Idris (Astronaut_Equipage), Soo-jin (Astronaut_Labo), redressés (l'import FBX les couchait), CrewDirector + planning CrewSchedule_3Quarts, 18 POI, accueil de la glue.
- **Pip** : Char_Pip_Guardian déjà présent dans l'export de la nef, conservé.
- **Le Petit** : KidSample (capsule 6,3 cm, petit ~3 cm) dans R-12 et un exemplaire porté pendant l'intro.
- **Skybox Vénus** : M_Venus_Clouds en skybox, VenusSkyEnvironment. La sphère d'atmosphère de Exterior_Backdrop avait perdu sa texture à l'import (base noire, émission blanche, baie toute blanche) : matériau Unlit VS_Venus_Atmosphere avec VenusClouds_Equirect_2048.png. Les nuages dorés sont visibles dans la baie.
- **Audio** : ambiance de la nef en boucle, résonance douce de R-12 (jouée quand l'intro se termine), sursaut miroir, bourdonnement du nettoyeur.
- **Boucle** : fondu d'arrivée dans le sas de collecte, Mara porte la capsule du Petit du sas au labo Halden puis vers R-12, le Petit apparaît dans R-12, la résonance commence, la glue reprend la main. R-12 s'ouvre quand la glue chargée touche son verrou ; le Petit sort. Fin de tranche.
- **Pont entre systèmes** (GlueSystemsBridge, sans modifier les systèmes) : touches de morphing au clavier (G gonfler, F aplatir, C camouflage, T repos, Z/X torsion) ; speedMultiplier = boost café × vitalité du refuge ; resynchronisation de la locomotion quand un autre système déplace la glue ; retour doux au dernier refuge quand le nettoyeur attrape la glue ; vessie de flottaison appliquée au transform.

## Vérifié

- Unity 6000.3.31f1 en batchmode : compilation sans erreur, VerticalSliceBuilder.Build code 0.
- Scène ouverte : 0 script manquant, 0 référence manquante, 0 matériau cassé.
- État au 23 décembre 2026 : le dernier essai Play automatisé (15 h 24 HE) échoue avant le nœud électrique (FAIL drive to ElecNode timed out, glue bloquée à environ 17,7 m du nœud). La boucle du sas jusqu'à la libération du Petit n'est **pas démontrée**. Le paragraphe suivant décrit l'essai initial du 22 décembre.
- Mode Play initial du 22 décembre (VerticalSliceCheck.RunPlay) : intro jouée jusqu'à la phase libre (t ≈ 25 s), glue posée et attachée dans le sas ; glue amenée au nœud électrique (charge 1,000), puis au verrou de R-12 : 1 décharge, porte déverrouillée puis ouverte, phase PetitLibere, le Petit déplacé hors du caisson. Aucune exception du jeu (la seule exception du journal vient de l'index de recherche de l'éditeur Unity).
- Aucune marque tierce dans la scène, les prefabs et les scripts d'assemblage.

## Manquant ou à reprendre (défauts signalés, systèmes non réécrits)

- **Menu** : MainMenuController charge maintenant VerticalSlice (constante Chapter1Scene = "VerticalSlice") ; Nouvelle partie ouvre donc la scène principale.
- **Vessie de flottaison** : GlueBuoyancy exige un Rigidbody, alors que la locomotion déplace le transform. Le pont reproduit la montée/descente verticale ; la dérive amortie de GlueBuoyancy n'est pas utilisée.
- **Morphing** : MorphingTestDriver lit aussi E (torsion), qui sert au cran de rotation de la locomotion ; il n'est pas posé dans la scène, le pont utilise d'autres touches. Pas de commande VR dédiée au morphing.
- **Glue** : le visuel Glue_Squishy reste une sphère crème rigide, sans l'aspect nuage mou voulu. Le dossier Models/Glue/CandidatA est conservé comme archive d'un candidat écarté.
- **Équipage** : les astronautes gardent leur pose de micro-gravité et flottent un peu au-dessus du sol ; leurs accessoires d'activité (Prop_Cup, Prop_Console) ont des bornes nulles, probablement masqués par l'échelle des os. Les déplacements de CrewMember sont en ligne droite, sans navigation autour des obstacles.
- **R-12** : LockedDoor fait coulisser tout Prop_R12_Tank vers le haut ; pas d'animation propre du verrou ni d'ouverture de la capsule du Petit.
- **Intro** : le transport du Petit est une mise en scène simplifiée (déplacement linéaire de Mara avec la capsule), sans les plans dans les nuages de Vénus du §6.1 ; Chapter1Arrival est présent mais le fondu est piloté par VerticalSliceFlow.
- **Non vérifié** : casque ou émulateur PICO, confort VR en situation, budget triangles/draw calls, cuisson des lumières. C'est Ã  vÃ©rifier ensuite.
