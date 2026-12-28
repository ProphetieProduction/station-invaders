# Tableau 3 — Traverser le couloir technique Halden par charge électrique : dossier de références

*Station Invaders · Prophétie Production · proposition à valider avant modélisation*

## 1. Intention de jeu (une action, un lieu)

- **Lieu :** couloir technique Halden Instruments et racks Bromo de la grande nef, travées T3–T4, côté −Y (`x` de −3,5 à +3,5 m, `y` de −6,5 à −1,5 m, `z` de 0 à 4,0 m), dans le prolongement direct de la sortie du Tableau 2 (`−3,80 ; −3,50`) vers la montée du caisson **R-12** (`+X`).
- **Action unique :** absorber une **charge électrique** (~12 s) sur le nœud de distribution Bromo, utiliser cette charge pour **court-circuiter le robot nettoyeur magnétique** (~6 s) ou **activer le relais magnétique Halden**, puis rejoindre la **serre verticale hydroponique** (grand îlot-refuge permanent de rayon 2,5 m) au pied de la montée vers **R-12** avant le malaise hors bulle (~20 s).
- **Ce que le joueur apprend sans texte :**
  1. La **charge électrique (condensateur)** : contact avec le nœud Bromo → crépitement ambre-menthe dans le corps translucide de la glue (~12 s).
  2. Le **double usage tactique** de la charge : neutraliser temporairement le robot nettoyeur magnétique plus actif du Quart 3, ou alimenter le relais de verrouillage Halden.
  3. Le **gag du reflet RF3** sur la vitre du caisson d'observation Halden (`SM_SI_Archi_Halden_LabCase_RF3_01`) : la glue voit son reflet électrisé et sursaute.
  4. La **verticalité de service** : grimper au banc Halden par la poignée IVA verticale et enchaîner deux lancers Lone Echo (ou dérive douce en vessie de flottaison) par le pont de gaines suspendu (1,75 m).

## 2. Références spatiales réelles et cotes retenues

Conformément à la méthode modulaire du studio (`Docs/methode-level-design-modulaire.md`), chaque nouveau gabarit est ancré sur une référence spatiale orbitale réelle puis décliné en pièce modulaire `SM_SI_*` :

| Élément du Tableau 3 | Référence spatiale réelle | Cotes réelles | Gabarit retenu (m) | Prefab `SM_SI_*` |
|---|---|---|---|---|
| **Racks de puissance Bromo** | NASA ISS **ISPR** (*International Standard Payload Rack*) | 2,00 × 1,05 × 0,859 m (1,571 m³) | 1,05 × 0,86 × 2,00 m | `SM_SI_Archi_Rack_Bromo_01` *(réutilisé)* |
| **Panneau électrique Bromo** | NASA ISS **Destiny Lab / Columbus UDP** (*Utility Distribution Panel*) & SPDA | ~0,60 × 0,24 × 0,80 m | 0,60 × 0,24 × 0,80 m | `SM_SI_Archi_Elec_Panel_01` *(nouveau)* |
| **Banc d'essais Halden** | NASA ISS **Microgravity Science Glovebox (MSG)** / Columbus Biolab workbench | plan de travail à 0,90 m, prof. 0,70 m | 1,40 × 0,70 × 0,90 m | `SM_SI_Archi_Halden_Bench_01` *(nouveau)* |
| **Caisson vitré Halden (RF3)** | NASA ISS **MSG** observation hood (hotte vitrée frontale) | ~1,00 × 0,56 × 0,76 m | 1,00 × 0,56 × 0,76 m (posé sur banc à z = 0,90 m) | `SM_SI_Archi_Halden_LabCase_RF3_01` *(nouveau)* |
| **Serre verticale refuge** | NASA ISS **Veggie / Ohalo-III / EDEN ISS** tour hydroponique verticale | demi-rack ISPR ~1,00 × 0,70 × 2,00 m | 1,00 × 0,70 × 2,00 m (refuge rayon 2,5 m) | `SM_SI_Archi_Vertical_Greenhouse_01` *(nouveau)* |
| **Pont de gaines suspendu** | NASA ISS **Destiny Standoff Cable Raceway** & gaine utilitaire haute | ~0,28 × 0,18 m, modules de 1,00 m | 1,00 × 0,28 × 0,18 m (à z = 1,75 m) | `SM_SI_Archi_Conduit_Bridge_01` *(nouveau)* |
| **Nœud électrique Bromo** | NASA ISS **RPCM** (*Remote Power Controller Module*) / prise 120 V DC | boîtier contact ~0,26 × 0,14 × 0,26 m | 0,26 × 0,14 × 0,26 m | `SM_SI_Dress_Elec_Node_01` *(nouveau)* |
| **Relais magnétique Halden** | Boîtier relais de verrouillage d'écoutille orbitale ISS | ~0,24 × 0,12 × 0,30 m | 0,24 × 0,12 × 0,30 m | `SM_SI_Dress_Lock_Relay_01` *(nouveau)* |
| **Bloc-batterie modulaire** | NASA ISS **ORU Battery Pack** portable de laboratoire | ~0,36 × 0,24 × 0,22 m | 0,36 × 0,24 × 0,22 m | `SM_SI_Dress_Battery_Pack_01` *(nouveau)* |
| **Balise de veille (Quart 3)** | Balise basse consommation de module orbital | Ø ~0,14 × 0,18 m | 0,14 × 0,14 × 0,18 m | `SM_SI_Dress_Warning_Beacon_01` *(nouveau)* |
| **Poignées IVA au sol** | Barres de maintien IVA ISS (*handrails*) | dégagement standard 3,8 cm | 0,50 × 0,03 × 0,053 m (dégagement 3,8 cm) | `SM_SI_Archi_Handrail_IVA_50cm_01` *(réutilisé)* |

## 3. Échelle de la glue, passages et dégagements

- **Glue au repos :** Ø 0,06 m (6 cm), hauteur des yeux 0,05 m.
- **Glue aplatie :** hauteur minimale 0,02 m (2 cm).
- **Poignées IVA au sol (`T3_rail_floor_W` devant le panneau électrique et `T3_rail_floor_E` sur le caillebotis devant le relais) :** dégagement réel mesuré de **3,8 cm** entre le sol (`z = 0`) et le dessous de la barre. La glue entière (6 cm) ne passe pas ; la glue aplatie (2 cm) passe et s'y cache hors de portée du robot nettoyeur.
- **Tranchée centrale en caillebotis (`y = −4`) :** continuité visuelle des câbles sous plancher entre les racks Bromo Ouest et Est ; axe principal de la patrouille du robot nettoyeur.
- **Sortie vers R-12 (`x = +3,25 ; y = −3,75`) :** ouverture cadrée de **2,22 m** entre la serre verticale (`−Y`) et le rack Bromo Nord (`+Y`), donnant directement sur l'ascension vers **R-12** (Tableau 4).

## 4. Voies, beats et patrouille

### Trois voies jouables (sans impasse)
1. **Voie principale — Charge électrique + relais Halden :** départ plante d'entrée → abri sous la poignée IVA Ouest (3,8 cm) → marchepied bloc-batterie → charge au nœud Bromo (`z = 1,15 m`) → banc Halden & reflet **RF3** → décharge sur le relais magnétique (`z = 0,65 m`) ou court-circuit sur le robot (6 s) → refuge serre verticale.
2. **Voie haute — Pont de gaines suspendu (Lone Echo / flottaison) :** montée par la poignée IVA verticale du banc Halden → sommet du caisson RF3 (`z = 1,66 m`) → lancer Lone Echo (2,4 m/s) sur le pont de gaines (`z = 1,93 m`) → lancer ou dérive douce en vessie de flottaison (2,8 m/s) directement vers la serre verticale.
3. **Voie basse furtive — Contournement Nord (côté baie Vénus) :** progression à ras du sol derrière la caisse Halden Nord et le bloc-batterie Nord, passage aplati sous la poignée IVA Est (3,8 cm) entre deux rondes du robot, puis entrée dans la serre verticale.

### Les 7 beats du Tableau 3
1. **Départ veille** (`−3,00 ; −2,25 ; 0,05`) : plante en bocal au seuil, ambiance tamisée du Quart 3 et balises ambrées.
2. **Approche basse** (`−1,50 ; −3,50 ; 0,05`) : passage aplati sous la poignée IVA Ouest (3,8 cm) vers le bloc-batterie.
3. **Charge électrique** (`−1,25 ; −5,56 ; 1,15`) : absorption de la charge sur le nœud Bromo (~12 s, crépitement visible).
4. **Reflet RF3 et danger** (`0,00 ; −5,25 ; 1,10`) : sursaut devant le reflet électrisé sur la vitre du caisson Halden ; lecture de la patrouille du robot nettoyeur en contrebas.
5. **Décharge ou pont haut** (`1,50 ; −4,76 ; 0,75`) : activation du relais Halden / court-circuit du robot, ou traversée aérienne par le pont de gaines.
6. **Refuge serre verticale** (`2,75 ; −5,25 ; 0,05`) : entrée dans le grand îlot-refuge (rayon 2,5 m) avant le malaise hors bulle.
7. **Sortie vers R-12** (`3,25 ; −3,75 ; 0,05`) : ouverture cadrée vers le labo Halden et l'ascension vers R-12 (Tableau 4).

## 5. Éclairage et ambiance — Quart 3 (Veille / repos)

- **Lumière extérieure Vénus (baie `+Y`) :** ambre doré assourdi, nuages lents d'altitude, aucune variation jour/nuit solaire artificielle.
- **Éclairage intérieur :** tamisé (Quart 3 · Veille / repos) ; les points d'intérêt se lisent sans HUD par contraste chromatique :
  - **Balises ambrées** (`#D74724` / ambre) au sommet des racks Bromo Ouest et Est.
  - **Étincelle bleu-ambré** sur le nœud électrique Bromo et **pulse de Pip (CP-04)** depuis sa niche murale (aucune bulle biologique).
  - **Lueur vert-chaud** de la serre verticale hydroponique en fond de perspective Est (refuge clairement lisible depuis l'entrée).
- **Palette :** « familier, mais inconfortable », +10 % de saturation cartoon, **zéro marque réelle**.

## 6. Budget et réutilisation du kit

- **Prefabs :** 23 prefabs distincts (**14 réutilisés** des Tableaux 1–2 + **9 nouveaux** dédiés au couloir Halden).
- **Instances :** 108 pièces placées (63 structure, 30 architecture, 15 habillage), **0 chevauchement**.
- **Budget triangles estimé :** 43 894 / 150 000 triangles (marge confortable pour la cible PICO OS 6 / Unity 6).

## 7. Trois portes de validation (pour Steve)

1. **Porte 1 — Recherche & références spatiales :** valider les gabarits ISS Destiny UDP, MSG/Biolab, Veggie/EDEN ISS et l'ambiance Quart 3 (Veille) du couloir Halden.
2. **Porte 2 — Blueprint coté & planche (`planche-tableau-03.png`) :** valider les 3 voies (charge + relais, pont de gaines haut, furtivité Nord), les deux abris IVA de 3,8 cm et la patrouille du robot nettoyeur.
3. **Porte 3 — Fiches du kit & greybox (`greybox/`) :** valider les 9 nouvelles pièces `SM_SI_*` et l'échelle VR à 6 cm du sol avant toute modélisation artistique finale.
