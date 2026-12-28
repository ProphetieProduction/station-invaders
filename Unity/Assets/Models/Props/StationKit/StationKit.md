# StationKit — props 3D de la vie et de la science à bord (Meridian 2049)

T-000814 · Station Invaders (PICO Space Program) · staging `Assets/Models/Props/StationKit/`

## Intention

Kit de props gameplay de la vie quotidienne et de la science à bord : les objets avec lesquels la glue
interagit. Style Everyday Machines de la nef (T-000804) : émail chaud, graphite, métal brossé, ivoire,
accents saturés réservés aux commandes, biseaux nets, palette du level design v3 (+10 % saturation),
lumière chaude de la baie Vénus. La nef `Blender/` n'est pas modifiée ; les props de la nef
(`Prop_CoffeeStation`, `Prop_CoffeePuddle`, `Prop_BioPlant`, `Prop_ElecNode`) gardent leurs noms pour
être remplacés ou complétés à l'intégration.

## Fichiers

| Fichier | Rôle |
|---|---|
| `build_station_kit.py` | Script Blender reproductible (Blender 5.2 LTS, headless), textures comprises |
| `StationKit.blend` | Source Blender, textures PBR empaquetées, une collection et une racine vide par prop |
| `StationKit.glb` / `StationKit.fbx` | Kit complet (7 racines `Prop_*`) |
| `Prop_*.glb` / `Prop_*.fbx` | Un export par prop, racine à l'origine |
| `textures/T_StationKit_*.png` | Atlas PBR (BaseColor, ORM, Normal, Emission) + dos de carte + plaques |
| `stationkit_planche.png` | Planche de rendus : les 7 props, échelle glue 6 cm, budget par prop |
| `stationkit_mesures.json` | Dimensions, triangles, matériaux et UV par prop |

Régénérer : `blender -b --factory-startup -P build_station_kit.py`

## Props

Chaque prop a une racine vide `Prop_<Nom>` à son origine (au sol, ou au dos de la platine pour les nœuds
muraux), face avant vers −Y dans Blender (+Z dans le glTF Y-up). 1 unité = 1 m.

| Racine | Contenu | Taille (X × Y × Z) |
|---|---|---|
| `Prop_CoffeeStation` | Station à café murale : platine ivoire, corps graphite, façade émail, bec, plateau égouttoir, réservoir latéral, 3 tasses à couvercle (~12 cm, bandes émail, feuille, signal), gobelet inox RF2 avec paille | 0,94 × 0,56 × 0,76 m |
| `Prop_CoffeePuddle` | Flaque de café principale, petites flaques, traînée de gouttes, goutte en apesanteur | 0,17 × 0,07 × 0,02 m |
| `Prop_BioPlant` | Plante en bocal : socle graphite, anneau lumineux chaud-menthe (îlot biologique lisible), verre clair, terre, feuillage, couvercle ivoire | 0,25 × 0,24 × 0,32 m |
| `Prop_HaldenCrate` | Trois caisses Halden Instruments (grande, petite empilée, moyenne au sol), renforts, sangles, poignées, plaques « HALDEN INSTRUMENTS » / « HALDEN TERMINUS 04 » | 1,24 × 0,48 × 0,68 m (ensemble) |
| `Prop_CardTable` | Table ronde du coin vie (quart pause), cartes à jouer maison (face : goutte aqua-menthe ; dos : motif émail), jetons, tasse à couvercle | 0,93 × 0,93 × 0,88 m |
| `Prop_LabConsole` | Console de labo Halden : caisson, portes, plan de travail, pupitre incliné avec écran à courbes, boutons, clavier, instrument à cadran, portoir d'éprouvettes, plaque Halden | 0,96 × 0,75 × 1,01 m |
| `Prop_ElecNode` | Trois variantes sous la racine : `Prop_ElecNode_Mesh` (boîtier à deux contacts, rack Bromo), `Prop_ElecNode_Panel_Mesh` (panneau à disjoncteurs), `Prop_ElecNode_Cable_Mesh` (câble dénudé / contact) ; variantes B et C décalées en +X (0,62 m et 1,15 m) | 1,76 × 0,19 × 0,68 m (ensemble) |

Les cartes utilisent des symboles maison, pas un jeu de cartes commercial.

## Budget par prop

| Prop | Triangles | Matériaux utilisés |
|---|---:|---|
| `Prop_CoffeeStation` | 2 768 | Atlas, Coffee |
| `Prop_CoffeePuddle` | 1 968 | Coffee |
| `Prop_BioPlant` | 1 136 | Atlas, Glass, PlantGlow |
| `Prop_HaldenCrate` | 2 034 | Atlas, Label, Label_Lot, Label_Terminus |
| `Prop_CardTable` | 2 782 | Atlas, CardBack |
| `Prop_LabConsole` | 2 292 | Atlas, Coffee, Glass, Label, PlantGlow |
| `Prop_ElecNode` (3 variantes) | 1 580 | Atlas |
| **Total kit** | **14 560** | **8 matériaux** |

Budget de la nef : props interactifs ≤ 22 000 triangles, ≤ 12 matériaux au total. Le kit entier tient sous
le plafond des props interactifs ; en jeu, chaque prop n'est instancié qu'au besoin.

## Matériaux et textures

- `M_StationKit_Atlas` : atlas 4 × 4 (1024²) — émail, graphite, acier brossé, caoutchouc, ivoire, signal,
  café, feuille, terre, face de carte, kraft, menthe, chrome, ambre, écran, sangle. BaseColor, ORM
  (occlusion / rugosité / métal), Normal, Emission (écran, voyants menthe et ambre).
- `M_StationKit_Glass` : verre clair (transmission), bocal et éprouvettes.
- `M_StationKit_Coffee` : café brun chaud brillant.
- `M_StationKit_PlantGlow` : anneau lumineux du bocal et liquide menthe.
- `M_StationKit_Label`, `M_StationKit_Label_Lot`, `M_StationKit_Label_Terminus` : plaques Halden Instruments.
- `M_StationKit_CardBack` : dos des cartes.

UV0 `UVMap` pour les finitions, UV1 `UV1_Lightmap` pour les cartes de lumière. Dans Unity : verre en
transparent ; ORM à séparer selon le pipeline (URP Lit : Metallic = B, Smoothness = 1 − G).
Export : GLB Y-up ; FBX −Z avant, Y haut, FBX_SCALE_ALL ; textures embarquées.

## Vérifications

- `.blend`, `StationKit.glb`, `StationKit.fbx` et exports par prop rouverts dans Blender : 7 racines
  `Prop_CoffeeStation`, `Prop_CoffeePuddle`, `Prop_BioPlant`, `Prop_HaldenCrate`, `Prop_CardTable`,
  `Prop_LabConsole`, `Prop_ElecNode`, 14 560 triangles, 2 canaux UV, hauteur 1,015 m (console) conservée.
- Low-poly VR : 1 136 à 2 782 triangles par prop.
- Planche de rendus lisible, échelle vérifiée avec une sphère glue de 6 cm près des tasses de 12 cm.
- Aucune marque tierce : plaques limitées aux noms autorisés (Halden Instruments, Terminus) ; aucun logo réel
  sur les caisses ; pas de texte de marque sur les écrans.
