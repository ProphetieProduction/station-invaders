# Le Petit (échantillon de glue) + capsule de confinement lumineuse

T-000813 · Station Invaders (PICO Space Program) · staging `Assets/Models/Props/KidSample/`

## Intention

Le Petit est le jeune spécimen de glue, prélevé par erreur avec un échantillon dans les nuages de Vénus
et étudié au labo Halden Instruments, enfermé dans le caisson R-12. C'est lui que la glue joue à récupérer.
Il doit se lire comme un **bébé de la glue**, émouvant sans un mot : même gel aqua-menthe translucide et
légèrement iridescent, même pied festonné, mais une goutte plus ronde et plus trapue, une tête proportionnellement
plus grosse, des yeux encore plus grands et rapprochés, des joues roses, une petite bouche en « o » d'appel,
et deux petits bras de gelée. Un noyau lumineux bat doucement à l'intérieur.

La capsule est un petit bocal de confinement de labo : socle graphite sur trois pieds, bagues en acier brossé,
cylindre de verre clair, couvercle ivoire bombé, petit loquet frontal, et trois éléments lumineux aqua-menthe
(anneau du socle, anneau du haut, voyant du couvercle) qui reprennent la couleur de la glue : la capsule
« répond » à la lueur du Petit.

## Fichiers

| Fichier | Rôle |
|---|---|
| `build_kid_sample.py` | Script Blender reproductible (Blender 5.2 LTS, headless), textures comprises |
| `KidSample.blend` | Source Blender, textures PBR empaquetées, animation active |
| `KidSample.glb` | Export glTF binaire (Petit + capsule, morph targets, animation, textures incluses) |
| `KidSample.fbx` | Export FBX (Petit + capsule, shape keys, animation, textures embarquées) |
| `textures/T_KidSample_*.png` | Textures PBR : BaseColor, Normal, ORM (occlusion / rugosité / métal), Emission |
| `kidsample_01_petit.png` | Le Petit seul, trois quarts |
| `kidsample_02_capsule.png` | Le Petit dans sa capsule lumineuse |
| `kidsample_03_appel_echelle.png` | Appel (image 18) à côté de la silhouette d'une glue adulte de 6 cm (référence non exportée) |
| `kidsample_mesures.json` | Dimensions, triangles, matériaux, shape keys, animation |

Régénérer : `blender -b --factory-startup -P build_kid_sample.py`

## Hiérarchie et nomenclature

```
Prop_KidSample                      (racine vide, origine au sol de la capsule)
├── Prop_KidSample_Petit            gel + visage, shape keys
├── Prop_KidSample_Noyau            noyau lumineux interne
├── Prop_KidSample_Capsule          socle, bagues, couvercle, loquet, anneaux lumineux
└── Prop_KidSample_Capsule_Verre    cylindre de verre
```

Le Petit est livré **dans** la capsule, posé sur le plateau intérieur. Pour le montrer seul, le sortir de la
capsule (il est posé sur z = 0,013 m) ou masquer la capsule. Aucune logique de libération n'est fournie.
Le caisson R-12 de la nef (T-000804) n'est pas modifié : la capsule est un prop distinct, à placer dans R-12.

## Échelle

1 unité = 1 m. Face vers −Y dans Blender (+Z dans le glTF, convention Y-up).

| Objet | Hauteur | Largeur | Profondeur |
|---|---|---|---|
| Petit (repos) | **2,80 cm** (plage du level design : 2,5–3 cm, ≈ 0,5 glue) | 3,14 cm bras compris | 2,71 cm |
| Capsule | 6,32 cm | 5,42 cm | 5,44 cm |
| Glue adulte (référence) | 6,0 cm | — | — |

## Animation d'appel : `Kid_Appel`

Boucle de 2 s, images 1 à 49 à 24 i/s (l'image 49 = l'image 1).

- `pulse` : le corps se gonfle doucement puis se tasse (deux pulsations par boucle).
- `appel` : le Petit se redresse, tend ses petits bras vers l'avant, ouvre sa bouche en « o ».
- petit bond vertical de 3,2 mm au moment où les bras se tendent, puis un rebond plus petit.
- `clin_oeil` : un clignement.
- le noyau lumineux pulse et suit le bond (`Kid_Appel_Noyau`).

Présent dans le `.blend`, le `.glb` (canaux translation + poids des morph targets du Petit, translation + échelle du noyau)
et le `.fbx` (vérifié par réimport).

## Budget

- **11 012 triangles** au total : Petit 6 128, noyau 440, capsule 3 932, verre 512.
- **5 matériaux** : `M_KidSample_Gel_AquaMenthe`, `M_KidSample_Visage`, `M_KidSample_Noyau`, `M_KidSample_Capsule`, `M_KidSample_Verre`.

## Matériaux et textures

- `M_KidSample_Gel_AquaMenthe` : Principled, transmission 0,88, IOR 1,36, coat 1,0 ; couleur de base aqua-menthe
  lue dans `T_KidSample_Gel_BaseColor`, bord rose-lilas par Fresnel (légère iridescence) ; émission faible depuis
  `T_KidSample_Gel_Emission`. Rugosité dans `T_KidSample_Gel_ORM` (G), normale `T_KidSample_Gel_Normal`.
- `M_KidSample_Visage` : opaque brillant ; couleur par attribut de sommets `Col` (noir yeux, blanc reflets,
  rose joues, bordeaux bouche).
- `M_KidSample_Noyau` : émissif aqua-menthe (force 3).
- `M_KidSample_Capsule` : atlas 2×2 — graphite (bas gauche), acier brossé (bas droite), ivoire (haut gauche),
  anneau lumineux (haut droite). BaseColor, ORM, Normal, Emission (force 4).
- `M_KidSample_Verre` : transmission 1,0, IOR 1,45, alpha 0,18 ; BaseColor, ORM, Normal.

Dans Unity : gel et verre en matériau transparent/translucide ; ORM à séparer selon le pipeline (URP Lit :
Metallic = B, Smoothness = 1 − G). La pulsation lumineuse du noyau est une animation d'échelle, donc exportée ;
une éventuelle variation d'intensité d'émission se piloterait dans Unity.

## Vérifications

- `.blend`, `.glb` et `.fbx` rouverts : objets, shape keys `pulse`, `appel`, `clin_oeil` et animation présents.
- Échelle : Petit 2,8 cm contre glue adulte 6 cm (rendu 03).
- Aucune marque tierce, aucun texte, aucun logo.
