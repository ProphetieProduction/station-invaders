# Station Invaders — Level design de la grande nef au-dessus de Vénus

*PICO Space Program · Prophétie Production · document de conception **v3 finale**, 21 décembre 2026*
*Auteur : Arthur (chargé de projet PICO). La v3 intègre la direction complète validée par Steve (« Go ») : Vénus, sauvetage du petit, bulle biologique mobile, quarts de bord, chimie de glue, robot nettoyeur magnétique.*

> Portée : une seule grande nef jouable au-dessus des nuages de Vénus, pour l'effet de grandeur (humains ~1,75 m, glue ~6 cm). Ce document est la source du prompt Blender \`station-invaders-astra-blender-prompt.md\`. Les versions précédentes sont archivées dans \`v1/\` et \`v2/\`.

---

## 0. Ce qui change de la v2 à la v3

| Sujet | v2 | v3 |
|---|---|---|
| Décor extérieur | la Terre et un cargo de transit | **Vénus** : nuages dorés, crème et ambre ; lumière chaude dans la baie |
| Objectif | R-12, contenu ouvert | **récupérer son petit** (ou plusieurs spécimens), prélevé par erreur dans les nuages de Vénus et enfermé dans **R-12** |
| Intro | sortie du caisson S-07 | **sas de collecte d'échantillons** : on voit les humains emporter le petit vers le labo Halden |
| Mécanique signature | — | **bulle biologique mobile** autour des humains ; plantes et serres = îlots-refuges |
| Temps | routines en 6 moments | **3 quarts de bord** (travail/labo → pause → veille/repos) |
| Capacités | changement de forme | + **vessie de flottaison**, **absorption de café**, **charge électrique** |
| Ennemi comique | — | **robot nettoyeur magnétique de station** |
| Livraison | — | **bible complète vs tranche livrable du 1er février 2027** |

Conservé de la v2 : zéro marque réelle, nef 24 × 14 × 12 m, 3 hauteurs, glue ~6 cm, changement de forme cocasse, gag des reflets, locomotion douce + lancers Lone Echo, gibberish, Pip = Guardian (CP-04).

---

## 1. Vision en bref

Une petite glue de 6 cm, venue des nuages de Vénus, s'infiltre dans la grande nef de la station-relais **Meridian** pour retrouver **son petit**, capturé par erreur et enfermé dans le caisson R-12 du labo Halden. Hors du monde vivant, elle ne peut survivre qu'à proximité de la vie : elle suit les humains dans leur **bulle biologique**, se réfugie près des plantes, et apprend à lire leurs gestes et leur gibberish pour les attirer là où elle a besoin d'eux. Tout passe par le regard, le son et le mouvement, sans dialogue.

---

## 2. Règles d'ancrage

### 2.1 Zéro marque réelle
Les règles officielles du hackathon (Devpost, « Project Requirements ») interdisent « commercial advertising, third-party branding » et toute représentation de « identifiable people other than the Entrants ».
- Aucun logo, aucune marque, aucun nom d'entreprise ou de service réel, sur les props, caisses, combinaisons, écrans ou sons.
- Le robot-nettoyeur est appelé **« robot nettoyeur magnétique de station »** comme surnom de conception seulement : dans le jeu, aucun nom ni logo de marque n'apparaît ; c'est un robot-nettoyeur générique de la station.
- Photos personnelles : **stylisées, silhouettes ou portraits floutés, non identifiables**.

### 2.2 Ancrage dans Prophétie
| Élément | Ce que dit le lore | Usage dans la nef |
|---|---|---|
| **Terminus** | ville martienne, plus de 10 000 habitants en 2046 | La nef appartient à la **station-relais / station d'étude Meridian**, au-dessus de Vénus. **Terminus** reste exclusivement la colonie martienne. |
| **Vénus** | **non mentionnée dans le lore** | Choix de Steve pour la v3. Proposition de jeu, sans autorité sur le canon tant que Steve ne l'y inscrit pas (\`premises.md\`). |
| Hors biosphère | « Un magicien qui s'ouvre pleinement à l'astral au-delà du champ vivant de la Terre risque de perdre ses repères et sa raison presque aussitôt. » « La vie donne un abri. » La possibilité qu'une cabine vivante offre un abri reste une question ouverte. | Base de la **bulle biologique** : la glue, être sensible, ne tient qu'auprès de la vie. Le jeu ne dit jamais pourquoi ; il le fait ressentir. |
| 2049, « la théorie » | publication de la théorie unifiée de la mana | Clin d'œil discret : un tiré à part au labo Halden. |
| **Halden Instruments** | instruments qui détectent la présence de la mana | Labo Halden : instruments de mesure, caissons, dont **R-12**. |
| **Bromo** | constellation de calcul européenne | Racks de calcul Bromo. |
| **Talla** | sièges, harnais, équipements aux tailles des métatypes | Sièges et harnais de plusieurs tailles. |
| **Suitports Terminus** | suitports à entrée arrière, rail orange, voyant vert | Sas EVA. |
| **Guardian (CP-04)** | sphère de lumière, hub local, micro, caméra | **Pip**, Comp de station. |

**Sans spoiler.** La nef ne montre ni n'explique l'Épée, Odette, les causes du Change ni la nature de l'astral. Le « froid astral » ressenti par la glue reste une sensation, jamais une explication.

---

## 3. Décor et skybox : Vénus, 2049

- La station flotte **au-dessus des nuages de Vénus**. Par la grande baie panoramique pressurisée, on voit des nuages tourbillonnants **dorés, crème et ambre**, avec des nuances cuivrées.
- La lumière réfléchie par les nuages est **chaude et dorée** ; elle baigne la baie et s'accorde avec l'émail chaud, l'ivoire et le métal brossé d'Everyday Machines.
- Pas de cycle jour/nuit solaire marqué : la lumière de la baie varie lentement (épaisseur des nuages, orages lumineux lointains), sans faux lever ni coucher de soleil.
- Le quai extérieur et le vaisseau amarré restent visibles, en décor low-poly, au-dessus des nuages.
- Référence : \`refs/ref-07-venus-baie-2049.png\` **fait foi pour la skybox Vénus et l'éclairage chaud**.

---

## 4. Échelle et dimensions (inchangées depuis la v2)

| Repère | Taille | En hauteurs de glue (6 cm) |
|---|---|---|
| Glue | ~6 cm | 1 |
| Petit de la glue | ~2,5–3 cm | ~0,5 |
| Tasse à couvercle | ~12 cm | ~2 |
| Humain | 1,75 m | ~29 |
| robot nettoyeur magnétique | Ø ~0,45 m, hauteur ~0,15 m | ~7,5 de diamètre |
| Nef | 24 m (X) × 14 m (Y) × 12 m (Z) | 400 × 233 × 200 |

- Nef voûtée octogonale, **6 travées de 4 m**, **3 hauteurs de vie** (sol z = 0, passerelles médianes z ≈ 4 m, hautes z ≈ 8 m).
- Baie panoramique courbe côté +Y, 18 × 7 m.
- Repère : origine au centre du sol, +X longueur, +Y baie, +Z haut.

---

## 5. Implantation

| # | Îlot / zone | Emplacement | Rôle v3 |
|---|---|---|---|
| 0 | **Sas de collecte d'échantillons** (\`Zone_SampleAirlock\`) | extrémité −X, niveau bas, relié à l'extérieur | **Intro / Chapitre 1** : arrivée de la glue ; on voit emporter le petit |
| 1 | Postes de travail personnels | −Y, T2–T3 | observation, diversions, écran éteint RF1 |
| 2 | Coin vie / café / lecture | −Y, T1–T2 | **station à café**, pause du quart 2, gobelet RF2 |
| 3 | Sport face à la baie | +Y, T1–T2 | mouvement, bruit, quart 2 |
| 4 | Labo **Halden Instruments** + caissons | −X, T1, centre | départ après l'intro ; **R-12** perché à z ≈ 8,5 m contient le petit |
| 5 | Racks **Bromo** + serre verticale + rangements | −Y, T4–T6 | **serre = grand îlot-refuge biologique** ; racks = nœuds électriques |
| 6 | Sas EVA suitports **Terminus** + gaines | +X, T6 | zone sensible ; réseau de gaines |

**Îlots biologiques lisibles :** plantes en bocal (coin vie, postes), mini-serres lumineuses, serre verticale. Elles brillent d'une lumière douce et chaude, légèrement verdoyante, pour être repérables de loin sans HUD.

---

## 6. Arc émotionnel et objectif (zéro dialogue)

### 6.1 Intro — Chapitre 1 : le sas de collecte
1. Dans les nuages dorés de Vénus, une petite famille de glues dérive (plan très court, sans texte).
2. Un bras ou une sonde de collecte prélève un échantillon : **le petit** (ou plusieurs spécimens) est aspiré.
3. La glue adulte s'accroche au conteneur et entre avec lui par le **sas de collecte**.
4. Dans la nef, on voit les humains transporter le conteneur jusqu'au labo Halden et enfermer le petit dans **R-12**, verrouillé, perché haut.
5. La glue se retrouve seule, minuscule, dans un monde immense. Elle entend ou ressent la résonance du petit.

### 6.2 Objectif
Rejoindre R-12, l'ouvrir et libérer le petit (ou les spécimens), puis… la suite reste ouverte (s'échapper ensemble ? rester ?), à découvrir en jouant, comme Steve l'a souhaité.

### 6.3 Le twist — « Ah, t'étais là ? »
Conservé : le tutoriel laisse croire que se faire voir est dangereux ; la première fois que la glue est vue à découvert, l'humain la salue gentiment en gibberish, la prenant pour un reste de gel bio-polymère ou un petit jouet. La furtivité reste utile dans les zones sensibles.

---

## 7. Mécanique signature : la bulle biologique mobile

Ancrée dans le lore (hors du champ vivant de la Terre, la vie donne un abri), mais **jamais expliquée par un texte**.

### 7.1 Sources de vie
| Source | Bulle | Durée |
|---|---|---|
| **Humain** | bulle mobile de **~3 m de rayon** autour de lui | tant qu'il est là |
| **Pip** (machine) | aucune bulle | — |
| **Plante en bocal** | petit îlot-refuge de **~1 m** | permanent, faible |
| **Mini-serre / serre verticale** | îlot-refuge de **~2,5 m** | permanent |
| **Le petit dans R-12** | faible résonance, pas une bulle de sécurité | — |

### 7.2 Hors bulle
- La zone viable se rétrécit : **malaise sensoriel**, **froid astral**, léger voile froid sur les bords de la vision (vignette douce), son organique qui ralentit (battement qui faiblit).
- **Jauge interne invisible** : ~20 s hors bulle avant le malaise fort ; ensuite la glue ralentit et finit par être ramenée en douceur au dernier refuge sûr (pas de mort brutale).
- Aucun HUD lourd : tout passe par le corps de la glue, la couleur, le son et la vibration.

### 7.3 Leur agency devient ta stratégie
- Lire les gestes, les déplacements et le gibberish pour deviner **quand un humain va quitter une zone**.
- Utiliser **diversions et petits sabotages** (façon Untitled Goose Game) pour **attirer un humain**, donc sa bulle, vers une zone isolée comme **R-12**.
- Les plantes servent de relais entre deux bulles humaines.

---

## 8. Timeline par quarts de bord

Pas de faux cycle solaire. La tranche jouable suit **3 quarts** qui déplacent les routines humaines et donc les bulles :

| Quart | Ambiance | Où sont les humains | Effet sur la glue |
|---|---|---|---|
| **1 · Travail / labo** | actif, lumineux | labo Halden, postes, racks, suitports | bulles près des zones sensibles ; R-12 surveillé |
| **2 · Pause café / cartes / sport** | détendu, bruits de vie | coin vie, café, sport face à la baie | bulles regroupées ; labo plus libre ; café disponible |
| **3 · Veille / repos** | tamisé, calme | couchettes, un seul humain de garde qui fait sa ronde | bulles rares et mobiles ; robot nettoyeur plus actif |

- Passage d'un quart à l'autre signalé par la lumière intérieure, les sons de bord et le comportement de l'équipage, jamais par un texte.
- Dans la bible complète, les quarts peuvent boucler ; dans la tranche livrable, ils forment une progression.

---

## 9. La glue : taille, forme, chimie

### 9.1 Apparence
Translucide, légèrement iridescente, aqua-menthe pâle, grands yeux expressifs. ~6 cm au repos (\`refs/ref-04-glue-creature.png\`, \`refs/ref-06-glue-oeuf-reflet.png\`).

### 9.2 Changement de forme cocasse (conservé)
Un peu plus petite ou plus grosse (−30 % à +40 %) : **s'infiltrer** (s'aplatir), **se camoufler** (se mouler), **séduire** (forme rebondie), **s'exprimer** (gestes organiques, zéro texte).

### 9.3 Gag des reflets (conservé)
RF1 écran éteint · RF2 gobelet inox · RF3 vitre de caisson Halden · RF4 miroir de cabine · RF5 vitre de la baie (côté nuit des nuages). La glue voit son reflet déformé et se fait peur.

### 9.4 Vessie de flottaison (façon poisson / Kirby)
- **Aspirer de l'air** : gonfle légèrement, monte doucement, dérive plus lentement.
- **Relâcher** : dégonfle, descend, devient plus petite et plus rapide.
- Se tordre ou s'aplatir pour passer dans des fentes minuscules (2–4 cm).
- Au contact : déplacement doux pour le confort VR. En traversée : lancers dynamiques façon **Lone Echo**.

### 9.5 Absorption de café
- La glue boit du café (tasse, goutte en apesanteur, réservoir de la station à café).
- Effet : **grossit légèrement** (+20 %) et **boost de vitesse** (~×1,5 pendant ~15 s).
- Contrepartie : elle laisse des **flaques de café** derrière elle, qui consomment le boost, **trahissent son passage**, et **attirent le robot nettoyeur** ou un humain avec une serviette (qui apporte sa bulle… parfois utile).

### 9.6 Charge électrique (condensateur)
- Absorber une petite charge sur un **nœud électrique** (\`Prop_ElecNode\` : panneau, câble dénudé, contact de rack).
- Servir de **pont ou de court-circuit** : désactiver le robot nettoyeur quelques secondes, ouvrir une porte, ou contribuer au **déverrouillage de R-12**.
- Charge limitée dans le temps ; petit crépitement visuel dans le corps de la glue.

---

## 10. Ennemi comique : le robot nettoyeur magnétique de station

- Robot-nettoyeur générique, disque d'environ 0,45 m, **magnétique** : il patrouille sur les sols, les murs, les passerelles et certaines surfaces de la voûte.
- Attiré par les **flaques de café** et les saletés ; fonce dessus avec un petit bip satisfait.
- Pour une glue de 6 cm, c'est un **prédateur hilarant** : il l'aspire ou la pousse, la recrache plus loin, ou la coince sous sa brosse.
- Parade : se cacher, s'aplatir, le court-circuiter avec une charge électrique, ou l'attirer ailleurs avec une flaque.
- Conséquence : retour au dernier refuge sûr ou détour comique, jamais de mort violente.
- Plus actif pendant le quart de veille.

---

## 11. Locomotion et confort VR (conservé, ajusté)

- Au contact : ~0,15 m/s en croisière, mouvements doux, aucune secousse.
- Lancers : petit bond 0,6 m/s · courant 1,5 m/s · long 3,0 m/s · grand 4,5 m/s (7–10 m), lignes de vue claires, perchoirs intermédiaires.
- Flottaison : montée/descente lente (≤ 0,3 m/s) pour le confort.
- Confort : vignettage pendant lancers et dérives ; réalignement progressif de l'horizon ; rotation par crans ; caméra à ~4–6 cm de la surface ; near clip ~0,5 cm.
- Perchoirs H01–H20 de la v2 conservés ; ajout :

| Id | Perchoir | (x, y, z) |
|---|---|---|
| H21 | Rebord intérieur du sas de collecte (intro) | (−11,60 ; 0,00 ; 1,20) |
| H22 | Station à café, coin vie | (−8,80 ; −5,60 ; 1,10) |
| H23 | Bord d'une mini-serre (refuge) | (−5,00 ; −5,20 ; 1,40) |
| H24 | Nœud électrique, rack Bromo | (4,20 ; −5,30 ; 1,60) |

---

## 12. Habitants
| Habitant | Rôle | Rapport à la glue |
|---|---|---|
| **Mara**, cheffe de maintenance | suitports, collecte d'échantillons | a participé à la collecte ; croit la glue être un reste de gel |
| **Idris**, technicien | sport, racks, bricolage | joueur ; premier à saluer la glue |
| **Soo-jin**, analyste | labo Halden, R-12 | méticuleuse ; détient l'accès à R-12 |
| **Pip**, Comp de station | orbe **Guardian (CP-04)** | lumière, pulsations, sons ; peut signaler la glue |
| **robot nettoyeur magnétique** | nettoyage | prédateur comique |

Tous s'expriment en **gibberish** expressif (Minions / Sims) ; la glue ne parle pas et ne comprend pas l'humain.

---

## 13. Bible complète vs tranche livrable 1er février 2027

### 13.1 Tranche livrable (échéance : 1er février 2027, 15 h HNE)
Objectif : une expérience complète, jouable de bout en bout sur l'émulateur PICO OS 6, de 20 à 40 minutes.
- La grande nef entière (24 × 14 × 12 m, 3 hauteurs, baie Vénus), avec les 6 îlots et le sas de collecte.
- Intro du sas de collecte et vision du petit emporté dans R-12.
- Glue de 6 cm : déplacement doux, lancers Lone Echo, changement de forme (infiltrer, camoufler, exprimer), vessie de flottaison.
- Bulle biologique mobile (humains, plantes, serres) avec malaise hors bulle.
- Les 3 quarts de bord.
- Absorption de café + flaques ; charge électrique simple.
- robot nettoyeur magnétique.
- Twist « Ah, t'étais là ? ».
- Diversions et petits sabotages de base pour attirer un humain vers R-12.
- Ouverture de R-12 et libération du petit ; fin de tranche.
- Gibberish, confort VR, options d'accessibilité.
- Gag des reflets sur au moins 2 surfaces (RF2, RF4).

### 13.2 Bible complète (après la tranche, idées conservées)
- Plusieurs spécimens / plusieurs petits à retrouver.
- Forme « séduire » approfondie et relations avec chaque membre d'équipage.
- Caméléon complet.
- Les 5 surfaces réfléchissantes et variantes de gag.
- Équipements de glue, combinaisons de capacités (café + charge, flottaison + infiltration).
- Plusieurs robot nettoyeurs, routines avancées.
- Suite après la libération : s'échapper ensemble, ou autre issue découverte en jouant.
- Autres modules de la station-relais.

---

## 14. Direction artistique et palette

| Nom | RGB linéaire | sRGB hex | Usage |
|---|---|---|---|
| enamel | 0.395 / 0.041 / 0.019 | #A93926 | panneaux, coussins |
| graphite | 0.033 / 0.029 / 0.026 | #33302D | structures |
| steel | 0.58 / 0.56 / 0.51 | #C8C5BD | métal brossé |
| rubber | 0.02 / 0.019 / 0.018 | #272624 | poignées, sangles |
| ivory | 0.73 / 0.67 / 0.55 | #DED6C4 | panneaux clairs |
| signal | 0.68 / 0.063 / 0.018 | #D74724 | commandes seulement |

- +10 % saturation.
- Vénus : doré, crème, ambre, cuivre ; lumière chaude dominante venant de la baie.
- Accents : rail orange des suitports, aqua-menthe de la glue et du petit, vert doux des serres, brun du café.

### Images de référence
| Fichier | Rôle en v3 |
|---|---|
| \`refs/ref-01-module-overview.png\` | style, props ; échelle obsolète ; **la Terre est remplacée par Vénus** |
| \`refs/ref-02-familier-inconfortable.png\` | coin vie ; photo à rendre stylisée |
| \`refs/ref-03-glue-pov-ceiling.png\` | ambiance ; échelle obsolète ; **Terre → Vénus** |
| \`refs/ref-04-glue-creature.png\` | forme et matière de la glue |
| \`refs/ref-05-grande-nef-2049.png\` | structure de la grande nef ; **Terre → Vénus** |
| \`refs/ref-06-glue-oeuf-reflet.png\` | glue taille œuf et gag du reflet |
| \`refs/ref-07-venus-baie-2049.png\` | **fait foi pour la skybox Vénus et l'éclairage chaud** |

En cas de divergence mineure, **ce level design v3 fait foi**.

---

## 15. Contraintes techniques PICO OS 6 / Unity 6 / émulateur
| Poste | Cible |
|---|---|
| Triangles rendus, total | **≤ 150 000** (décor extérieur et skybox compris) |
| Skybox Vénus | cubemap ou shader de nuages simple, pas de volumétrie coûteuse |
| Matériaux | ≤ 12 |
| Éclairage | baked + 1 directionnelle chaude (baie) + ≤ 2 ponctuelles |
| Bulles biologiques | calcul de distance simple, effets de vignette/son légers |
| robot nettoyeur, flaques | peu d'objets simultanés (≤ 6 flaques, 1–2 robot nettoyeurs) |
| Reflets | limités aux surfaces RF |
| Draw calls | ≤ 150 |

---

## 16. Points ouverts (non bloquants)
1. Un seul petit ou plusieurs spécimens dans la tranche ?
2. Issue après la libération du petit.
3. Pip se déplace-t-il ou reste-t-il dans ses niches ?
