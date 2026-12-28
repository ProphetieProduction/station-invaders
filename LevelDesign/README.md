# Station Invaders — Level design modulaire

Ce dossier contient les blueprints cotés du level design modulaire de **Station Invaders**. La nef n'est plus produite d'un seul bloc : chaque zone est d'abord recherchée, dessinée en blueprint coté, puis assemblée pièce par pièce avec un kit de prefabs `SM_SI_…` en trois couches (structure, architecture, habillage).

La méthode complète est décrite dans [`Docs/methode-level-design-modulaire.md`](../Docs/methode-level-design-modulaire.md).

## Contenu

```
LevelDesign/
├── README.md                          ce fichier
├── blueprint_check.py                 valide un blueprint avant toute modélisation
├── blueprint_planche.py               dessine la planche cotée d'un tableau (SVG + PNG)
├── schema/
│   └── level.blueprint.schema.json    schéma du format grok.level.blueprint/1
├── tableau-01/
│   ├── dossier-references.md          références réelles cotées, glue, robot, Pip, refuge, beats
│   ├── level.blueprint.json           blueprint du Tableau 1 : 68 pièces, annotations, 7 beats
│   ├── kit.catalogue.json             catalogue des 21 prefabs du kit du Tableau 1
│   ├── planche-tableau-01.svg         planche cotée (plan, coupes, beats, manifeste)
│   ├── planche-tableau-01.png         même planche en image
│   ├── build_greybox.py               fabrique le greybox modulaire du Tableau 1
│   └── greybox/
│       ├── pieces/                    une pièce .obj + .mtl par prefab SM_SI_…, plus le gabarit de la glue
│       ├── tableau-01-assembled.obj   les 68 instances assemblées (un groupe par instance)
│       └── greybox-report.json        vérification du greybox
├── tableau-02/
│   ├── dossier-references.md          références spatiales (ISS Galley, APH, ISPR), café, reflet RF2, beats
│   ├── level.blueprint.json           blueprint du Tableau 2 : 91 pièces, annotations, 7 beats
│   ├── kit.catalogue.json             catalogue des 22 prefabs (15 réutilisés + 7 nouveaux)
│   ├── planche-tableau-02.svg         planche cotée (plan, coupes, beats, manifeste)
│   ├── planche-tableau-02.png         même planche en image
│   ├── build_greybox.py               fabrique le greybox modulaire du Tableau 2
│   └── greybox/
│       ├── pieces/                    une pièce .obj + .mtl par prefab SM_SI_…, plus le gabarit de la glue
│       ├── tableau-02-assembled.obj   les 91 instances assemblées (un groupe par instance)
│       └── greybox-report.json        vérification du greybox
└── tableau-03/
    ├── dossier-references.md          références spatiales (ISS Destiny UDP, MSG, Veggie/EDEN), élec., reflet RF3, beats
    ├── level.blueprint.json           blueprint du Tableau 3 : 108 pièces, annotations, 7 beats
    ├── kit.catalogue.json             catalogue des 23 prefabs (14 réutilisés + 9 nouveaux)
    ├── planche-tableau-03.svg         planche cotée (plan, coupes, beats, manifeste)
    ├── planche-tableau-03.png         même planche en image
    ├── build_greybox.py               fabrique le greybox modulaire du Tableau 3
    └── greybox/
        ├── pieces/                    une pièce .obj + .mtl par prefab SM_SI_…, plus le gabarit de la glue
        ├── tableau-03-assembled.obj   les 108 instances assemblées (un groupe par instance)
        └── greybox-report.json        vérification du greybox
```

## Tableau 1 — Sortir du sas de collecte

Une action, un lieu : la glue sort du sas de collecte d'échantillons et rejoint le premier refuge biologique (la plante en bocal), en lisant la patrouille du robot nettoyeur magnétique.

- 68 pièces modulaires, 21 prefabs, 7 beats, 8 passages, 4 voies de la glue.
- Dégagement mesuré sous les poignées IVA : 3,8 cm ; la glue de 6 cm s'y aplatit (minimum 2 cm).
- Aucun chevauchement entre pièces ; budget estimé de 35 192 triangles sur 150 000.
- Statut : **proposition à valider avant toute modélisation**.

## Tableau 2 — Traverser le coin vie par la station à café

Une action, un lieu : depuis la plante du seuil, la glue boit du café à la station **H22** (boost ×1,5 pendant ~15 s, gag du reflet sur le gobelet inox **RF2**) et pose une flaque-leurre pour détourner le robot nettoyeur magnétique, afin d'atteindre la mini-serre lumineuse **H23** (grand îlot-refuge permanent de rayon 2,5 m) avant le malaise hors bulle.

- 91 pièces modulaires, 22 prefabs (15 réutilisés du Tableau 1 + 7 nouveaux), 7 beats, 7 passages, 3 voies de la glue.
- Dégagement mesuré sous les 2 poignées IVA au sol : 3,8 cm (glue aplatie 2 cm).
- Aucun chevauchement entre pièces ; budget estimé de 33 730 triangles sur 150 000 (greybox : 4 284 triangles).
- Statut : **proposition à valider avant toute modélisation**.

## Tableau 3 — Traverser le couloir technique Halden par charge électrique

Une action, un lieu : depuis la plante du seuil (Quart 3 · Veille), la glue absorbe une charge électrique sur le nœud Bromo (~12 s), découvre son reflet électrisé sur la vitre du caisson Halden **RF3**, court-circuite le robot nettoyeur magnétique ou active le relais Halden, puis rejoint la **serre verticale hydroponique** (grand îlot-refuge permanent de rayon 2,5 m) au pied de la montée vers **R-12**.

- 108 pièces modulaires, 23 prefabs (14 réutilisés des Tableaux 1–2 + 9 nouveaux), 7 beats, 7 passages, 3 voies de la glue.
- Dégagement mesuré sous les 2 poignées IVA au sol : 3,8 cm (glue aplatie 2 cm).
- Aucun chevauchement entre pièces ; budget estimé de 43 894 triangles sur 150 000 (greybox : 6 516 triangles).
- Statut : **proposition à valider avant toute modélisation**.

## Utilisation

Depuis la racine du dépôt :

```bash
# Valider un blueprint (schéma, grilles, nomenclature, catalogue, passages, dégagements, chevauchements)
python3 LevelDesign/blueprint_check.py LevelDesign/tableau-01/level.blueprint.json
python3 LevelDesign/blueprint_check.py LevelDesign/tableau-02/level.blueprint.json
python3 LevelDesign/blueprint_check.py LevelDesign/tableau-03/level.blueprint.json

# Redessiner la planche cotée (refuse de dessiner si la validation échoue)
python3 LevelDesign/blueprint_planche.py LevelDesign/tableau-01/level.blueprint.json LevelDesign/tableau-01/planche-tableau-01
python3 LevelDesign/blueprint_planche.py LevelDesign/tableau-02/level.blueprint.json LevelDesign/tableau-02/planche-tableau-02
python3 LevelDesign/blueprint_planche.py LevelDesign/tableau-03/level.blueprint.json LevelDesign/tableau-03/planche-tableau-03
```

Dépendances : Python 3, `jsonschema` pour la validation, `cairosvg` pour l'export PNG (le SVG est produit même sans lui).

## Greybox modulaire

`build_greybox.py` (dans `tableau-01/`, `tableau-02/` et `tableau-03/`) lit `level.blueprint.json` et `kit.catalogue.json`, puis fabrique une pièce greybox par prefab du kit, pièce par pièce, et la scène assemblée. Chaque pièce respecte l'emprise de son prefab au catalogue. La scène assemblée place toutes les instances à leur transformation du blueprint, avec un groupe `g <instance>__<prefab>` par instance, lisible dans Blender ou Unity.

```bash
# Greybox Z-up, en mètres, dans le repère du blueprint
python3 LevelDesign/tableau-01/build_greybox.py
python3 LevelDesign/tableau-02/build_greybox.py
python3 LevelDesign/tableau-03/build_greybox.py

# En plus, une copie Y-up pour Unity dans greybox/unity_y_up/
# (x, y, z) devient (x, z, -y), faces inversées pour rester tournées vers l'extérieur
python3 LevelDesign/tableau-02/build_greybox.py --unity-y-up
```

Les fichiers `.obj` et `.mtl` produits sont du texte pur et déterministe : deux exécutions sans changement du blueprint produisent exactement les mêmes fichiers.
