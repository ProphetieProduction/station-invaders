# Robot nettoyeur magnétique — Prop_CleanerBot

*Station Invaders · PICO Space Program · T-000811 · livré par Colette, à vérifier par Arthur. Dossier de staging : sera copié tel quel dans `Unity/Assets/` quand le projet Unity existera (T-000806).*

Le robot nettoyeur magnétique de la station est le pire ennemi de la glue : il aspire les flaques et la glue, et ses aimants le collent aux surfaces (sols, murs, passerelles, parois de la voûte). Machine ordinaire de station, un peu menaçante mais comique : deux gros yeux ronds sous des sourcils rouges froncés, une bouche-grille à « dents » claires qui avale la glue, deux brosses latérales rotatives à trois bras, un anneau LED d'état sur le dessus. Aucun logo, aucun texte, aucune marque.

## Fichiers

| Fichier | Rôle |
|---|---|
| `build_cleaner_bot.py` | Script Blender reproductible (Blender 5.2 LTS, headless) : textures, modèle, animations, exports, rendus, mesures |
| `Prop_CleanerBot.blend` | Source : `Prop_CleanerBot` (empty racine) et ses parties, actions et pistes NLA, scène de rendu |
| `Prop_CleanerBot.glb` | Export glTF binaire, Y en haut, animations incluses, textures incorporées |
| `Prop_CleanerBot.fbx` | Export FBX (-Z avant, Y haut, FBX_SCALE_ALL, textures incorporées) |
| `textures/T_CleanerBot_BaseColor.png` | Couleur de base, atlas 1024 × 1024 en tuiles (ivoire usé, rouge, graphite, métal, cuivre des aimants…) |
| `textures/T_CleanerBot_ORM.png` | Occlusion (R), rugosité (G), métal (B), 1024 × 1024 |
| `textures/T_CleanerBot_Normal.png` | Normales (OpenGL, +Y), 1024 × 1024 |
| `textures/T_CleanerBot_Emission.png` | Masque d'émission de l'anneau LED, 1024 × 1024 |
| `render_01_trois_quarts.png` | Trois-quarts avant, état patrouille (LED cyan-vert) |
| `render_02_dessous_aimants.png` | Dessous : six aimants cerclés de cuivre, bouche d'aspiration centrale, brosses |
| `render_03_aspiration_echelle_glue.png` | Aspiration, LED rouge-orangé, sphère de glue de 6 cm pour l'échelle |
| `cleanerbot_mesures.json` | Mesures écrites par le script |

Rejouer, depuis ce dossier :

```
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup -P build_cleaner_bot.py
```

## Objets

| Objet | Rôle |
|---|---|
| `Prop_CleanerBot` | Racine (empty), à instancier |
| `Prop_CleanerBot_Body` | Coque, yeux, sourcils, bouche-grille, pare-chocs, dessous et aimants |
| `Prop_CleanerBot_Brush_L`, `Prop_CleanerBot_Brush_R` | Brosses latérales rotatives (origine sur leur axe) |
| `Prop_CleanerBot_IntakeFlap` | Lèvre d'aspiration devant la bouche, s'ouvre pendant l'aspiration |
| `Prop_CleanerBot_SuctionDisc` | Disque d'aspiration sous la bouche, pulse pendant l'aspiration |
| `Prop_CleanerBot_LED` | Anneau LED du dessus et LED frontale, matériau `M_CleanerBot_LED` |

## Échelle et budget (mesurés dans Blender, 1 unité = 1 m, Z en haut, base à z = 0)

- Dimensions hors tout, brosses comprises : **0,537 × 0,463 × 0,157 m**. Corps ≈ 0,45 m de diamètre, hauteur ≈ 0,15 m, conforme au level design v3.
- Triangles : **5 792** ; sommets : 3 036. Low-poly VR.
- Matériaux : **2** (`M_CleanerBot_Body`, `M_CleanerBot_LED`).
- UV0 (`UVMap`) projeté par face pour l'atlas ; seconde couche `UVLightmap` dépliée en smart project pour un éventuel lightmap.

## Animations (48 images, 24 i/s)

| Animation | Objet | Contenu |
|---|---|---|
| `Anim_Brushes_Rotate_L`, `Anim_Brushes_Rotate_R` | brosses | deux tours, sens opposés, boucle |
| `Anim_Magnetic_Suction_Body` | corps | légère compression et bascule vers la glue |
| `Anim_Magnetic_Suction_Flap` | lèvre | ouverture de la bouche d'aspiration |
| `Anim_Magnetic_Suction_Disc` | disque | pulsation de l'aspiration |
| `Anim_LED_Patrol` + `Anim_LED_Patrol_Ring` | matériau LED, anneau | vert doux, respiration lente ; anneau qui gonfle à peine |
| `Anim_LED_Detect` + `Anim_LED_Detect_Ring` | matériau LED, anneau | ambre, clignotement ; anneau qui tressaute |
| `Anim_LED_Suction` + `Anim_LED_Suction_Ring` | matériau LED, anneau | rouge, pulsation rapide ; anneau qui pulse |

Dans le `.blend`, chaque animation est une action rangée sur une piste NLA du même nom, coupée (mute) par défaut ; l'état de repos enregistré est la patrouille. Pour la lire : démuter la piste voulue dans l'éditeur NLA, ou assigner l'action.

Exports : le `.glb` contient les huit animations d'objets (`Anim_Brushes_Rotate_L/R`, `Anim_Magnetic_Suction_Body/Flap/Disc`, `Anim_LED_Patrol_Ring`, `Anim_LED_Detect_Ring`, `Anim_LED_Suction_Ring`). Le changement de **couleur** de la LED est une animation de nœud de matériau, que glTF et FBX ne transportent pas : dans Unity, piloter la couleur et l'intensité d'émission de `M_CleanerBot_LED` selon l'état (patrouille vert, détection ambre, aspiration rouge), en jouant l'animation d'échelle de l'anneau correspondante. Le `.glb` est exporté avec la LED en vert de patrouille.

## Vérifications faites

- Script rejoué en entier sans erreur ; `.blend`, `.glb`, `.fbx` régénérés.
- Recherche de marques tierces (noms de fichiers, script, fiche, mesures, contenu texte des `.blend`, `.glb`, `.fbx`) : aucune occurrence.
- Rendus relus : visage lisible, dessous et aimants visibles, glue de 6 cm à côté pour l'échelle, LED distincte entre patrouille et aspiration.

## Hors périmètre

IA et scripts Unity, intégration dans la nef, sons. Le level design peut nommer ce robot autrement dans la nef ; rien n'a été modifié dans `Blender/` ni dans `Docs/`.
