# Tableau 2 — Traverser le coin vie par la station à café : dossier de références

*Station Invaders · Prophétie Production · proposition à valider avant modélisation*

## 1. Intention de jeu (une action, un lieu)

- **Lieu :** coin vie et station à café de la grande nef, travées T1–T2, côté −Y (`x` de −9,5 à −3,5 m, `y` de −6,5 à −1,5 m, `z` de 0 à 4,0 m), dans le prolongement direct du refuge de sortie du Tableau 1 (`−9,00 ; −1,30`) vers le labo Halden (`+X`).
- **Action unique :** boire du café à la station **H22** pour obtenir le boost de vitesse (×1,5 pendant ~15 s) et déposer une flaque-leurre qui détourne le robot nettoyeur magnétique, afin d'atteindre la mini-serre lumineuse **H23** (grand îlot-refuge permanent de rayon 2,5 m) avant le malaise hors bulle (~20 s).
- **Ce que le joueur apprend sans texte :**
  1. L'**absorption de café** (+20 % de volume, boost de vitesse ×1,5 pendant ~15 s, traces de flaques derrière soi).
  2. L'usage tactique des **flaques de café** comme leurre : le robot nettoyeur magnétique fonce dessus avec un bip satisfait, libérant la travée.
  3. Le **gag du reflet** sur la surface **RF2** (gobelet inox capillaire sur le comptoir).
  4. Le contraste entre un petit refuge temporaire (plante en bocal, rayon 1,0 m) et un **grand îlot-refuge** (mini-serre lumineuse, rayon 2,5 m).

## 2. Références spatiales réelles et cotes retenues

Conformément à la méthode modulaire du studio (`Docs/methode-level-design-modulaire.md`), chaque gabarit est ancré sur une référence spatiale réelle puis décliné en pièce modulaire `SM_SI_*` :

| Élément du Tableau 2 | Référence spatiale réelle | Cotes réelles | Gabarit retenu (m) | Prefab `SM_SI_*` |
|---|---|---|---|---|
| **Racks de bordure** | NASA ISS **ISPR** (*International Standard Payload Rack*) | 2,00 × 1,05 × 0,859 m (1,571 m³) | 1,05 × 0,86 × 2,00 m | `SM_SI_Archi_Rack_Bromo_01` *(réutilisé)* |
| **Mini-serre refuge (H23)** | NASA ISS **Advanced Plant Habitat (APH)** (demi-rack EXPRESS + tiroir ISIS) | ~0,90 × 0,60 m au sol, chambre LED fermée | 0,90 × 0,60 × 1,40 m (rebord H23 à 1,40 m) | `SM_SI_Archi_MiniGreenhouse_01` *(nouveau)* |
| **Comptoir du coin vie** | ISS **Node 1 Unity Galley** & plan de travail orbital | plan de travail à 0,90 m, profondeur 0,70 m | 1,50 × 0,70 × 0,90 m | `SM_SI_Archi_Galley_Counter_01` *(nouveau)* |
| **Table de carré** | ISS **Zvezda** / Node 1 Unity *crew dining table* | ~1,30 × 0,70 m, hauteur 0,75 m, pied central | 1,30 × 0,70 × 0,75 m | `SM_SI_Archi_Crew_Table_01` *(nouveau)* |
| **Distributeur de café (H22)** | ISS *Potable Water Dispenser* / unité boisson chaude microgravité | bloc comptoir ~0,44 × 0,36 × 0,32 m | 0,44 × 0,36 × 0,32 m (bec H22 à z = 1,10 m) | `SM_SI_Dress_Coffee_Dispenser_01` *(nouveau)* |
| **Gobelet inox (RF2)** | **NASA Capillary Beverage Cup** (boisson chaude en apesanteur) | hauteur ~12 cm, Ø ~8 cm | Ø 0,08 × 0,12 m | `SM_SI_Dress_Coffee_Cup_RF2_01` *(nouveau)* |
| **Poignées IVA au sol** | Barres de maintien IVA ISS (*handrails*) | dégagement standard 3,8 cm sous barre | 0,50 × 0,03 × 0,053 m (dégagement 3,8 cm) | `SM_SI_Archi_Handrail_IVA_50cm_01` *(réutilisé)* |

## 3. Échelle de la glue, passages et dégagements

- **Glue au repos :** Ø 0,06 m (6 cm), hauteur des yeux 0,05 m.
- **Glue aplatie :** hauteur minimale 0,02 m (2 cm).
- **Poignées IVA au sol (`T2_rail_floor_W` devant le comptoir et `T2_rail_floor_E` devant la mini-serre) :** dégagement réel mesuré de **3,8 cm** entre le sol (`z = 0`) et le dessous de la barre. La glue entière (6 cm) ne passe pas ; la glue aplatie (2 cm) passe et s'y cache hors du rayon du robot nettoyeur.
- **Montées verticales :** poignées IVA 25 cm posées verticalement sur le flanc +Y du comptoir (`T2_rail_counter_climb`) et du piètement de la mini-serre (`T2_rail_greenhouse_climb`) pour grimper confortablement sans secousse VR.

## 4. Ambiance et éclairage de quart

- **Quart actif :** **Quart 2 · Pause café / cartes / sport** (pas de cycle jour-nuit solaire).
- **Lumière dominante :** lumière dorée-ambrée chaude provenant de la baie Vénus côté +Y, filtrant au-dessus de la table de carré et des panneaux bois clair de la cloison −Y (*familier, mais inconfortable*, +10 % de saturation).
- **Signaux lumineux sans HUD :**
  - Voyant ambré chaud sur le distributeur de café (`T2_lamp_coffee`, z = 1,22 m).
  - Halos vert-chaud sur la plante de départ (`T2_lamp_entry`) et la mini-serre refuge (`T2_lamp_greenhouse`, z = 1,40 m).
  - Pulse doré de **Pip (Guardian CP-04)** depuis sa niche murale (`T2_pip_niche` à −7,00 ; −5,90 ; 2,25) orienté vers la mini-serre H23 dès que la glue atteint le comptoir H22. **Pip ne produit aucune bulle biologique.**

## 5. Patrouille du robot nettoyeur magnétique et voies

| Paramètre | Valeur |
|---|---|
| Trajet nominal (`patrouille_coin_vie`) | aller-retour en travers de la travée Est, de (−5,50 ; −2,20) à (−5,50 ; −4,20), au sol |
| Vitesse / Pause / Détection | 0,25 m/s · pause 1,5 s · rayon de détection 0,8 m · Quart 2 |
| Leurre tactique | flaque de café `T2_puddle_decoy` à (−6,75 ; −4,70 ; 0) : attire le robot côté Sud de la table et libère l'accès à la mini-serre |

**Trois voies jouables :**
1. **Voie café + leurre (`voie_cafe_leurre`)** : plante de départ → aplatissement sous la poignée IVA Ouest (3,8 cm) → montée au comptoir H22 → absorption de café + gag du reflet RF2 → pose de la flaque-leurre côté Sud → passage sous la poignée IVA Est (3,8 cm) → mini-serre H23.
2. **Voie rapide par la table (`voie_rapide_table`)** : comptoir H22 → lancer Lone Echo (2,2 m/s) sur la table de carré → lancer (2,6 m/s) par-dessus la patrouille du robot directement sur le rebord H23 de la mini-serre.
3. **Voie Nord de contournement (`voie_nord_contour`)** : longer la banquette Nord et le rack Bromo Nord au sol entre deux passages du robot (sans café, timing plus serré face au malaise hors bulle).

## 6. Les 7 beats jouables

| # | Beat | Position (x, y, z) | Ce qui se passe |
|---|---|---|---|
| 1 | Départ | (−9,00 ; −1,80 ; 0,05) | La glue quitte la plante en bocal du seuil et découvre le coin vie sous la lumière dorée de Vénus. |
| 2 | Approche basse | (−8,50 ; −4,50 ; 0,05) | Aplatissement sous la poignée IVA Ouest (3,8 cm) jusqu'au pied du comptoir. |
| 3 | Café et reflet RF2 | (−8,80 ; −5,55 ; 1,10) | Absorption d'une goutte de café à H22 (+20 % volume, ×1,5 vitesse ~15 s) et gag du reflet dans le gobelet inox RF2. |
| 4 | Danger lisible | (−7,40 ; −4,50 ; 0,05) | Lecture de la patrouille du robot nettoyeur magnétique ; Pip pulse depuis sa niche vers H23. |
| 5 | Leurre ou traversée | (−6,75 ; −4,70 ; 0,05) | Poser une flaque-leurre pour détourner le robot et glisser sous la poignée IVA Est, ou lancer par-dessus la table sous boost café. |
| 6 | Refuge mini-serre | (−5,00 ; −5,25 ; 0,05) | Arrivée dans la mini-serre lumineuse H23 (îlot-refuge 2,5 m) : la glue récupère, tableau réussi. |
| 7 | Sortie | (−3,80 ; −3,50 ; 0,05) | Entre les deux racks Bromo, ouverture vers le labo Halden (+X) et la résonance de R-12 : départ du Tableau 3. |

## 7. Portes de validation pour Steve (avant modélisation finale)

1. **Porte 1 — Recherche & échelle (`recherche`)** : valider l'implantation du coin vie dans les travées T1–T2 (−Y), les cotes inspirées de l'ISS (galley 0,90 m, table 0,75 m, mini-serre APH 1,40 m) et la continuité directe avec la sortie du Tableau 1.
2. **Porte 2 — Blueprint & boucle café/robot (`blueprint`)** : valider les 3 voies, la lisibilité du duo *boost café + flaque-leurre* face au robot nettoyeur, et le placement de Pip CP-04.
3. **Porte 3 — Fiches du kit (`fiches_kit`)** : valider les 7 nouveaux prefabs `SM_SI_*` (en plus des 15 pièces réutilisées du Tableau 1) avant de lancer leur modélisation artistique finale.
