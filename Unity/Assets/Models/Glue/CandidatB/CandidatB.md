# Glue vénusienne — Candidat B (gélatineux expressif, cartoon +10 %)

T-000808 · Station Invaders (PICO Space Program) · staging `Assets/Models/Glue/CandidatB/`

## Direction

Direction B : gélatineux, expressif et comique, Everyday Machines +10 % cartoon/saturation.
Œuf rebondi aqua-menthe pâle, translucide et légèrement iridescent, pied festonné en petites
pattes de gelée, grands yeux noirs brillants à double reflet, sourcils et petite bouche.
Expressions très lisibles de près en VR (regard, déformations, sursaut bouche en O).

## Fichiers

| Fichier | Rôle |
|---|---|
| `build_glue_candidat_b.py` | Script Blender reproductible (Blender 5.2 LTS, headless) |
| `Glue_CandidatB.blend` | Source Blender, objet `Char_Glue_CandidatB` |
| `Glue_CandidatB.glb` | Export glTF binaire, morph targets inclus |
| `Glue_CandidatB.fbx` | Export FBX, shape keys incluses |
| `candidatB_repos.png`, `candidatB_gonfle.png`, `candidatB_ecrase.png` | Rendus de validation (un par forme) |
| `candidatB_mesures.json` | Mesures par shape key, triangles, matériaux |

Régénérer : `blender -b --factory-startup -P build_glue_candidat_b.py`

## Échelle

1 unité = 1 m. Repos : hauteur **6,0 cm**, largeur 4,8 cm, profondeur 4,8 cm, posé sur z = 0,
face vers −Y dans Blender (+Z dans le glTF, convention Y-up).

| Shape key | Hauteur | Variation | Largeur |
|---|---|---|---|
| `repos` | 6,00 cm | 0 % | 4,76 cm |
| `gonfle` | 8,40 cm | **+40 %** | 8,10 cm |
| `ecrase` | 4,20 cm | **−30 %** | 6,28 cm |

## Budget

- **6 406 triangles**, 3 223 sommets (cible ≤ 8 000).
- **2 matériaux** (cible ≤ 2).

## Matériaux

- `M_Glue_Gel_AquaMenthe` : corps. Principled BSDF, transmission 0,72, IOR 1,36,
  rugosité 0,06, coat 1,0 (rugosité 0,03). Couleur de base aqua-menthe (0,52 ; 0,90 ; 0,78)
  qui vire au rose-lilas (0,80 ; 0,55 ; 0,92) sur les bords par Fresnel (Layer Weight),
  pour la légère iridescence. Dans Unity : matériau transparent/translucide, teinte
  aqua-menthe, lisse, léger Fresnel de bord.
- `M_Glue_Visage` : yeux, reflets, sourcils, bouche. Opaque, brillant (rugosité 0,10,
  coat 0,8). La couleur vient de l'attribut de sommets `Col` (noir pour yeux et sourcils,
  blanc pour les reflets, bordeaux sombre pour la bouche).

## Shape keys

Le maillage porte une `Basis` neutre identique à `repos`. `repos` est exportée comme
morph target nommé dans le GLB.

- Formes : `repos`, `gonfle` (vessie de flottaison, ballon rond), `ecrase` (passage en fissure, aplati et élargi).
- Expressions : `expr_sursaut` (sursaut devant son reflet : yeux agrandis, sourcils hauts, bouche en O, corps redressé),
  `expr_joie` (yeux plissés, grand sourire), `expr_inquiet` (sourcils en accent circonflexe, bouche retombée),
  `expr_clin_oeil`.
- Regard : `regard_gauche`, `regard_droite`, `regard_haut`, `regard_bas`.

Aucune marque tierce.