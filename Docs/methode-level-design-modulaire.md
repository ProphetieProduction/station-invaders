# Station Invaders — Méthode de level design modulaire fondée sur la recherche

*PICO Space Program · Prophétie Production · dossier de référence, 22 décembre 2026*
*Préparé pour Arthur (chargé de projet) en réponse au retour de Steve du 22 décembre 2026 : « Level design égale recherche en profondeur. Un vrai travail de fond. »*

> Portée : comment passer d'une nef générée d'un seul bloc (avec des « perchoirs déjà placés ») à une station **basée sur de vraies architectures**, dessinée en **blueprints cotés**, puis **assemblée pièce par pièce** avec un kit modulaire. Le document s'appuie sur le level design v3 (`station-invaders-level-design.md`) sans le contredire : même nef 24 × 14 × 12 m, 6 travées de 4 m, 3 hauteurs, glue ~6 cm, Vénus, palette v3, budget PICO v3.

---

## 0. Le diagnostic de Steve, traduit en exigences

| Ce que Steve a constaté | Exigence qui en découle |
|---|---|
| « Une cloche qui arrête jamais » | Bug audio à traiter à part (section 8). |
| « Pas très beau, très générique, pas de charme » | Le charme vient de détails **fonctionnels réels** et d'un habillage habité, pas d'un volume lisse. |
| « Générer tout l'asset… des perchoirs déjà placés… ça fonctionne pas » | La nef est un **assemblage** de pièces séparées ; les « perchoirs » ne sont plus des objets posés pour la glue, ce sont les **éléments réels** de la station (poignées, rebords, câbles) que la glue utilise. |
| « Une vraie station spatiale basée sur quelque chose de franc » | Chaque famille de pièces a une **référence réelle sourcée** avec ses cotes. |
| « Des blueprints pour tout le level design » | Aucun asset de niveau sans **plan coté + coupe + manifeste de pièces**. |
| « Faire la capsule, ensuite les garde-corps… l'assembler comme on veut » | Kit en **3 couches**, pièces qui s'aimantent par **sockets**, réassemblage libre. |
| « Un outil pour faire le level design… comme Genesis » | Un format de blueprint + une bibliothèque de kits + un outil d'assemblage et de validation réutilisable par le studio. |
| « Les personnages sont pas au niveau » | Charte de proportions stylisées cohérente pour l'équipage (section 5). |

---

## 1. Phase 1 — Recherche : les vraies architectures retenues

Règle : les références servent à **mesurer et comprendre la logique technique**. Aucun logo, nom d'agence ou de société réelle n'apparaît dans le jeu (règle stricte PICO : zéro marque tierce). Dans le jeu, tout porte les noms de l'univers (Meridian, Halden Instruments, Bromo, Talla).

### 1.1 Tableau des cotes réelles vérifiées

| Référence | Cotes réelles | Ce qu'on en tire pour la nef |
|---|---|---|
| **ISS — Harmony (Node 2)** | longueur 6,7 m ; diamètre 4,4 m ; volume pressurisé 70 m³ ; 6 ports d'amarrage CBM ; cabines de couchage pour 4 astronautes ; coque aluminium 5,1 cm d'épaisseur, 98 panneaux anti-météorites | Un **nœud cylindrique** est une brique de base crédible ; 4,4 m de diamètre ≈ une travée de 4 m de la nef. Les cabines de couchage donnent des niches intimes pour le quart de veille. |
| **ISS — racks ISPR** | ≈ 2 m de haut × 1,05 m de large × 85,9 cm de profondeur ; volume interne 1,571 m³ ; 104 kg à vide ; **passages de câbles de chaque côté entre racks** ; pivots en bas pour basculer le rack en maintenance | Les racks **Bromo** deviennent un sous-kit : rack 2 × 1 × 0,86 m. L'espace **derrière** et **entre** les racks est un vrai passage de service à l'échelle de la glue. |
| **ISS — poignées IVA (handrails)** | longueur de prise minimale 14,0 cm ; **dégagement minimal de 3,8 cm** entre le dessous de la poignée et la surface de montage ; section oblongue (rapport L/l 1,66 à 3,0, préféré 2,0) ; couleur standard contrastée ≥ 10:1 avec le fond ; surface antidérapante | Le détail le plus utile du dossier : sous chaque poignée, il y a un **tunnel réel de 3,8 cm**. La glue (6 cm au repos, peut s'aplatir pour passer dans 2 à 4 cm selon la v3) s'y faufile. Les poignées deviennent les « perchoirs » naturels, sans rien ajouter. |
| **ISS — Cupola** | hauteur 1,5 m ; diamètre max 2,95 m ; 7 fenêtres ; fenêtre centrale de 80 cm ; chaque vitre = 4 couches (débris, 2 vitres de pression de 25 mm, anti-rayures) ; volets manuels à molette | Modèle d'un **hublot en dôme** : cadre à facettes, volets, molettes. Donne un rebord circulaire et des joints où la glue peut se coller. |
| **Skylab — Orbital Workshop** | diamètre 6,61 m ; longueur 25,1 m (sans Apollo) ; volume pressurisé 351,6 m³, atelier orbital 270 m³ ; **deux étages** séparés par un plancher-plafond en **grille d'aluminium ajourée** à mailles triangulaires, où les astronautes bloquaient leurs chaussures à cales triangulaires ; fenêtre dans le carré (wardroom) ; bouclier météorites à 0,15 m de la paroi | La nef à 3 hauteurs reprend l'idée de **planchers-grilles** : la glue passe d'un niveau à l'autre par les mailles, et les dessous de grille deviennent des plafonds praticables. Grand volume unique = effet de grandeur. |
| **Gateway — HALO** | dérivé de Cygnus : diamètre 3 m, longueur totale ≈ 7 m ; 3 ports d'amarrage | Référence d'un module étroit : bon pour le **sas de collecte** et les gaines. |
| **Vast — Haven-1** | longueur 10,1 m ; diamètre 4,4 m ; volume pressurisé 45 m³ ; **hublot en dôme de 1,1 m** offrant une vue à 180° ; espace commun 24 m³ ; **panneaux plaqués érable, parois matelassées** ; table utilitaire déployable ; intérieur pensé « comme un hôtel de luxe » plutôt que le style spartiate de l'ISS | La meilleure référence pour **« familier, mais inconfortable »** : bois chaud, matelassage, grand hublot, dans une coque technique. Bois et tissu créent le charme ; l'échelle et les fonctions restent celles d'une station. |
| **Sierra Space — LIFE** | structure gonflable à **trois étages**, 27 ft (≈ 8,2 m) de diamètre ; variantes : 6 m × 9 m (285 m³), 10 m × 9 m (500 m³) | Trois étages dans un volume gonflé : logique des 3 hauteurs de vie de la nef, parois courbes. |
| **Orbital Reef** | volume pressurisé 830 m³ ; conception modulaire | Principe de station assemblée de modules compatibles. |
| **NASA — HAVOC (habitat vénusien)** | dirigeable flottant dans l'atmosphère de Vénus ; à **55 km** : 27 °C, 0,5 bar ; gravité 8,73 m/s² ; l'air respirable est un gaz porteur dans le CO₂ vénusien ; dirigeable robotique 31 m × 8 m ; dirigeable habité 129 m × 34 m | Justifie qu'une station **flotte dans les nuages** de Vénus plutôt qu'en orbite. Formes allongées de dirigeable, enveloppes, nacelles suspendues. |
| **Atmosphère de Vénus** | à ~50–65 km, pression et température proches de celles de la Terre ; nuages opaques d'acide sulfurique | Cohérent avec la station dans les nuages dorés ; à noter : la glue vit dehors dans ces nuages, donc la station pressurisée est pour elle un monde étranger. |

### 1.2 Les détails réels qui créent les micro-passages de la glue (sans faux perchoirs)

| Élément réel | Cote | Usage par la glue de 6 cm |
|---|---|---|
| Dessous d'une poignée IVA | dégagement ≥ 3,8 cm, prise ≥ 14 cm | passage en s'aplatissant ; point d'accroche pour un lancer |
| Espace entre deux racks / passages de câbles latéraux | quelques cm à quelques dizaines de cm | couloir de service caché derrière les racks Bromo |
| Derrière un rack basculé sur ses pivots | rack 85,9 cm de profondeur | cachette, raccourci vertical |
| Mailles triangulaires des planchers-grilles (Skylab) | non cotées dans les sources lues ; à coter au blueprint | passage entre niveaux ; plafond praticable vu d'en dessous |
| Joints et cadres de hublot, volets, molettes | fenêtre centrale Cupola 80 cm, dôme Haven-1 1,1 m | rebord, rainure, point de vue sur Vénus |
| Rail orange des suitports Terminus (lore) | à fixer au blueprint | ligne de guidage colorée, trajet de lancer |
| Gaines de ventilation, chemins de câbles | à fixer au blueprint | réseau de conduits (îlot 6, sas EVA) |

Principe : **on ne pose jamais d'objet « perchoir »**. On place les pièces réelles de la station, et le blueprint marque les surfaces où la glue peut se coller et les points d'élan comme des **annotations de gameplay**, pas comme de la géométrie.

### 1.3 Moodboard « franc » par zone (proposition)

| Zone v3 | Référence principale | Référence secondaire |
|---|---|---|
| Grande nef, 3 hauteurs | Skylab Orbital Workshop (volume unique, planchers-grilles) | LIFE (3 étages, parois courbes) |
| Baie panoramique Vénus | Cupola (cadre à facettes, volets) | Haven-1 (dôme 1,1 m) |
| Coin vie / café / lecture | Haven-1 (bois plaqué, matelassage, table déployable) | Skylab (carré, fenêtre) |
| Labo Halden + R-12 | racks ISPR, labos ISS | — |
| Racks Bromo | ISPR et passages de câbles | — |
| Sas de collecte / sas EVA | HALO / Cygnus (module étroit 3 m) | suitports Terminus |
| Couchettes | Harmony (cabines de couchage) | Haven-1 (couchettes avec rangement) |
| Extérieur / flottaison | HAVOC (dirigeable dans les nuages) | — |

---

## 2. Phase 2 — Blueprints cotés

### 2.1 Ce qu'un blueprint de zone contient (obligatoire avant tout asset)

1. **Plan de dessus coté** de la zone, sur la grille (section 3.1), avec cotes en mètres et en hauteurs de glue.
2. **Coupe verticale** montrant les 3 hauteurs (z = 0, ≈ 4 m, ≈ 8 m), l'épaisseur des planchers, les garde-corps, les gaines.
3. **Coupe à l'échelle de la glue** (zoom × 30 environ) sur au moins un micro-passage de la zone.
4. **Lignes de vue et lignes de lancer** : depuis la hauteur des yeux de la glue (~4–6 cm), ce qu'elle voit ; trajectoires de lancer (petit bond 0,6 m/s à grand lancer 4,5 m/s).
5. **Boucles et raccourcis** : chemins aller-retour, passages cachés.
6. **Refuges biologiques** : plantes en bocal (~1 m), serres (~2,5 m), trajets des humains (bulle ~3 m).
7. **Lignes de vue du robot nettoyeur** et ses trajets de patrouille (sol, murs, voûte).
8. **Manifeste de pièces** : liste des pièces du kit, leur position sur la grille, leur rotation, leur couche.
9. **Sources** : la référence réelle de chaque famille de pièces.

### 2.2 Le format `level.blueprint.json` (proposition)

Lisible par un humain, par un script et par Unity. Exemple réduit :

```json
{
  "schema": "grok.level.blueprint/1",
  "level": "station-invaders/nef-venus",
  "units": "m",
  "grids": { "macro": 1.0, "travée": 4.0, "sub": 0.25, "micro": 0.01 },
  "glue": { "size": 0.06, "squeeze_min": 0.02, "eye_height": 0.05 },
  "kits": ["SM_SI_Struct", "SM_SI_Archi", "SM_SI_Dress"],
  "pieces": [
    { "id": "T3_struct_shell_02", "prefab": "SM_SI_Struct_Shell_4m_01", "layer": "structural",
      "pos": [8.0, -4.0, 0.0], "rot": [0, 90, 0], "sockets": { "E": "T3_struct_shell_03.W" } },
    { "id": "T3_archi_handrail_07", "prefab": "SM_SI_Archi_Handrail_IVA_50cm_01", "layer": "architectural",
      "pos": [9.25, -3.75, 1.10], "rot": [0, 0, 0], "attach": "T3_struct_shell_02.rail_socket_03" }
  ],
  "annotations": {
    "glue_paths": [ { "from": "T3_archi_handrail_07", "to": "T3_dress_cable_02", "type": "crawl" } ],
    "launch_lines": [ { "from": [9.25, -3.75, 1.10], "to": [12.0, -1.0, 4.0], "speed": 3.0 } ],
    "bio_refuges": [ { "pos": [-5.0, -5.2, 1.4], "radius": 1.0 } ],
    "cleaner_patrols": [ { "points": [[4.2, -5.3, 0.0], [8.0, -5.3, 0.0]] } ]
  },
  "budgets": { "tris_total": 150000, "materials": 12, "draw_calls": 150 }
}
```

Le même fichier sert à **générer la scène dans Unity** (instancier les prefabs aux positions données) et à **la vérifier** (section 6).

### 2.3 Ce que les studios font avant de produire

- **Alien: Isolation** : l'équipe a reçu les archives du film *Alien* (plans de conception, polaroids de continuité, photos des décors) et a déconstruit chaque détail ; le film tournait en boucle au studio. Principe : **étudier la source jusqu'au détail** avant de dessiner. Pour nous, la source = les vraies stations + le lore Prophétie + les refs 01–07.
- **Prey (Talos I)** : la station est conçue comme un « méga-donjon » interconnecté, un lieu **conçu pour d'autres usages** (luxe des hôtels néo-déco des années 60–70 dans les zones corporate, bois et cuir ; brutalisme dans les zones anciennes). Principe : le charme vient d'un **lieu qui a une histoire et des usages**, pas d'un décor neutre.
- **Destiny (Bungie)** : ancrer d'abord les espaces dans la réalité, puis amplifier ; **entrées et sorties lisibles**, **éléments héroïques visibles de loin** qui attirent. Pour nous : R-12, perché à ≈ 8,5 m, doit être visible de loin comme point d'appel.
- **Grounded (Obsidian)** : à petite échelle, certains objets paraissent plus grands ou plus petits que ce qu'on imagine ; l'équipe ajuste parfois l'échelle pour coller à l'attente. Principe : **tester l'échelle à hauteur de glue**, pas à hauteur humaine.

---

## 3. Phase 3 — Kit modulaire en 3 couches

### 3.1 Métriques (grille)

| Niveau | Pas | Sert à |
|---|---|---|
| Travée | 4 m | découpage de la nef (6 travées) |
| **Macro** | 1 m | coques, planchers, cloisons, grandes baies |
| **Sous-grille** | 25 cm | racks (1,05 m ≈ 4 × 25 + marge), panneaux, garde-corps, gaines |
| **Micro** | 1 cm | poignées, joints, fentes, micro-passages de la glue (2–6 cm) |

Règles tirées de Joel Burgess (Bethesda, GDC 2013) et du Level Design Book :
- un kit est un **système** : quelques pièces qui s'assemblent sur une grille et donnent beaucoup plus de combinaisons que de pièces ;
- fixer tôt une **dimension unique de porte/passage**, et connaître le **passage le plus étroit** praticable ;
- décider du **footprint** (emprise) de chaque pièce ; les sous-kits ont des emprises **multiples** les unes des autres, sinon les boucles ne se referment plus ;
- garder le **pas de snap aussi grand que possible** ;
- décider tôt la **position du pivot** (en général au sol, au centre de la pièce ; au bord pour les pièces qui « pivotent » comme des tuyaux) ;
- nommer les pièces avec un suffixe 01/02/03 pour que les variantes se rangent ensemble et se remplacent facilement ;
- **ne pas commencer par les pièces héroïques** : la pièce normale est utilisée des centaines de fois ;
- **tester le kit** : test de boucle (le kit se referme-t-il ?), test d'empilement (plusieurs niveaux, planchers avec épaisseur), test des joints (pièces de raccord pour les angles) ;
- les **variantes de texture** sont peu coûteuses et ne demandent pas de revalider la géométrie.

Proposition de nommage : `SM_SI_<Couche>_<Famille>_<Taille>_<Variante>`, par exemple `SM_SI_Archi_Handrail_IVA_50cm_02`.

### 3.2 Les 3 couches

| Couche | Contenu | Grille | Exemples de pièces |
|---|---|---|---|
| **1 · Structural** | coque, travées, planchers-grilles, voûte, cadre de baie, sas | 1 m / 4 m | segment de coque 4 m, plancher-grille 1 × 1 m, anneau de travée, cadre de baie |
| **2 · Architectural** | garde-corps, cloisons, racks, poignées IVA, panneaux muraux, gaines, chemins de câbles, portes, hublots | 25 cm | rack Bromo 2 × 1 × 0,86 m, garde-corps 1 m, poignée IVA 14–50 cm, panneau matelassé, panneau bois plaqué |
| **3 · Set dressing & storytelling** | objets de vie : tasses, carnets, sangles, velcro, plantes en bocal, mini-serres, photos stylisées, outils, linge, taches, autocollants Meridian/Halden (sans marque réelle) | libre, aimanté aux sockets de dressing | tasse à couvercle 12 cm, plante en bocal, carnet, sangle |

La couche 3 porte **le charme et l'histoire** : qui vit ici, ce qu'il a laissé, ce qu'il a réparé. C'est elle qui rend un lieu « habité » comme dans *Grounded*, et c'est elle qui manque le plus à une nef générée d'un bloc.

### 3.3 Sockets et pivots

- Chaque prefab porte des **sockets** : objets enfants vides nommés `SK_<type>_<côté>` (ex. `SK_edge_N`, `SK_rail_03`, `SK_dress_top`).
- Un socket a un **type** (bord de coque, rail, fixation de panneau, point de dressing, passage de câble) ; deux sockets ne s'aimantent que si leurs types sont compatibles.
- Le pivot est posé selon la règle du kit (au sol, au centre, ou au bord pour les pièces linéaires).
- Le snap par grille seul aligne les positions mais **ne sait pas si deux pièces sont connectées** ; les sockets portent cette information, ce qui permet la validation automatique (source : comparaison des méthodes de snap, StraySpark).
- Unity fournit le snap à la grille de la vue Scène ; l'outil maison ajoute le snap par sockets (section 6).

### 3.4 Trim sheets et decals (richesse visuelle à coût VR minimal)

- Une **trim sheet** est une texture faite de bandes horizontales (bordures, joints, vis, grilles, bandes décoratives) ; les meshes font glisser leurs UV le long d'une bande et la réutilisent à n'importe quelle longueur. Une seule feuille 2K peut texturer tout un kit.
- Avantages : moins de matériaux, moins de draw calls, densité de texels cohérente, mémoire réduite — « crucial pour mobile et VR ».
- Associer **trim sheets + decals** (salissures, coulures, usure) pour éviter l'aspect « kit modulaire trop propre ».
- Pour PICO (budget v3 : ≤ 12 matériaux) : viser **2 trim sheets** (station technique ; vie chaleureuse bois/tissu) + **1 atlas de decals** + les matériaux propres à la glue et à la skybox.
- Les **biseaux** sur les arêtes (chanfreins) accrochent la lumière chaude de la baie et donnent du relief sans texture supplémentaire ; ils peuvent être simulés par la normale de la trim sheet sur mobile.

---

## 4. Pourquoi la nef actuelle paraît générique, et la recette du charme

### 4.1 Causes probables d'un asset généré en bloc
- **Proportions neutres** : volumes lisses sans logique technique visible (pas de joints, de fixations, de trappes, d'épaisseurs).
- **Surfaces uniformes** : pas de trim sheets, donc pas de détails répétés cohérents (vis, joints, bordures) ni d'usure.
- **Pas d'épaisseur ni de biseaux** : arêtes vives ou surfaces plates qui ne prennent pas la lumière.
- **Absence de couche 3** : pas d'objets de vie, donc pas d'histoire.
- **Objets ajoutés sans fonction** (« perchoirs déjà placés ») : ils ne racontent rien et cassent la crédibilité.
- **Éclairage plat** ou sans hiérarchie : tout a le même contraste, rien ne guide l'œil.

### 4.2 Recette pour un charme performant sur PICO (URP Mobile VR)

| Levier | Action concrète |
|---|---|
| Silhouette forte | chaque zone a une forme dominante lisible de loin (baie en arc, travées octogonales, racks alignés) ; R-12 visible de loin comme point d'appel |
| Hiérarchie visuelle | contraste et détail concentrés sur ce qui compte (R-12, refuges bio, station à café) ; le reste plus calme |
| Palette contrôlée | palette v3 (enamel, graphite, steel, rubber, ivory, signal), +10 % saturation, chaud (Vénus, bois, tissu) contre froid (métal, racks) |
| « Familier, mais inconfortable » | détails domestiques chaleureux (bois plaqué, matelassage, tasse, carnet — façon Haven-1) dans une coque technique trop grande pour la glue |
| Détails fonctionnels réels | poignées IVA, pivots de racks, volets de hublot, grilles, sangles, velcro : chaque détail a une raison d'être |
| Trim sheets + decals | 2 trim sheets + 1 atlas de decals, biseaux |
| Couche 3 habitée | objets personnels de Mara, Idris, Soo-jin ; traces de café ; plantes |
| Échelle lisible | objets familiers (tasse 12 cm, humain 1,75 m) placés pour que la glue mesure le monde |
| Lumière | baked + 1 directionnelle chaude venant de la baie + ≤ 2 ponctuelles (budget v3) ; lumière chaude dans la nef, zones de veille tamisées |

---

## 5. Personnages : remettre l'équipage au niveau

Steve : « les personnages sont pas au niveau ». Pistes, à articuler avec Genesis (socle d'animation/acteurs du studio) :
- **Charte de proportions stylisées** commune à Mara, Idris et Soo-jin : rapport tête/corps, taille des mains, silhouette propre à chacun, cohérente d'une scène à l'autre. Selon le guide Unity sur les personnages reconnaissables, les proportions donnent l'âge et le ton avant tout détail, et doivent rester cohérentes.
- **Palette signature par personnage** (une couleur dominante, une ou deux de soutien, un accent), choisie pour se détacher du décor ; vérification en niveaux de gris.
- **Silhouette lisible à distance** : à hauteur de glue, les humains sont immenses ; leur silhouette et leur démarche doivent suffire à les reconnaître.
- **Combinaisons Terminus / Talla** : tailles adaptées aux métatypes (lore), détails fonctionnels (poches, sangles, badges sans marque réelle).
- **Visages simples et expressifs** pour le gibberish.
- Validation : capture à hauteur de glue sur l'émulateur PICO, comparaison avec les refs.

---

## 6. Phase 4 — Assemblage, outil et validation

### 6.1 Temps 1 — Immédiat, pour Station Invaders (avant le 1er février 2027)

**A. Pipeline « blueprint d'abord »**
1. Recherche sourcée par zone (section 1) → planche de références.
2. Blueprint coté de la zone (section 2.1) + `level.blueprint.json` (section 2.2).
3. Validation du blueprint par Arthur (cotes, micro-passages, boucles, refuges, lignes de lancer) **avant** toute modélisation.

**B. Kit modulaire Blender → Unity**
- Blender : pièces séparées, une par fichier ou collection, pivot conforme, sockets nommés, UV sur trim sheets, échelle en mètres.
- Export FBX/glTF → Unity : un **prefab par pièce**, avec un composant `ModuleSocket` sur chaque socket.
- **Aucune pièce « nef complète »** ; la nef n'existe que comme assemblage.

**C. Petit outil Unity Editor maison (`StationInvaders.LevelTools`)**
| Fonction | Ce qu'elle fait |
|---|---|
| Snap par sockets | quand on approche une pièce, elle s'aimante au socket compatible le plus proche ; rotation par crans de 90° (ou 45° pour les pièces prévues) |
| Snap à la grille | 1 m / 25 cm / 1 cm selon la couche |
| Import de blueprint | lit `level.blueprint.json` et instancie les prefabs ; exporte la scène assemblée vers le même format |
| **Validateur** | produit un rapport : |

Contrôles du validateur :
1. **Gabarit glue** : une sphère de 6 cm (et une forme aplatie de 2–3 cm) peut-elle passer dans chaque micro-passage annoté ? Les passages prévus sont-ils ≥ 2 cm ?
2. **Surfaces praticables** : sol, murs, plafond, dessous de passerelles ont un collider continu ; pas de trou où la glue tomberait.
3. **Lignes de lancer** : trajectoires dégagées entre points d'élan annotés.
4. **Sockets** : aucun socket obligatoire laissé ouvert, aucun chevauchement de pièces.
5. **Aucun « perchoir » artificiel** : pas d'objet dont le nom ou le rôle est un perchoir posé pour la glue.
6. **Budget VR** : triangles ≤ 150 000, matériaux ≤ 12, draw calls ≤ 150, lumières temps réel ≤ budget v3.
7. **Marques tierces** : aucun nom ou logo réel dans les noms d'assets, textures ou textes.
8. **Échelle** : chaque prefab à l'échelle 1, pas de scale non uniforme inattendu.

### 6.2 Temps 2 — Vision studio : « le Genesis du level design »

- Le format `level.blueprint.json`, la bibliothèque de kits et le validateur ne dépendent pas de Station Invaders : ils deviennent un outil commun de Grok Engine, à côté de `Foundation/Genesis`.
- **Bibliothèque de kits** par univers (stations, lofts, extérieurs martiens…), chaque kit avec sa fiche de recherche et ses cotes.
- **Un blueprint par niveau**, versionné, relu comme un document de conception.
- **Validateur configurable** par jeu (taille du joueur, budget plateforme, règles de marques).
- Règle de production : pas d'assemblage sans blueprint validé ; pas de blueprint sans recherche sourcée.
- À décider avec Steve et Archi (barre technique studio) : moteur cible de l'outil studio (Unity pour PICO, autre pour Genesis).

---

## 7. La méthode en 4 phases (résumé)

1. **Recherche en profondeur** — références réelles sourcées, cotes, logique technique, moodboard par zone.
2. **Blueprints cotés** — plan de dessus, coupes, coupe à l'échelle de la glue, lignes de vue et de lancer, boucles, refuges, patrouilles, manifeste de pièces.
3. **Kit modulaire en 3 couches** — Structural / Architectural / Set dressing, grille 1 m / 25 cm / 1 cm, sockets, trim sheets.
4. **Assemblage et charme** — assemblage pièce par pièce (capsule, puis garde-corps, puis panneaux…), couche 3 habitée, lumière, validation automatique puis revue à hauteur de glue sur l'émulateur PICO.

---

## 8. Bug audio : la cloche qui sonne sans arrêt (à traiter à part)

- Constat de Steve pendant le test de The Sword : une cloche sonne en boucle.
- Piste à vérifier en premier (hypothèse, non confirmée) : dans les SFX livrés (`pico-audio/SFX/SFX.md`), `SFX_R12_Resonance_Douce.wav` est décrit comme « trois notes cristallines (mi, si, sol) » et prévu « à placer en 3D sur `Prop_R12_Tank` ». Mesure sur la copie de la box : pics spectraux à ≈ 659 Hz et ≈ 988 Hz, soit bien mi et si ; durée 3,6 s, son qui s'éteint. Si ce one-shot est réglé en boucle (`loop`) ou redéclenché par un événement répété, il sonnerait comme une cloche sans fin. `SFX_Glue_Charge_Electrique.wav` finit aussi par un « petit tintement ».
- Diagnostic proposé : en Play, lister les `AudioSource` actives et leur clip, repérer celles en boucle ; vérifier `loop`, les déclencheurs répétés (`InvokeRepeating`, événements d'animation, timers) et les doublons de sources.
- Critère de correction : plus aucune cloche en boucle pendant une session complète ; la résonance de R-12, si elle est gardée, reste un appel ponctuel et espacé.

---

## 9. Premières étapes proposées à Steve (dès son feu vert)

1. **Chasse à la cloche** : diagnostic audio en Play sur la scène assemblée, correction, vérification sur l'émulateur PICO.
2. **Dossier de recherche et planches de références par zone** : photos et schémas des vraies stations (ISS, Skylab, Haven-1, Cupola, HALO, HAVOC), avec cotes, plus le lore Prophétie ; validation par Steve sur une planche.
3. **Blueprint coté de la grande nef** : plan de dessus, coupes verticales, coupes à l'échelle de la glue, manifeste de pièces, micro-passages réels ; validation par Steve avant modélisation.
4. **Kit graybox modulaire + outil de snap** : pièces de preuve sans texture (phase « proof » de Bethesda), assemblage pièce par pièce dans Unity, validateur de gabarit 6 cm ; Steve voit l'assemblage se faire pièce par pièce, puis la passe artistique (trim sheets, couche 3, lumière).

---

## 10. Sources lues (vérifiées le 22 décembre 2026)

**Stations spatiales et Vénus**
- Harmony (ISS module), Wikipedia — https://en.wikipedia.org/wiki/Harmony_(ISS_module) (6,7 m ; 4,4 m ; 70 m³ ; cabines pour 4 ; coque 5,1 cm ; 98 panneaux)
- Harmony Module, NASA — https://www.nasa.gov/international-space-station/harmony-module/ (22 ft ; 14 ft)
- International Standard Payload Rack, Wikipedia — https://en.wikipedia.org/wiki/International_Standard_Payload_Rack (2 m × 1,05 m × 85,9 cm ; 1,571 m³ ; passages de câbles ; pivots)
- SSP 50005, ISS Crew Integration Standard, NASA (1999), PDF — https://spacecraft.ssl.umd.edu/design_lib/SSP50005rC.ISS_crew_integ.pdf (§11.8.2 : poignées IVA, prise ≥ 14,0 cm, dégagement ≥ 3,8 cm, contraste ≥ 10:1)
- « Term used to identify the blue bars/rails in the ISS? », Space Stack Exchange — https://space.stackexchange.com/questions/38973/term-used-to-identify-the-blue-bars-rails-in-the-iss
- Cupola (ISS module), Wikipedia — https://en.wikipedia.org/wiki/Cupola_(ISS_module) (1,5 m ; 2,95 m ; fenêtre centrale 80 cm ; 4 couches de vitres ; volets)
- Skylab, Wikipedia — https://en.wikipedia.org/wiki/Skylab (6,61 m ; 25,1 m ; 351,6 m³ ; atelier 270 m³)
- Skylab: A Guidebook, chapitre 4 — https://www.american-spacecraft.org/documents/ep/ep-107/chapter-4.html (deux compartiments séparés par un plancher perforé ; fenêtre du carré)
- Skylab Technical Diagrams, NASA — https://www.nasa.gov/gallery/skylab-technical-diagrams/
- NASA History, PDF 19760022256 — https://ntrs.nasa.gov/api/citations/19760022256/downloads/19760022256.pdf (planchers et plafonds en grille d'aluminium ajourée, « two-story space cabin »)
- « Skylab », The New Yorker, 1973 — https://www.newyorker.com/magazine/1973/05/05/skylab (grille à mailles triangulaires, chaussures à cales triangulaires)
- HALO, Thales Alenia Space — https://www.thalesaleniaspace.com/en/news/lunar-gateways-halo-pressurized-module-preparation-shipment-united-states (diamètre 3 m, ≈ 7 m, 3 ports)
- Haven-1, Vast — https://www.vastspace.com/haven-1 (dôme 1,1 m, vue 180°)
- Haven-1, Wikipedia — https://en.wikipedia.org/wiki/Haven-1 (10,1 m ; 4,4 m ; 45 m³)
- « Vast Unveils Designs for Haven-1 Station », Payload, 11 oct. 2024 — https://payloadspace.com/vast-unveils-designs-for-haven-1-station/ (érable plaqué, parois matelassées, espace commun 24 m³)
- LIFE habitat, Sierra Space — https://www.sierraspace.com/commercial-space-stations/life-space-habitat/ (3 étages, 27 ft ; variantes 285 / 500 m³)
- Orbital Reef, Wikipedia — https://en.wikipedia.org/wiki/Orbital_Reef (830 m³ ; modulaire)
- HAVOC, Wikipedia — https://en.wikipedia.org/wiki/High_Altitude_Venus_Operational_Concept_(HAVOC) (55 km : 27 °C, 0,5 bar ; 8,73 m/s² ; 31 m × 8 m ; 129 m × 34 m)
- HAVOC, NASA — https://www.nasa.gov/general/havoc/
- Atmosphere of Venus, Wikipedia — https://en.wikipedia.org/wiki/Atmosphere_of_Venus (~50–65 km proches des conditions terrestres ; nuages d'acide sulfurique)

**Level design modulaire et direction artistique**
- Joel Burgess, « Skyrim's Modular Level Design », GDC 2013, transcription — http://blog.joelburgess.com/2013/04/skyrims-modular-level-design-gdc-2013.html
- « Modular kit design », The Level Design Book — https://book.leveldesignbook.com/process/blockout/metrics/modular
- « Environment Art », The Level Design Book — https://book.leveldesignbook.com/process/env-art
- « Designing Prey's sci-fi space station to be like a mega-dungeon », Game Developer, 2017 — https://www.gamedeveloper.com/design/designing-i-prey-i-s-sci-fi-space-station-to-be-like-a-mega-dungeon-
- « The making of Alien: Isolation », PC Gamer — https://www.pcgamer.com/the-making-of-horror-masterpiece-alien-isolation-it-was-a-giddy-exhausting-intense-time/
- « Forging a new reality: Bungie on Destiny's art direction », Game Developer, 2014 — https://www.gamedeveloper.com/production/forging-a-new-reality-bungie-on-i-destiny-i-s-art-direction
- « Three Big Ways Grounded Nails Its Micro-Scaled Setup », Game Informer, 2020 — https://gameinformer.com/2020/04/28/three-big-ways-grounded-nails-its-micro-scaled-setup
- « Trim Sheets & Texture Atlases », 3DTexel — https://3dtexel.com/trim-sheets-texture-atlases-the-game-environment-workflow/
- « Eduard Kolokolov on Stylized Environment Art », VSQUAD — https://vsquad.art/blog/articles/eduard-kolokolov-stylized-environment-art/
- « How to Design a Recognizable Character for Your Video Game », Unity — https://unity.com/blog/design-recognizable-video-game-characters
- « Modular Kit Snapping in UE5 », StraySpark, 2026 — https://www.strayspark.studio/blog/modular-kit-snapping-ue5-comparison-2026
- « Scene view grid snapping », Unity 6 Manual — https://docs.unity3d.com/6000.4/Documentation/Manual/GridSnapping.html
- « Draw Call Cost Analysis », Meta Horizon Developers — https://developers.meta.com/horizon/documentation/unity/po-draw-call-analysis/

**Documents internes du projet**
- `/workspace/pico-docs/station-invaders-level-design.md` (v3)
- `/workspace/pico-audio/SFX.md`

**Non vérifié / limites**
- La taille des mailles triangulaires de Skylab n'est pas cotée dans les sources lues ; à coter au blueprint à partir de schémas techniques.
- Lone Echo : seule la référence de locomotion (lancers) est reprise du level design v3 ; aucune source de level design de Lone Echo n'a été lue en détail.
- Les couleurs bleue/jaune des poignées ISS n'ont pas été confirmées par une source lue (le forum visé a refusé la lecture) ; la norme lue dit seulement « couleur standard » à contraste ≥ 10:1.

---

## 11. Tour de GitHub (dépôts open-source vérifiés, 100 % locaux)

### Retenus
- **ProBuilder** ([Unity-Technologies/com.unity.probuilder](https://github.com/Unity-Technologies/com.unity.probuilder), Unity Companion License) : greybox rapide uniquement, jamais pour l'art final.
- **Export Blender → Unity** ([EdyJ/blender-to-unity-fbx-exporter](https://github.com/EdyJ/blender-to-unity-fbx-exporter), MIT) : verrouille axes, échelle et pivots entre Blender et Unity, ce qui protège les sockets.
- **world-kit** ([iamnbutler/world-kit](https://github.com/iamnbutler/world-kit), MIT) : modèle de recette idéal — chaque pièce est un script Python Blender qui sort un mesh + ses métadonnées (`kit.json`), évitant les tables de sockets écrites à la main.
- **planwalk** ([MrPawelCz/planwalk](https://github.com/MrPawelCz/planwalk), MIT) : modèle de format — un plan JSON passe par un validateur local sans serveur ni clé d'API, directement exploitable par un agent.

### Retenus sous conditions
- **DeBroglie** ([BorisTheBrave/DeBroglie](https://github.com/BorisTheBrave/DeBroglie), MIT) : Wave Function Collapse en C#. Uniquement pour remplir du décor répétitif, jamais pour décider le plan d'une salle.
- **Realtime-CSG 2.0** ([Nuklear-Interactive/Realtime-CSG-2.0](https://github.com/Nuklear-Interactive/Realtime-CSG-2.0), MIT) / **Chisel** ([RadicalCSG/com.chisel](https://github.com/RadicalCSG/com.chisel), MIT) : alternatives greybox compatibles Unity 6.3+ (doublon avec ProBuilder).
- **object-snapper** ([AFreoN/object-snapper](https://github.com/AFreoN/object-snapper), MIT) : collage sur surface simple, sans typage de sockets.
- **driven-decals** ([Anatta336/driven-decals](https://github.com/Anatta336/driven-decals), MIT) : plan B si les decals projetés URP coûtent trop cher sur PICO.
- **unity-mcp** ([CoplayDev/unity-mcp](https://github.com/CoplayDev/unity-mcp), MIT) : optionnel (à évaluer avec Archi), jamais une dépendance obligatoire.

### Écartés
- **TrenchBroom** ([TrenchBroom/TrenchBroom](https://github.com/TrenchBroom/TrenchBroom), GPL-3.0) : outil de brushes, pas un assembleur de kits à sockets ; gardé comme référence d'ergonomie.
- **Scopa** ([radiatoryang/scopa](https://github.com/radiatoryang/scopa), MIT) : explicitement marqué « not ready for production ».
- **SabreCSG** ([sabresaurus/SabreCSG](https://github.com/sabresaurus/SabreCSG)) : archivé.
- **Tremble** et **Tessera** : payants / Asset Store (Tessera repose sur DeBroglie).
- **Edgar-Unity** ([OndrejNepozitek/Edgar-Unity](https://github.com/OndrejNepozitek/Edgar-Unity), MIT) et **LDtk** ([deepnight/ldtk](https://github.com/deepnight/ldtk), MIT) : 2D uniquement (on retient juste le principe du layout exporté en JSON).
- **mcp-for-blender** (GPL-3.0) : inutile ; `blender --background --python` est 100 % reproductible et scriptable.

**Conclusion GitHub :** aucun dépôt open-source ne fait bout en bout « blueprint coté → kit à sockets → assemblage Unity → validation VR 6 cm ». Le mini-outil maison reste indispensable.

---

## 12. Tour de Reddit (retours de terrain en production)

- **Casser l'effet « Lego / générique »** ([r/gamedev](https://www.reddit.com/r/gamedev/comments/1be6dki/making_modular_enviornments_not_look_so_modular/), [r/gamedev](https://www.reddit.com/r/gamedev/comments/nsxjck/repetitive_patterns_with_modular_assets/), [r/leveldesign](https://www.reddit.com/r/leveldesign/comments/3uh6jx/games_with_good_and_bad_use_of_modular/), [r/leveldesign](https://www.reddit.com/r/leveldesign/comments/sdu3kf/implementing_modular_3d_architecture_into_a_game/), [r/leveldesign](https://www.reddit.com/r/leveldesign/comments/1ozfrxz/im_making_buildings_for_a_city_but_they_feel_a/), [r/leveldesign](https://www.reddit.com/r/leveldesign/comments/1l33nnl/improving_realism/)) : garder les pièces répétées sobres, mettre la personnalité dans les **pièces héros hors grille**, les **decals**, la **passe d'usure**, le **set dressing narratif** et les ruptures de symétrie ; toujours commencer par le blockout et l'intention, jamais par l'art fini.
- **Blender vs Unity** ([r/Unity3D](https://www.reddit.com/r/Unity3D/comments/1kj9n9j/how_do_you_make_your_interior_levels_modular/), [r/IndieDev](https://www.reddit.com/r/IndieDev/comments/1rr3qv1/building_levels_blender_vs_unity/), [r/gamedev](https://www.reddit.com/r/gamedev/comments/78pv22/need_some_advice_on_blender_to_unity_level_design/)) : fabriquer chaque pièce dans Blender (1 fichier par pièce, 1 unité = 1 m), assembler dans Unity, ne pas faire confiance à la grille par défaut de Unity sans snap strict.
- **Geometry Nodes, PCG et WFC** ([r/gamedev](https://www.reddit.com/r/gamedev/comments/181tl1b/is_blender_geometry_node_good_for_making_game/), [r/blender](https://www.reddit.com/r/blender/comments/1pafd15/what_is_your_practical_use_of_geometry_nodes/), [r/proceduralgeneration](https://www.reddit.com/r/proceduralgeneration/comments/15i2wyw/wave_function_collapse_in_game_dev_expectation_vs/), [r/Unity3D](https://www.reddit.com/r/Unity3D/comments/1bd1y0p/wave_function_collapse_in_action/)) : Geometry Nodes est utile pour générer des familles de pièces (à figer en mesh propre) ; WFC est survendu — utile pour remplir des trous répétitifs, pas pour composer un lieu mémorable.
- **IA et LLM en level design 3D** ([r/aigamedev](https://www.reddit.com/r/aigamedev/comments/1vr5yfy/even_with_gemini_37_and_gpt_luna_ai_is_completely/), [r/aigamedev](https://www.reddit.com/r/aigamedev/comments/1wsioyg/how_do_you_make_high_quality_3d_environments_with/), [r/aigamedev](https://www.reddit.com/r/aigamedev/comments/1sj09hd/what_part_of_ai_game_asset_gen_is_still/), [r/aigamerdevs](https://www.reddit.com/r/aigamerdevs/comments/1yj8hwq/can_ai_generate_a_modular_environment_pieces_for/), [r/blender](https://www.reddit.com/r/blender/comments/1bi5g3w/llmassisted_modeling/)) : consensus brutal — les LLM raisonnent mal en 3D libre (portes en l'air, escaliers dans les murs) et la génération 3D IA dérive en style et brûle des crédits. Ce qui fonctionne : **pièces modulaires préfabriquées sur une même grille + scripts + validation automatique**.
- **Références réelles et VR** ([r/leveldesign](https://www.reddit.com/r/leveldesign/comments/1g0me37/is_it_ok_to_build_levels_based_on_existing/), [r/leveldesign](https://www.reddit.com/r/leveldesign/comments/1uz5nj4/website_with_3d_floor_plans_references_for/), [r/Unity3D](https://www.reddit.com/r/Unity3D/comments/1lvjytc/modular_asset_optimization/), [r/Unity3D](https://www.reddit.com/r/Unity3D/comments/anuqcb/managing_vr_optimization_in_a_large_scale_high/)) : partir d'espaces réels et de cotes d'architecture (*Neufert*), adapter au gameplay, cuire la majorité des lumières et garder le rendu forward en VR mobile.

---

## 13. Comparaison anciennes vs nouvelles méthodes (filtre anti-hype)

### Ce qu'on jette (hype ou impasse VR)
- Générer une scène entière d'un bloc avec des perchoirs posés sans fonction réelle.
- Génération 3D IA cloud (Meshy, services à crédits) pour le kit et le décor : géométrie sale, style instable, dépendance externe.
- Outils payants/fermés (Tessera, Tremble) et ponts TrenchBroom immatures (Scopa).
- Procédural (WFC, Edgar) pour concevoir l'architecture d'un lieu unique.
- Pilotage conversationnel en direct de Blender ou Unity via MCP comme pipeline principal (non reproductible).

### Ce qu'on garde de l'ancien (colonne vertébrale éprouvée)
- Recherche de références réelles + blueprints cotés (plan, coupes, échelle 6 cm).
- Greybox jouable minimaliste avant tout art.
- Kit modulaire 3 couches sur grille stricte avec sockets, fabriqué pièce par pièce dans Blender et assemblé dans Unity.
- Trim sheets, decals, passe d'usure, set dressing narratif et quelques pièces héros hors grille.

### Ce qu'on garde du nouveau (100 % local, scriptable, déterministe)
- `level.blueprint.json` comme source unique de vérité.
- Scripts Blender paramétrés (`blender --background --python`) qui exportent chaque pièce + son `kit.json` de sockets.
- Assembleur automatique JSON → Unity par sockets.
- Validateur automatique (gabarit 6 cm / 2–3 cm, sockets fermés, budget VR, zéro marque tierce) + captures caméras standardisées.

---

## 14. Méthode 100 % locale et matrice Frontier vs Recette Figée (modèle `Fabrication`)

**Principe :** aucune API externe, aucun service cloud. Toute étape de recette ne démarre qu'une fois l'étape Frontier précédente validée.

| Étape | Rôle | Exécutant | Outillage local |
|---|---|---|---|
| 1. Recherche architecturale & cotes réelles | Synthèse sourcée + planche de références | **Modèle Frontier** | Web/sources locales |
| 2. Blueprint coté & intention de jeu | Plan 2D, coupes, trajets 6 cm, `level.blueprint.json` | **Modèle Frontier** (validé Steve/Arthur) | `blueprint_check`, `blueprint_planche` |
| 3. Greybox jouable | Volumes bruts pour tester l'échelle et les lancers | **Tout agent (recette)** | `unity_greybox` |
| 4. Fiches des pièces du kit | Proportions, silhouette, rôle, sockets | **Modèle Frontier** | Fiches kit + trim sheets |
| 5. Fabrication des pièces Blender | 1 script/fichier par pièce + `kit.json` | **Tout agent (recette)** | `kit_build` (Blender CLI) |
| 6. Contrôle géométrique des pièces | Pivots, axes, tris, UV, sockets | **Tout agent (recette)** | `kit_check` |
| 7. Import & prefabs Unity | Prefabs + composants `ModuleSocket` | **Tout agent (recette)** | `unity_import_kit` |
| 8. Assemblage JSON → Unity | Montage déterministe par sockets | **Tout agent (recette)** | `unity_assemble` |
| 9. Set dressing & usure | Pose d'objets de vie selon règles de zone | **Tout agent (recette)** | Règles de zone + prefabs |
| 10. Validation automatique | 6 cm, collisions, budget VR, zéro marque | **Tout agent (recette)** | `unity_validate` |
| 11. Captures standardisées | Grille de caméras fixes + hauteur 6 cm | **Tout agent (recette)** | `unity_capture` |
| 12. Critique du charme & arbitrages | Regard artistique, lisibilité, âme du lieu | **Modèle Frontier** + Steve | Captures + build PICO |
| 13. Conception & entretien des outils | Faire évoluer la chaîne comme `Fabrication` | **Modèle Frontier** (Archi) | Scripts locaux studio |
| 14. Corrections après refus | Mesurables = ouvrier ; goût/intention = frontier | **Selon le type** | Boucle fermée `taches.db` |
