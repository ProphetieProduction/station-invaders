# Astronaut — équipage humain de Meridian 2049 (T-000812)

Modèle de base riggé, stylisé, sans visage identifiable, en trois variantes de tenue pour les trois astronautes de la station. Toutes les couleurs de la palette reçoivent +10 % de saturation dans le script.

## Fichiers

| Fichier | Contenu |
|---|---|
| `build_astronaut.py` | Script Blender reproductible : modèle, rig, poids, animations, exports, rendus |
| `Astronaut.blend` | Scène Blender avec le rig, les 3 variantes, les accessoires et les 6 actions |
| `Astronaut_Equipage.glb` / `.fbx` | Variante équipage, riggée, 6 animations |
| `Astronaut_Labo.glb` / `.fbx` | Variante labo Halden Instruments (blouse claire, liserés menthe) |
| `Astronaut_Technique.glb` / `.fbx` | Variante technique (combinaison graphite, bandes orange) |
| `renders/` | Les 3 variantes (vue d'ensemble, face et dos) et une pose clé par animation |
| `checks.json` | Mesures écrites par le script (triangles, matériaux, animations, os) |

## Reproduire

Depuis ce dossier, en Blender headless :

```
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python build_astronaut.py
```

Le script régénère le `.blend`, les exports et les rendus dans ce dossier. Construit et vérifié avec Blender 5.2.1 LTS.

## Variantes

- **Equipage** : combinaison ivoire, bandes rouges sur les manches, ceinture.
- **Labo** : blouse longue claire Halden Instruments, liserés menthe, sans logo.
- **Technique** : combinaison graphite, bandes orange, poches et outils de ceinture.

Les trois se distinguent aussi par la coiffure et le teint. Les visages sont réduits à deux yeux et une bouche, sans trait identifiable. Aucun logo ni aucune marque tierce.

## Budget (low-poly VR, cible ≤ 15 000 triangles par astronaute)

| Variante | Triangles | Matériaux |
|---|---|---|
| Equipage | 3 352 | 9 |
| Labo | 3 648 | 9 |
| Technique | 4 292 | 10 |

Accessoires : tasse 88, cartes 96, sangles 48, console 104 triangles. Chaque maillage porte `UVMap` et `UVLightmap`.

## Rig

Armature `Astronaut_Rig`, 26 os : `Root`, `Hips`, `Spine`, `Chest`, `Neck`, `Head`, `Shoulder.L/R`, `UpperArm.L/R`, `Forearm.L/R`, `Hand.L/R`, `Thigh.L/R`, `Shin.L/R`, `Foot.L/R`, et les os d'accessoires `Prop_Cup`, `Prop_Cards_L`, `Prop_Cards_R`, `Prop_Strap`, `Prop_Strap_Hips`, `Prop_Console`.

Peau : poids automatiques, puis les sommets des îlots fermés que les poids automatiques n'atteignent pas reprennent l'os d'origine de leur pièce. Vérifié sur `Anim_Saluer` : aucune arête étirée de plus de trois fois sa longueur au repos.

Les accessoires suivent leurs os `Prop_*`. Leur visibilité est pilotée par l'échelle de ces os dans chaque animation (1 = visible, 0,001 = masqué), donc elle s'exporte avec le rig.

## Animations (30 images/s, en boucle)

| Nom | Durée | Contenu |
|---|---|---|
| `Anim_Microgravite` | 120 images (4 s) | Déplacement flottant en micro-gravité |
| `Anim_Cafe` | 120 images (4 s) | Boire un café (tasse visible) |
| `Anim_Console` | 120 images (4 s) | Travailler sur console (console visible) |
| `Anim_Dormir_Sangle` | 150 images (5 s) | Dormir, sanglé au mur (sangles visibles) |
| `Anim_Cartes` | 120 images (4 s) | Jouer aux cartes (cartes visibles) |
| `Anim_Saluer` | 90 images (3 s) | Saluer de la main |

Chaque action est rangée sur sa propre piste NLA, et les 6 clips sont présents dans chaque `.glb` et chaque `.fbx` (vérifié par réimport).

## Rendus

- `renders/astronaut_3_variantes.png` : les trois variantes côte à côte
- `renders/variante_<variante>_face.png` et `renders/variante_<variante>_dos.png`
- `renders/pose_microgravite_equipage.png`, `pose_cafe_labo.png`, `pose_console_technique.png`, `pose_dormir_sangle_equipage.png`, `pose_cartes_labo.png`, `pose_saluer_technique.png`

## Destination

Dossier de staging `Productions/Games/Station-Invaders/Assets/Models/Characters/Astronaut/`, à copier tel quel dans `Unity/Assets/` quand le projet Unity existera (T-000806).
