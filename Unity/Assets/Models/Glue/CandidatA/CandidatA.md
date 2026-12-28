# Glue vénusienne — Candidat A (organique bioluminescent)

*Station Invaders · PICO Space Program · T-000807 · proposition de Sony, à juger par Arthur puis Steve. Rien ici n'est approuvé tant que Steve ne l'a pas choisi.*

Direction A : membrane translucide aqua-menthe pâle, lueur interne douce (noyau lumineux visible à travers la membrane), matière vivante et lisse, grands yeux sombres brillants et petit sourire (ref-04, ref-06). La glue ne parle pas ; elle s'exprime par sa forme.

## Fichiers

| Fichier | Rôle |
|---|---|
| `build_glue_candidat_a.py` | Script Blender reproductible (Blender 5.2 LTS, headless) qui reconstruit tout |
| `Glue_CandidatA.blend` | Source : objet `Char_Glue` et ses parties, shape keys, scène de revue |
| `Glue_CandidatA.glb` | Export glTF binaire, Y en haut, morph targets inclus |
| `Glue_CandidatA.fbx` | Export FBX (-Z avant, Y haut, FBX_SCALE_ALL) |
| `candidatA-repos.png`, `candidatA-gonfle.png`, `candidatA-ecrase.png` | Rendus de validation (1280 × 1280, Cycles), copies dans `renders/` |
| `renders/mesures.json` | Mesures écrites par le script |

Rejouer : `"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python-exit-code 1 -P build_glue_candidat_a.py` depuis ce dossier, puis recopier les trois PNG de `renders/` à la racine du dossier.

## Échelle et formes (mesurées dans Blender, 1 unité = 1 m, Z en haut ; base posée à z = 0)

| Shape key | Hauteur | Largeur × profondeur | Écart de hauteur | Lecture |
|---|---|---|---|---|
| `repos` | 0,0600 m | 0,0421 × 0,0434 m | référence | œuf arrondi ~6 cm, petits lobes de pied (ref-06) |
| `gonfle` | 0,0840 m | 0,0808 × 0,0818 m | +40 % | vessie de flottaison : bulle ronde, lobes rentrés |
| `ecrase` | 0,0420 m | 0,0566 × 0,0566 m | −30 % | passage en fissure : aplatie, étalée en flaque à lobes |

Dans le `.blend`, les trois shape keys s'appellent `repos` (base), `gonfle` et `ecrase`, sur `Char_Glue` comme sur chaque partie (yeux, reflets, bouche, noyau), pour que le visage suive la déformation. Le fichier est enregistré sur `repos`. Dans le `.glb`, la forme de base est `repos` et les morph targets exportés sont `gonfle` et `ecrase` (glTF ne liste pas la base comme cible). Poids 0 → 1 pour passer de `repos` à la forme.

## Correction après refus (bouche)

Cause : dans `place_extra`, après le placement au repos, le paramètre du tube de la bouche était relu dans `v.co.x`, devenu une coordonnée monde ; `gonfle` et `ecrase` écrasaient donc la bouche en un point. Le paramètre et la section du tube sont maintenant lus dans la copie d'origine `BASES`, jamais dans `v.co`.

Largeur mesurée du petit sourire (`Glue_Mouth`, étendue en X) :

| Forme | `.blend` | `.glb` |
|---|---|---|
| `repos` | 9,63 mm | 9,63 mm |
| `gonfle` | 19,46 mm | 19,46 mm |
| `ecrase` | 14,79 mm | 14,79 mm |

Le sourire sombre reste visible et suit la déformation dans les trois formes, comme les yeux.

## Budget (PICO OS 6)

- Triangles : **7 724** au total (corps 4 992, noyau 720, deux yeux 720 chacun, bouche 236, deux reflets d'œil 168 chacun), identique dans les trois formes. Cible ≤ 8 000 : respectée.
- Matériaux : **2**. `M_Glue_Membrane_Bio` (membrane, noyau, reflets des yeux) et `M_Glue_Inner_Dark` (yeux, bouche).
- Objets : 7 maillages, parties de `Char_Glue` (parent). On peut les fusionner en un seul maillage à deux primitives pour réduire les draw calls.

## Matériau translucide

`M_Glue_Membrane_Bio` : gel vivant menthe, translucide, surface humide satinée (rugosité 0,16, vernis 0,45 à rugosité 0,14), IOR 1,36, transmission 0,80, subsurface 0,18.
- Iridescence légère : nappes diagonales ondulées (Wave Texture) passant par menthe, bleu, lilas, rose et doré, mélangées à 75 % avec la menthe de base ; la même nappe teinte le vernis. Film mince (IOR 1,33, épaisseur 300 à 700 nm) en complément.
- Lueur interne douce : le noyau `Glue_Core_Glow`, élargi (× 1,45), porte l'attribut de maillage `bio_core` = 1 ; le shader lui donne une émission menthe de force 3,5, visible à travers la membrane comme une masse lumineuse. La membrane elle-même émet doucement (0,66 à 1,1 selon l'angle). Volume interne : brume menthe légère (densité 6, émission 8).
- Micro-relief mou : bump très faible sur un bruit fin, pour éviter l'aspect verre poli.
- Export glTF : `KHR_materials_transmission`, `KHR_materials_ior`, `KHR_materials_clearcoat`, `KHR_materials_specular`, `KHR_materials_emissive_strength`. Les nappes procédurales, le volume et l'attribut `bio_core` ne passent pas tels quels en glTF : la couleur de base et l'émission exportées sont les valeurs par défaut. Pour Unity, prévoir de cuire la couleur irisée et l'émission du noyau en textures, ou de reproduire la lueur par un shader.

`M_Glue_Inner_Dark` : noir bleuté brillant, vernis 1,0, pour les yeux et la bouche.

Note Unity : la transmission glTF demande un shader compatible (par exemple le mode Transparent avec réfraction du matériau, selon le pipeline choisi). Sinon, repli simple : surface transparente alpha ~0,55 avec la même couleur et une légère émission. À régler quand le projet Unity existera (T-000806).

## Nomenclature et revue

- Collection exportée : `Char_Glue` (`Char_Glue`, `Glue_Core_Glow`, `Glue_Eye_L`, `Glue_Eye_R`, `Glue_EyeHighlight_L`, `Glue_EyeHighlight_R`, `Glue_Mouth`).
- Collections non exportées : `Review_Stage` (sol et règle graduée tous les 1 cm, repère rouge à 6 cm) et `Lighting_Refs` (lumière chaude dorée de la baie, d'après ref-07 ; lampes en disque pour des reflets ronds et doux).
- Aucune marque tierce, aucun texte, aucun logo.
- Non fait ici : rig d'animation, locomotion, candidats B et C, décor de la nef.
