# Station Invaders — Dossier de références du Tableau 1

*Station Invaders · Prophétie Production · Tableau 1 « Sortir du sas de collecte »*

> Portée : les références réelles et les cotes qui fondent le blueprint du Tableau 1 (`level.blueprint.json`, `kit.catalogue.json`, `planche-tableau-01`). Les références servent à **mesurer** et à comprendre la logique technique d'une vraie station. Aucun logo ni nom de société réelle n'apparaît dans le jeu : tout y porte les noms de l'univers Prophétie (Terminus, Halden Instruments, Bromo, Talla), en 2049, dans la station-relais qui flotte au-dessus des nuages de Vénus.
>
> Statut : proposition. La recherche, le blueprint et les fiches du kit attendent la relecture de Steve avant toute modélisation.

## 1. Le Tableau 1 en une phrase

**Une action, un lieu.** La glue sort du sas de collecte d'échantillons et rejoint le premier refuge biologique (la plante en bocal), en lisant la patrouille du robot nettoyeur magnétique.

- Lieu : sas de collecte (extrémité −X de la nef) et seuil de la nef, x de −13,5 à −8,0 m, y de −2,5 à +2,5 m.
- Quart : 1 · Travail / labo.
- Suite : tableau 2, du refuge vers le labo Halden, en suivant la bulle d'un humain.
- Repère de la nef : origine au centre du sol, +X vers les travées, +Y vers la baie Vénus, +Z vers le haut. Unités en mètres.

## 2. La glue : échelle viscoélastique d'environ 6 cm

| Repère | Cote | Source |
|---|---|---|
| Glue au repos | ~6 cm, corps mou translucide aqua-menthe, grands yeux | level design v3 §4 et §9.1 |
| Glue aplatie (s'infiltrer) | jusqu'à 2 cm de haut | level design v3 §9.2 ; blueprint `player.squeeze_min = 0.02` |
| Hauteur des yeux | ~5 cm | blueprint `player.eye_height = 0.05` |
| Petit de la glue | ~2,5–3 cm | level design v3 §4 |
| Humain | 1,75 m, soit ~29 hauteurs de glue | level design v3 §4 |
| Berceau du sas | dessus à 1,20 m, soit 20 hauteurs de glue | blueprint, coupe A-A |

La glue est traitée comme une matière **viscoélastique** : elle se déforme lentement, s'aplatit pour passer dans un passage plus bas qu'elle, garde son volume et reprend sa forme avec un retard visible. C'est ce comportement qui rend jouable le tunnel de 3,8 cm sous les poignées IVA (section 3.3) : trop bas pour la glue entière (6 cm), assez haut pour la glue aplatie (2 cm).

Conséquences pour le Tableau 1 :

- Au contact, la glue avance à ~0,15 m/s ; les lancers restent doux (petit bond 0,6 m/s, lancer courant 1,5 m/s) avec une réception molle, sans rebond (level design v3 §11).
- La caméra est à ~4–6 cm de la surface : le niveau se lit à hauteur de sol, donc les dessous, les joints et les rebords comptent autant que les volumes.

## 3. Références réelles de stations spatiales

Les cotes ci-dessous reprennent le tableau des cotes vérifiées de la méthode de level design modulaire (`Docs/methode-level-design-modulaire.md` §1.1 et §1.2).

### 3.1 Vue d'ensemble

| Référence réelle | Cotes réelles | Ce que le Tableau 1 en tire |
|---|---|---|
| **ISS — Harmony (Node 2)** | longueur 6,7 m ; diamètre 4,4 m ; volume pressurisé 70 m³ ; 6 ports d'amarrage ; coque aluminium de 5,1 cm d'épaisseur | Un module cylindrique est une brique crédible ; 4,4 m de diamètre ≈ une travée de 4 m de la nef. Le seuil du Tableau 1 mesure une travée (4,00 m). |
| **Module étroit dérivé d'un cargo (type HALO)** | diamètre 3 m ; longueur totale ≈ 7 m ; 3 ports d'amarrage | Référence du **sas de collecte** : un cylindre étroit, ici de 1,50 m de long avec une écoutille de Ø 2,40 m. |
| **ISS — poignées IVA** | prise minimale 14,0 cm ; **dégagement minimal de 3,8 cm** sous la poignée ; section oblongue (rapport 1,66 à 3,0, préféré 2,0) ; contraste ≥ 10:1 avec le fond | Le détail clé du tableau : sous chaque poignée, un **tunnel réel de 3,8 cm** où la glue s'aplatit. Les poignées servent aussi de descente et de point d'élan, sans ajouter d'objet « perchoir ». |
| **ISS — racks de charge utile (ISPR)** | ≈ 2 m de haut × 1,05 m de large × 85,9 cm de profondeur ; volume interne 1,571 m³ ; passages de câbles de chaque côté ; pivots bas pour basculer le rack | Les racks **Bromo** du bord du tableau : 1,05 × 0,86 × 2,00 m. Derrière le rack côté −Y, un passage de service d'environ 7 cm, à l'échelle de la glue. |
| **Skylab — Orbital Workshop** | diamètre 6,61 m ; longueur 25,1 m ; volume pressurisé 351,6 m³ ; deux étages séparés par un plancher-grille en aluminium ajouré à mailles triangulaires | Les planchers-grilles de la nef (6 dalles ajourées dans le Tableau 1) ; la glue pourra passer d'un niveau à l'autre par les mailles dans les tableaux suivants. |
| **ISS — Cupola** | hauteur 1,5 m ; diamètre max 2,95 m ; 7 fenêtres ; fenêtre centrale de 80 cm | Cadres, joints et rebords de hublot : vocabulaire des rebords où la glue se colle, utile dès la trappe extérieure du sas. |
| **Station privée récente** | longueur 10,1 m ; diamètre 4,4 m ; hublot en dôme de 1,1 m ; panneaux plaqués bois, parois matelassées | Le ton « familier, mais inconfortable » : panneaux plaqués bois et panneaux matelassés sur la cloison d'extrémité du sas. |
| **Habitat vénusien (concept HAVOC)** | dirigeable flottant vers 55 km d'altitude : 27 °C, 0,5 bar | Justifie une station qui **flotte dans les nuages** de Vénus ; la trappe extérieure du sas donne sur ces nuages. |

### 3.2 Le sas de collecte existant

Le sas reprend la géométrie déjà construite dans `Blender/lib/airlock.py` :

| Élément | Cote |
|---|---|
| Virole du sas | longueur 1,50 m (x de −13,50 à −12,00), intérieur Ø 2,40 m, paroi 5 cm, axe à z = 1,54 m |
| Cadre d'écoutille côté nef | ouverture Ø 2,40 m, anneau extérieur Ø 2,88 m, profondeur 25 cm |
| Trappe extérieure | Ø 2,38 m, épaisseur 22 cm, hublot central de collecte |
| Berceau de conteneur | 2,04 × 1,22 m ; base à z = 0,98 m ; dessus à z = 1,20 m (rebord intérieur **H21**, à (−11,60 ; 0,00 ; 1,20)) |
| Dessous du berceau | 0,98 m libre au-dessus du sol : cachette et raccourci (boucle cachette) |
| Conteneur d'échantillons | Ø 0,39 m, hauteur 0,45 m, vide et ouvert après le prélèvement |

### 3.3 Les micro-passages de la glue

| Passage | Dégagement | Mode | Rôle |
|---|---|---|---|
| Sous la poignée IVA côté −Y | **3,8 cm** (mesuré par `blueprint_check.py`) | s'aplatir | voie sûre principale, le long de la cloison |
| Sous la poignée IVA côté +Y | **3,8 cm** (mesuré) | s'aplatir | voie sûre alternative, plus longue |
| Rebord H21 | 0,60 m | marcher | point d'appel et de départ de la descente |
| Dessous du berceau | 0,98 m | marcher | cachette sous le point de départ |
| Couloir central | 2,00 m | marcher | voie rapide, traversée par le robot nettoyeur |
| Derrière le rack Bromo côté −Y | ~0,07 m | marcher | passage de service caché |
| Sortie vers le labo Halden | 0,80 m | marcher | départ du tableau 2 |

Principe de la méthode : **on ne pose jamais d'objet « perchoir »**. Les appuis de la glue sont des pièces réelles de la station (poignées, rebords, berceau), et les trajets sont des annotations du blueprint, pas de la géométrie.

## 4. Le robot nettoyeur magnétique

- Robot nettoyeur générique de station, **magnétique** : il patrouille sur les sols, les murs, les passerelles et certaines surfaces de la voûte (level design v3 §10).
- Dimensions du modèle existant : 0,537 × 0,463 × 0,157 m (`Unity/Assets/Models/Props/CleanerBot/cleanerbot_mesures.json`), soit environ 7,5 hauteurs de glue en diamètre.
- Pour une glue de 6 cm, c'est un prédateur comique : il l'aspire ou la pousse, la recrache plus loin. **Jamais mortel** : la glue est ramenée au dernier refuge sûr ou fait un détour.
- Attiré par les flaques de café ; parades : se cacher, s'aplatir, le court-circuiter, l'attirer ailleurs.

**Patrouille du Tableau 1** (`patrouille_seuil`) :

| Paramètre | Valeur |
|---|---|
| Trajet | aller-retour en travers du seuil, de (−10,5 ; −1,8) à (−10,5 ; +1,8), au sol |
| Vitesse | 0,25 m/s |
| Pause à chaque bout | 1,5 s |
| Rayon de détection | 0,8 m |
| Quart | 1 |

Le trajet coupe le couloir central (voie rapide) : on le traverse entre deux passages. Les voies sûres longent les cloisons, sous les poignées IVA, hors du passage du robot. Le joueur doit **lire** le trajet avant de s'engager (beat 4).

## 5. Pip, Guardian CP-04

- Pip est le Comp de station : un orbe **Guardian (CP-04)** de 30 cm de diamètre, coque dorée et halo (`Blender/REPORT.md`). Il s'exprime par la lumière, les pulsations et les sons.
- **Pip ne produit aucune bulle biologique** (level design v3 §7.1).
- Dans le Tableau 1, Pip est dans sa niche murale `T1_pip_niche`, sur la cloison côté −Y, vers (−11,78 ; −2,00 ; 2,25). Quand la glue atteint H21, il émet un **pulse doré orienté vers la plante en bocal** : il montre le refuge sans texte.

## 6. Le refuge biologique

| Source de vie | Bulle | Durée |
|---|---|---|
| Humain | bulle mobile de ~3 m de rayon | tant qu'il est là |
| Pip (machine) | aucune | — |
| **Plante en bocal** | petit îlot-refuge de **~1 m** | permanent, faible |
| Mini-serre / serre verticale | îlot-refuge de ~2,5 m | permanent |

- Le but du Tableau 1 est la plante en bocal `T1_bioplant` (0,25 × 0,24 × 0,32 m), posée à (−9,00 ; −1,30), avec un refuge de rayon **1,0 m**.
- Les refuges brillent d'une lumière douce et chaude, légèrement verdoyante, repérable de loin sans HUD (voyant `T1_lamp_refuge`).
- Hors bulle, la glue ressent un malaise après ~20 s, ralentit, puis revient en douceur au dernier refuge sûr.

## 7. Les 7 beats jouables

| # | Beat | Position (x, y, z) | Ce qui se passe |
|---|---|---|---|
| 1 | Départ | (−12,30 ; 0,00 ; 1,20) | La glue se réveille sur le berceau, à côté du conteneur vide. Le petit a été emporté vers le labo. |
| 2 | Appel | (−11,60 ; 0,00 ; 1,20) | Au rebord H21, la résonance douce de R-12 vient du fond de la nef ; Pip pulse depuis sa niche et oriente vers la plante. |
| 3 | Descente | (−11,50 ; 0,50 ; 0,75) | Descendre le long de la poignée verticale du flanc du berceau jusqu'au sol, ou petit saut amorti. |
| 4 | Danger lisible | (−11,00 ; 0,60 ; 0,05) | Le robot nettoyeur magnétique balaie le seuil en travers. On lit son trajet avant de s'engager. |
| 5 | Choix de voie | (−11,30 ; −1,00 ; 0,05) | Voie sûre : longer la cloison et s'aplatir sous la poignée IVA (3,8 cm). Voie rapide : traverser le couloir central entre deux passages du robot. |
| 6 | Refuge | (−9,00 ; −1,30 ; 0,05) | Atteindre la plante en bocal : la glue récupère, le tableau est réussi. |
| 7 | Sortie | (−8,30 ; −1,20 ; 0,05) | Depuis le refuge, le labo Halden s'ouvre vers +X : départ du tableau 2. |

### Les 4 voies annotées

| Voie | Type | Description |
|---|---|---|
| `voie_sure_S` | ramper + s'aplatir | descente par la poignée du berceau, puis le long de la cloison −Y sous la poignée IVA, jusqu'à la plante |
| `voie_rapide` | ramper + élan | traversée du couloir central, entre deux passages du robot nettoyeur |
| `voie_sure_N` | ramper + s'aplatir | plus longue : contourne par le côté +Y sous la poignée IVA, puis revient vers la plante |
| `boucle_cachette` | ramper | descend sous le berceau, s'y cache, puis revient |

Deux lignes de lancer sont annotées : du rebord H21 vers le sol, et du sol vers la plante, toutes deux à 1,5 m/s avec réception molle.

## 8. Le kit du Tableau 1

21 prefabs `SM_SI_…` pour 68 pièces : 44 de structure, 14 d'architecture, 10 d'habillage. Budget estimé : 35 192 triangles sur 150 000.

| Famille | Prefabs | Référence |
|---|---|---|
| Sol et grilles | `SM_SI_Struct_Floor_Panel_1m_01`, `SM_SI_Struct_Grate_Panel_1m_01` | dalles de 1 × 1 m ; planchers-grilles de Skylab |
| Cloison | `SM_SI_Struct_Bulkhead_Panel_1m_01` | cloison d'extrémité −X |
| Sas | `SM_SI_Struct_Airlock_Shell_240_01`, `SM_SI_Struct_Hatch_Ring_240_01`, `SM_SI_Struct_Hatch_Outer_240_01` | sas existant ; module étroit Ø 3 m |
| Berceau | `SM_SI_Archi_Cradle_Sample_01` | berceau existant du sas |
| Poignées | `SM_SI_Archi_Handrail_IVA_50cm_01`, `SM_SI_Archi_Handrail_IVA_25cm_01` | poignées IVA : dégagement ≥ 3,8 cm |
| Parois habitées | `SM_SI_Archi_Wall_Panel_Quilted_01`, `SM_SI_Archi_Wall_Panel_Wood_01` | station privée récente, bois et matelassage |
| Racks et câbles | `SM_SI_Archi_Rack_Bromo_01`, `SM_SI_Archi_Cable_Tray_1m_01` | racks de charge utile et passages latéraux |
| Habillage | conteneur, plante en bocal, console et caisses Halden, niche de Pip, voyants, sangles, boucle de câble | accessoires existants du kit de la station |

## 9. Sources

- `Docs/methode-level-design-modulaire.md` §1.1, §1.2, §2.1, §2.2 : cotes réelles, micro-passages, contenu obligatoire d'un blueprint.
- `Docs/station-invaders-level-design.md` v3 §4, §5, §6.1, §7, §8, §9, §10, §11, §12 : échelle, implantation, refuges, quarts, glue, robot nettoyeur, Pip.
- `Blender/lib/airlock.py` : géométrie existante du sas de collecte.
- `Unity/Assets/Models/Props/CleanerBot/cleanerbot_mesures.json` : dimensions du robot nettoyeur magnétique.
- `Blender/REPORT.md` : Pip, orbe de 30 cm.
