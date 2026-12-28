# Pip — Comp Guardian (CP-04) de la station

*Station Invaders · PICO Space Program · T-000810 · proposition de Sony, à juger par Arthur puis Steve. Rien ici n'est approuvé tant que Steve ne l'a pas choisi.*

Pip est l'orbe Comp/Guardian (CP-04) de la station-relais Meridian : une sphère de lumière qui sert de hub local, avec caméra et microphone (lore : « A glowing home sphere combines a Wi-Fi hub, camera and microphone. A household can give it its own face and personality. »). Il flotte, s'oriente, pulse par un halo et une LED d'état, et affiche un visage choisi. Lecture voulue : compagnon familier, mais un peu inconfortable — un sourire doux sur une vitre sombre, sous une caméra qui regarde.

## Fichiers

| Fichier | Rôle |
|---|---|
| `build_pip.py` | Script Blender reproductible (Blender 5.2 LTS, headless) qui reconstruit textures, modèle, rig, animations, exports et rendus |
| `Pip_Guardian.blend` | Source : racine `Char_Pip_Guardian`, armature `Pip_Rig`, 12 maillages, 4 actions, textures embarquées, scène de revue |
| `Pip_Guardian.glb` | Export glTF binaire, Y en haut, textures incluses, skin et 4 animations (`Pip_Float`, `Pip_Orient`, `Pip_HaloPulse`, `Pip_Alert`) |
| `Pip_Guardian.fbx` | Export FBX (-Z avant, Y haut, FBX_SCALE_ALL), armature et animations incluses |
| `textures/` | Textures PBR 512 × 512 générées par le script |
| `pip-01-trois-quarts.png`, `pip-02-face-alerte.png`, `pip-03-echelle-glue.png` | Rendus 1280 × 1280 (Cycles), copies dans `renders/` |
| `renders/mesures.json` | Mesures écrites par le script |

Rejouer : `"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python-exit-code 1 -P build_pip.py` depuis ce dossier.

## Échelle et repère

- 1 unité = 1 m, Z en haut dans Blender. Avant (visage) = +Y, comme le `Char_Pip_Guardian` de la nef (T-000804), qui n'a pas été touché.
- Coque : diamètre **0,300 m**, dans la fourchette du prompt Blender (Ø 0,25–0,35 m) et cohérente avec la sphère de rayon 0,148 m de la nef.
- Origine de `Char_Pip_Guardian` au sol, sous l'orbe. Centre de l'orbe à z = 0,240 m (survol au repos). Encombrement total, halo compris : 0,307 × 0,322 × 0,361 m, de z = 0,082 m à z = 0,443 m.
- Le rendu 03 montre la règle au sol (graduations tous les 10 cm, repère rouge à 30 cm) et une sphère de 6 cm couleur glue pour l'échelle.

## Parties

| Objet | Rôle |
|---|---|
| `Char_Pip_Guardian` | Racine (empty), nom de prefab Unity |
| `Pip_Rig` | Armature |
| `Pip_Shell` | Coque ivoire-doré à joints, bande équatoriale acier peinte dans la texture |
| `Pip_Core` | Noyau lumineux doré, dont la lueur fuit par les joints |
| `Pip_Face`, `Pip_FaceRim` | Fenêtre en verre sombre sur +Y où le visage s'affiche, et son cadre graphite |
| `Pip_EquatorTrim` | Liserés acier de la bande équatoriale, interrompus devant la fenêtre |
| `Pip_Camera` | Dôme-caméra au sommet |
| `Pip_Mic` | Grille de micro sous la fenêtre |
| `Pip_StatusLED`, `Pip_StatusLED_Ring` | LED d'état sur le côté avant droit |
| `Pip_Halo` | Anneau de lumière dorée au-dessus de l'orbe |
| `Pip_Base`, `Pip_BaseGlow` | Base sombre et anneau lumineux sous l'orbe |

## Textures PBR

| Texture | Contenu |
|---|---|
| `T_Pip_Shell_BaseColor.png` | Ivoire #DED6C4 réchauffé vers le doré, joints, bande acier #C8C5BD |
| `T_Pip_Shell_ORM.png` | Occlusion (R), rugosité (G), métallique (B), convention glTF |
| `T_Pip_Shell_Normal.png` | Normal map tangentielle des joints et de la bande |
| `T_Pip_Shell_Emission.png` | Lueur dorée qui fuit par les joints |
| `T_Pip_Face_Emission.png` | Atlas 2 × 2 des visages : neutre (bas gauche), attentif (bas droite), alerte (haut gauche), veille (haut droite) |

Palette de la station : ivoire, acier, graphite. Aucun texte, aucun logo.

## Rig simple

Os : `Pip_Root` → `Pip_Float` (flottement) → `Pip_Orient` (orientation) → `Pip_Halo` et `Pip_StatusLED`.
Les maillages sont parentés aux os (halo sur `Pip_Halo`, LED et son anneau sur `Pip_StatusLED`, le reste sur `Pip_Orient`). Le glTF contient un skin de 5 joints.

| Action | Durée (24 i/s) | Mouvement |
|---|---|---|
| `Pip_Float` | 96 images, boucle | montée de 1,2 cm, descente de 0,8 cm |
| `Pip_Orient` | 119 images | lacet ±35°, légère inclinaison |
| `Pip_HaloPulse` | 48 images, boucle | halo 1 → 1,06, LED 1 → 1,35 |
| `Pip_Alert` | 12 images | LED qui clignote (échelle 1,6), halo qui se contracte |

Dans le `.blend`, les actions sont rangées en pistes NLA muettes ; les sélectionner dans l'éditeur NLA ou d'actions pour les lire.

## Budget (PICO OS 6)

- Triangles : **4 596** au total (coque 960, liserés 720, halo 576, caméra 540, cadre 384, noyau 360, fenêtre 308, base lumineuse 240, micro 156, anneau LED 140, LED 120, base 92). Low-poly VR.
- Matériaux : **8** (`M_Pip_Shell`, `M_Pip_Core_Glow`, `M_Pip_Face`, `M_Pip_Graphite`, `M_Pip_Steel`, `M_Pip_Lens`, `M_Pip_Halo`, `M_Pip_StatusLED`). Pour réduire les draw calls dans la nef, on peut fusionner les maillages et regrouper graphite/acier/lentille dans un atlas.
- Le budget de scène reste ≤ 150 000 triangles et ≤ 12 matériaux ; cet asset dédié en prend une petite part.

## Vérifications faites

- Le `.blend` se rouvre en headless ; `Char_Pip_Guardian` est présent, textures embarquées.
- GLB : nœud `Char_Pip_Guardian`, skin `Pip_Rig`, 4 animations, 5 images de texture.
- FBX : réimporté dans Blender, racine, armature et 12 maillages présents, dimensions identiques ; 5 piles d'animation dans le fichier.
- Recherche des marques tierces interdites dans le script, les exports et le `.blend` : aucune occurrence.

## Points ouverts

- Le lore ne fixe ni couleur ni taille du Guardian ; le doré vient du prompt Blender (ref-07, « orbe Pip doré ») et la taille de la fourchette Ø 0,25–0,35 m.
- Le visage est une proposition : le lore dit seulement que le foyer peut lui donner un visage et une personnalité.
- Pip se déplace-t-il ou reste-t-il dans ses niches ? Question ouverte du level design ; le rig permet les deux.
- Changement de visage : dans Unity, décaler les UV ou l'offset de texture de `M_Pip_Face` d'une demi-tuile. Non fait ici : logique de jeu, projet Unity pas encore créé (T-000806).
