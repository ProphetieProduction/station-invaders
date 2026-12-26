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
└── tableau-01/
    ├── dossier-references.md          références réelles cotées, glue, robot, Pip, refuge, beats
    ├── level.blueprint.json           blueprint du Tableau 1 : 68 pièces, annotations, 7 beats
    ├── kit.catalogue.json             catalogue des 21 prefabs du kit du Tableau 1
    ├── planche-tableau-01.svg         planche cotée (plan, coupes, beats, manifeste)
    ├── build_greybox.py               fabrique le greybox modulaire du Tableau 1
    └── greybox/
        ├── pieces/                    une pièce .obj + .mtl par prefab SM_SI_…, plus le gabarit de la glue
        ├── tableau-01-assembled.obj   les 68 instances assemblées (un groupe par instance)
        └── greybox-report.json        vérification du greybox
```

## Tableau 1 — Sortir du sas de collecte

Une action, un lieu : la glue sort du sas de collecte d'échantillons et rejoint le premier refuge biologique (la plante en bocal), en lisant la patrouille du robot nettoyeur magnétique.

- 68 pièces modulaires, 21 prefabs, 7 beats, 8 passages, 4 voies de la glue.
- Dégagement mesuré sous les poignées IVA : 3,8 cm ; la glue de 6 cm s'y aplatit (minimum 2 cm).
- Aucun chevauchement entre pièces ; budget estimé de 35 192 triangles sur 150 000.
- Statut : **proposition à valider avant toute modélisation**. Rien n'est encore construit dans Unity à partir de ce blueprint.

## Utilisation

Depuis la racine du dépôt :

```bash
# Valider le blueprint (schéma, grilles, nomenclature, catalogue, passages, dégagements, chevauchements)
python3 LevelDesign/blueprint_check.py LevelDesign/tableau-01/level.blueprint.json

# Redessiner la planche cotée (refuse de dessiner si la validation échoue)
python3 LevelDesign/blueprint_planche.py LevelDesign/tableau-01/level.blueprint.json LevelDesign/tableau-01/planche-tableau-01
```

Dépendances : Python 3, `jsonschema` pour la validation, `cairosvg` pour l'export PNG (le SVG est produit même sans lui).

## Greybox modulaire du Tableau 1

`tableau-01/build_greybox.py` lit `level.blueprint.json` et `kit.catalogue.json`, puis fabrique une pièce greybox par prefab du kit, pièce par pièce, et la scène assemblée. Chaque pièce respecte l'emprise de son prefab au catalogue. La scène assemblée place les 68 instances à leur transformation du blueprint, avec un groupe `g <instance>__<prefab>` par instance, lisible dans Blender ou Unity.

```bash
# Greybox Z-up, en mètres, dans le repère du blueprint
python3 LevelDesign/tableau-01/build_greybox.py

# En plus, une copie Y-up pour Unity dans tableau-01/greybox/unity_y_up/
# (x, y, z) devient (x, z, -y), faces inversées pour rester tournées vers l'extérieur
python3 LevelDesign/tableau-01/build_greybox.py --unity-y-up
```

`greybox/pieces/SM_SI_Gauge_Glue_6cm.obj` est le gabarit de la glue : 6 cm de diamètre, aplatie à 2 cm. `greybox/greybox-report.json` vérifie le nombre de pièces et d'instances, les triangles face au budget, les boîtes englobantes face au catalogue, les chevauchements, et le dégagement de 3,8 cm sous les poignées IVA : la glue aplatie à 2 cm y passe, la glue entière de 6 cm non. Python 3 standard, sans dépendance externe.

`blueprint_check.py` vérifie aussi qu'aucune marque tierce, aucun chemin interne et aucun numéro de tâche interne n'apparaît dans le blueprint ou le catalogue.
