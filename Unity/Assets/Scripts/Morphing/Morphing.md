# Morphing — Vessie de flottaison, changement de forme et sursaut devant le reflet

*Station Invaders · PICO Space Program · tâche T-000818 (morceau pico:sys-vessie-morphing)*
*Source de conception : `Docs/station-invaders-level-design.md` v3, §9.2, §9.3, §9.4 et §11 (fait foi), `Docs/BRIEF.md`, `Docs/station-invaders-astra-blender-prompt.md` (surfaces `SM_REFL_RF1`…`RF5`), ref-04 (forme et matière de la glue), ref-06 (glue taille œuf et gag du reflet), ref-07 (baie sur Vénus).*

## Principe

La glue change de forme de façon cocasse : elle gonfle pour flotter, s'aplatit et se tord pour passer
sous une porte ou dans une fissure (2–4 cm), se fait un peu petite ou grosse, se moule pour se camoufler.
Quand elle voit son reflet déformé sur une surface réfléchissante RF1–RF5, elle sursaute.

Le système pilote les **shape keys standard** `gonfle` et `ecrase` (`repos` = forme de base), présentes
sur les candidats A, B et C. Il ne choisit pas le modèle final de la glue : n'importe quel candidat
qui porte ces clés fonctionne, y compris ses parties (yeux, bouche, noyau), qui suivent la déformation.

## Scripts (`Unity/Assets/Scripts/Morphing/`)

| Fichier | Rôle |
|---|---|
| `GlueShapeKeys.cs` | Trouve tous les `SkinnedMeshRenderer` enfants qui portent `gonfle` / `ecrase` (nom exact ou suffixe après un point, sans casse) et applique les poids. |
| `GlueMorphController.cs` | État de forme : gonflement, aplatissement, torsion (−1 à 1, jusqu'à 40° autour de l'axe avant), taille (0,70 à 1,40, soit −30 % à +40 %), camouflage (s'aplatit contre la surface et prend sa couleur via MaterialPropertyBlock). Transitions douces. Le `BoxCollider` suit la forme (hauteur, largeur), posé au sol. Sans shape keys, repli par échelle du visuel. |
| `GlueBuoyancy.cs` | Vessie : gonflée à partir de 0,6, la glue monte doucement (≈ 0,18 m/s) et flotte avec une légère oscillation ; dégonflée, elle redescend en douceur (≈ 0,16 m/s) jusqu'au sol. Vitesse verticale ≤ 0,3 m/s (confort VR). Hors flottaison, ne touche pas à la vitesse horizontale. |
| `ReflectiveSurface.cs` | Marque une surface RF1–RF5 : distance de perception, côté réfléchissant (+Z local) ou deux faces. |
| `GlueReflectionStartle.cs` | Détecte le reflet (distance, regard, côté réfléchissant, ligne de vue) et joue le sursaut : recul de 14 mm, petit bond de 12 mm, écrasement bref et tremblement, 0,8 s au total. Un seul sursaut tant que la glue reste devant le même reflet ; il faut détourner le regard pour qu'il puisse revenir. Son optionnel. |
| `MorphingTestDriver.cs` | Pilotage clavier de la scène de test et déplacement lent de test (pas la locomotion de base). |
| `Editor/MorphingTestSceneBuilder.cs` | Construit `MorphingTest`. |
| `Editor/MorphingVerification.cs` | Vérification automatique en mode Play. |

## API

```csharp
var morph = glue.GetComponent<GlueMorphController>();
morph.Inflate();            // vessie : gonfle, monte, flotte
morph.Deflate();
morph.SetFlatten(1f);       // s'aplatir (porte, fissure)
morph.SetTwist(0.6f);       // se tordre, de -1 à 1
morph.SetSize(0.7f);        // 0,70 = -30 %, 1,40 = +40 %
morph.SetCamouflage(true);  // se mouler à la surface proche
morph.ResetShape();
// Lecture : morph.Inflate01, morph.Flatten01, morph.CurrentHeight, morph.CurrentWidth, morph.Mode
// Flottaison : GetComponent<GlueBuoyancy>().IsFloating
// Sursaut : GetComponent<GlueReflectionStartle>().StartleCount
```

Pour brancher un autre modèle de glue : le placer sous l'enfant `Visual` de la glue, shape keys
`gonfle` et `ecrase` incluses, base à 6 cm posée au sol. `GlueShapeKeys.Rebind()` relit la hiérarchie.

## Scène de test

`Unity/Assets/Scenes/MorphingTest.unity` :
- `Glue` : modèle de test `Glue_CandidatA` (support interchangeable, pas un choix de modèle final), Rigidbody, BoxCollider ;
- `Porte_Fente_Calibree_4cm8` : porte dont le linteau laisse **4,8 cm** libres (entre 4,2 cm écrasée et 6,0 cm au repos) ;
- `Fissure_Calibree_4cm8` : fissure à plafond bas de 4,8 cm sur une voie parallèle ;
- `SM_REFL_RF2_Gobelet_Inox`, `SM_REFL_RF4_Miroir_Cabine`, `SM_REFL_RF1_Ecran_Eteint` : surfaces réfléchissantes marquées RF ;
- `Panneau_Camouflage_Enamel` : panneau coloré pour le camouflage ;
- lumière chaude de la baie, caméra d'observation à l'échelle de la glue.

Clavier : **G** gonfler / dégonfler · **F** s'aplatir · **A / E** torsion · **Z / X** plus petite / plus grosse · **C** camouflage · **R** repos · flèches ou ZQSD/WASD pour avancer.

Reconstruction :
```
Unity.exe -batchmode -quit -projectPath Unity -executeMethod StationInvaders.Morphing.EditorTools.MorphingTestSceneBuilder.Build
```

## Vérification (Unity 6000.3.31f1, mode Play en batchmode)

```
Unity.exe -batchmode -projectPath Unity -executeMethod StationInvaders.Morphing.EditorTools.MorphingVerification.Run -morphingReport <fichier>
```

Résultat obtenu :

- compilation sans erreur ni avertissement ;
- shape keys liées sur les 7 renderers du modèle de test (`gonfle`, `ecrase`) ; hauteur au repos 6,00 cm ;
- dos au reflet RF2 : aucun sursaut ; face à RF2 : un sursaut, décalage visible du visuel de 18,5 mm, durée 0,80 s, retour à la pose ; pas de répétition en restant devant le reflet ;
- gonflée : shape key `gonfle` à 100, visuel 6,00 → 8,40 cm, la glue monte de y = 0 à 0,489 m puis reste en l'air (0,854 m), vitesse verticale 0,20 m/s ; dégonflée, elle redescend au sol (y = 0) ;
- taille −30 % : 4,20 cm ; +40 % : 8,40 cm ; torsion : visuel tourné de 42,3° ;
- camouflage : couleur du panneau lue, la glue se moule (hauteur 5,01 cm) ;
- au repos (6 cm), la glue avance puis est bloquée par la fente de 4,8 cm (x = 0,371 m, linteau touché) ;
- aplatie et tordue : shape key `ecrase` à 100, hauteur 4,20 cm, visuel 4,72 cm, la glue passe la fente (x = 1,020 m).

Note : la ligne « LOG Exception : ArgumentOutOfRangeException » du rapport vient de l'indexeur de recherche de l'éditeur Unity au démarrage, pas des scripts de morphing.

Non vérifié ici : rendu sur casque ou émulateur PICO, confort VR réel du sursaut, RF3 et RF5 (même composant, pas posées dans la scène de test).

## Hors périmètre

Locomotion de base, choix du modèle final de la glue, décor de la nef, absorption de café, charge électrique.
