# Glue vénusienne — Candidat C (cristallin translucide réfractif)

*Station Invaders · PICO Space Program · tâche T-000809 · proposition concurrente, non approuvée par l'auteur.*

## Direction
Troisième proposition du personnage joueur : une glue en **cristal translucide**, taillée en facettes, qui réfracte la lumière **dorée-ambrée de Vénus** et se reflète dans les surfaces polies. Pensée pour le gag du reflet (RF2 gobelet inox, RF4 miroir de cabine) : le reflet déformé dans le cristal et sur la surface voisine rend la frayeur lisible. Silhouette d'œuf, grands yeux sombres brillants et petit sourire, comme `Docs/refs/ref-04-glue-creature.png` et `ref-06-glue-oeuf-reflet.png` ; teinte aqua-menthe pâle du level design v3 (§9.1).

## Fichiers
| Fichier | Rôle |
|---|---|
| `build_glue_candidat_c.py` | Script Blender reproductible (Blender 5.2 LTS, mode arrière-plan) : modèle, shape keys, matériaux, scène de rendu, exports |
| `Glue_CandidatC.blend` | Scène source ; la collection `Render_Stage_NoExport` (sol poli, cylindre réfléchissant, fond ambré, lumières, caméra) ne sert qu'aux rendus |
| `Glue_CandidatC.glb` | Export glTF binaire, Y en haut, morph targets inclus |
| `Glue_CandidatC.fbx` | Export FBX (`-Z` avant, `Y` haut), shape keys incluses |
| `render_repos.png`, `render_gonfle.png`, `render_ecrase.png` | Rendus Cycles 1280 × 1280 sous lumière ambrée de Vénus, un par forme |
| `checks.json` | Mesures produites par le script |

Régénérer :
```
blender --background --factory-startup --python build_glue_candidat_c.py
```

## Échelle et repère
- 1 unité = 1 m. Objet `Char_Glue_CandidatC`, origine à la base, Z haut dans Blender.
- Repos : hauteur **0,060 m**, largeur ≈ 0,046 m, profondeur ≈ 0,047 m.

## Shape keys
| Nom | Forme | Hauteur mesurée | Variation |
|---|---|---|---|
| `repos` | œuf au repos (identique à `Basis`) | 0,060 m | — |
| `gonfle` | vessie de flottaison, corps plus rond | 0,084 m | +40 % |
| `ecrase` | aplatie pour passer en fissure, élargie latéralement (×1,195) | 0,042 m | −30 % |

`Basis` est conservée comme base neutre de Blender ; `repos` porte le nom convenu. Les trois formes gardent la base à z = 0. Les yeux et le sourire suivent chaque forme. Vérifié après réimport du `.glb` et du `.fbx` : les quatre clés sont présentes et les hauteurs sont identiques.

## Budget
| Poste | Valeur | Cible |
|---|---|---|
| Triangles | **2 328** (corps 1 280, yeux, reflets, sourire) | ≤ 8 000 |
| Sommets | 1 186 | — |
| Matériaux | **2** : `M_Glue_Crystal_AquaMint`, `M_Glue_Eyes_Dark` | ≤ 2 |
| UV | `UVMap` + `UVLightmap` | — |

## Matériau translucide (rendu de validation, Cycles)
`M_Glue_Crystal_AquaMint` : Principled BSDF, transmission 1,0, IOR 1,46, rugosité 0,04, couleur de base #A8F3E4, couche mince (iridescence légère), absorption volumique aqua (#9FE8D2, densité 18). Faces à plat pour les facettes.
`M_Glue_Eyes_Dark` : opaque, #0E1A1C, vernis ; les reflets blancs des yeux sont portés par la couleur de sommet `Col` (0 = sombre, 1 = blanc), donc sans troisième matériau.

## Version temps réel proposée pour PICO OS 6 (mobile)
La réfraction physique (transmission + rebonds) est trop coûteuse en VR mobile. Proposition, un seul matériau transparent pour le corps :
- **URP Lit, surface Transparent**, mélange alpha (prémultiplié), **ZWrite désactivé**, faces avant seulement.
- **Pas de réfraction d'écran** : simuler le cristal par **Fresnel** (bords plus opaques et plus clairs, cœur plus transparent, alpha ≈ 0,35 au centre → 0,9 au bord) et par une **cubemap de réflexion** précalculée (probe de la baie Vénus, teinte ambrée) avec un décalage léger selon la normale de facette.
- **Reflets spéculaires** forts (smoothness ≈ 0,92) sur la directionnelle chaude de la baie ; facettes conservées par des normales à plat, sans normal map.
- **Iridescence** légère : variation de teinte aqua → lilas → ambre selon le Fresnel (une courbe, sans texture), ou petite texture matcap 128 px.
- **Dispersion** absente ; une frange colorée peut être peinte dans la cubemap si besoin.
- Yeux : même matériau ou sous-maillage opaque dans le même draw ; couleur de sommet pour les reflets blancs.
- Coût visé : 1 à 2 draw calls, ≈ 2 300 triangles, aucun passage de profondeur supplémentaire.

## Zéro marque
Aucun logo, nom commercial, texte, image ou son tiers. Le cylindre réfléchissant des rendus est un accessoire neutre de mise en scène, non exporté.
