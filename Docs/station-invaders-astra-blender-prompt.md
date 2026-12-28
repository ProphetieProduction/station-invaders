# Prompt Blender pour Astra (GPT-6.3) — Grande nef de Station Invaders au-dessus de Vénus (v3 finale)

*À donner à Astra avec les 7 images de référence et le level design v3. Version 3 finale, 21 décembre 2026, après le « Go » de Steve.*

---

## Comment fournir les références à Astra

| Fichier | Rôle pour Astra |
|---|---|
| \`refs/ref-07-venus-baie-2049.png\` | **Fait foi pour la skybox Vénus et l'éclairage chaud doré.** Grande nef, baie pressurisée, nuages dorés de Vénus, robot nettoyeur magnétique, orbe Pip doré. |
| \`refs/ref-05-grande-nef-2049.png\` | Structure de la grande nef, 3 hauteurs, îlots. **La Terre visible est remplacée par Vénus (voir ref-07).** |
| \`refs/ref-06-glue-oeuf-reflet.png\` | Échelle de la glue (~6 cm) et gag du reflet. Glue non modélisée. |
| \`refs/ref-02-familier-inconfortable.png\` | Coin vie familier mais inconfortable ; **photo à rendre stylisée / non identifiable**. |
| \`refs/ref-04-glue-creature.png\` | Forme et matière de la glue. Non modélisée. |
| \`refs/ref-01-module-overview.png\` | Style, props, orbe Guardian. Échelle obsolète ; **Terre → Vénus**. |
| \`refs/ref-03-glue-pov-ceiling.png\` | Ambiance vue d'en haut. Échelle obsolète ; **Terre → Vénus**. |
| \`station-invaders-level-design.md\` (v3) | **Fait foi sur toute divergence mineure** avec une image ou ce prompt. |

Écart connu : ref-07 montre une silhouette agrippée à l'extérieur de la baie ; ne pas la modéliser.

---

## PROMPT

Tu modélises en Blender (4.x) la **grande nef de la station-relais / station d'étude **Meridian** (2049), au-dessus des nuages de Vénus**, pour le jeu VR **Station Invaders**, export vers **Unity 6** (PICO OS 6, émulateur PICO). Travaille par **script Python Blender** reproductible et modulaire. Livre \`.blend\`, \`.glb\`, \`.fbx\`, le script, des rendus de contrôle et un rapport.

### 1. Zéro marque réelle
- Aucun logo, aucune marque, aucun nom d'entreprise ou de service réel, aucun texte de marque.
- Le robot-nettoyeur est un modèle générique de station, sans marque ni nom visible.
- Photos personnelles : stylisées, silhouettes ou portraits floutés, non identifiables.
- Noms autorisés si besoin de marquage : Meridian, Bromo, Halden Instruments, Talla, Guardian — de préférence remplacés par des pictogrammes neutres.

### 2. Style
**Everyday Machines** : silhouettes lisibles, joints plausibles, biseaux nets, émail chaud, poignées sombres, métal brossé, accents saturés réservés aux commandes, arêtes légèrement exagérées. **Familier mais inconfortable**, **+10 % saturation**, ~10 % cartoon. Micro-gravité : vie et rangements sur sol, murs, passerelles et voûte.

### 3. Skybox et éclairage : Vénus
- Derrière la grande baie panoramique pressurisée : **nuages tourbillonnants dorés, crème et ambre de Vénus**, nuances cuivrées. **Aucune Terre.**
- Lumière **chaude et dorée** venant de la baie, cohérente avec la palette de direction artistique du [README](../README.md).
- Livre une skybox simple (image équirectangulaire ou cubemap 2048, ou sphère inversée texturée) dans \`Exterior_Backdrop\`.
- Quai extérieur, bras robotisés et vaisseau amarré au-dessus des nuages, low-poly.

### 4. Unités, axes, dimensions
- 1 unité = 1 m ; origine au centre du sol ; +X longueur, +Y baie, +Z haut.
- Nef voûtée octogonale **24,00 × 14,00 × 12,00 m**, **6 travées de 4 m**, nervures à x = −12, −8, −4, 0, 4, 8, 12.
- Section : sol plat 8 m ; pans bas jusqu'à z = 3 ; parois z = 3 à 9 ; voûte plate 8 m à z = 12.
- 3 hauteurs : sol z = 0 ; passerelles médianes z ≈ 4,0 m ; hautes z ≈ 8,0 m (largeur 1,40 m, garde-corps 1,00 m).
- Baie courbe côté +Y, 18 × 7 m (z = 2 à 9), verre épais.
- Écoutilles d'extrémité Ø 2,40 m ; gaines ≥ 0,25 × 0,25 m.
- Références d'échelle (non exportées) : humain 1,75 m, glue **0,06 m**, petit de la glue ~0,03 m.

### 5. Zones et îlots
| Zone | Emplacement | Contenu minimal |
|---|---|---|
| \`Zone_SampleAirlock\` — sas de collecte d'échantillons (intro) | extrémité −X, niveau bas | petit sas cylindrique avec trappe extérieure, berceau de conteneur d'échantillons, bras ou conduit de collecte, voyants ; relié au labo |
| 1 · Postes personnels | −Y, T2–T3 | 4 postes, photos stylisées, câbles ; écran éteint **RF1** |
| 2 · Coin vie / café / lecture | −Y, T1–T2 | \`Prop_CoffeeStation\` (station à café), tasses, **gobelet inox RF2**, sièges Talla à coussins minces, coin lecture suspendu, **miroir RF4**, niche de Pip, plante en bocal \`Prop_BioPlant\` |
| 3 · Sport face à la baie | +Y, T1–T2 | tapis à harnais, rameur, vélo suspendu, élastiques |
| 4 · Labo **Halden Instruments** | −X, T1 centre | paillasses, instruments, caisson S-07 entrouvert, **RF3**, tube de gel ouvert, **\`Prop_R12_Tank\`** verrouillé à z ≈ 8,5 m |
| 5 · Racks **Bromo** + \`Zone_Greenhouse\` + rangements | −Y, T4–T6 | racks, \`Prop_ElecNode\`, serre verticale compacte lumineuse, mini-serres, filets et caisses sur murs et voûte |
| 6 · Suitports **Terminus** + gaines | +X, T6 | suitports à entrée arrière, rail orange, voyant vert, sas de secours, gaines |

### 6. Props et objets v3 (nomenclature Unity 6)
Racine de prefab et nom d'objet :

| Nom | Description | Collection |
|---|---|---|
| \`Zone_SampleAirlock\` | sas de collecte d'échantillons de l'intro | \`Env_Structure\` / \`Zones\` |
| \`Prop_R12_Tank\` | caisson objectif verrouillé, hublot, voyant ; contient le **petit de la glue** (petite forme visible en silhouette douce à travers le hublot, ~3 cm) | \`Props_Interactive\` |
| \`Prop_CleanerBot\` | robot-nettoyeur magnétique, disque Ø ~0,45 m, hauteur ~0,15 m, brosse, petit voyant ; versions posées au sol et sur mur pour contrôle | \`Props_Interactive\` |
| \`Prop_CoffeeStation\` | station à café du coin vie, réservoir, bec, tasses | \`Props_Interactive\` |
| \`Prop_CoffeePuddle\` | flaque / goutte de café (décals en apesanteur possibles sur murs), ~0,08–0,15 m | \`Props_Interactive\` |
| \`Prop_ElecNode\` | panneau, câble ou contact électrique où la glue absorbe une charge | \`Props_Interactive\` |
| \`Prop_BioPlant\` | plante en bocal, petit îlot biologique lisible | \`Props_Static\` |
| \`Zone_Greenhouse\` | mini-serres et serre verticale, îlots biologiques lisibles | \`Props_Static\` |
| \`Char_Pip_Guardian\` | orbe Guardian (CP-04), Ø 0,25–0,35 m, lueur dorée douce, avec niches | \`Props_Static\` |
| \`SM_REFL_RF1\` … \`SM_REFL_RF5\` | 5 surfaces réfléchissantes : RF1 écran éteint, RF2 gobelet inox, RF3 vitre de caisson Halden, RF4 miroir de cabine, RF5 vitre de la baie | \`Reflective_Surfaces\` |

Les îlots biologiques doivent être **très lisibles** : verre clair, plantes vertes, lumière douce chaude légèrement verdoyante.

### 7. Échelle 6 cm et micro-détails
Détails lisibles de très près : rebords de tasses, vis principales, joints, grilles, câbles ≥ 1 cm, sangles. Géométrie pour les silhouettes, micro-détails en normal map. Passages d'infiltration de 2–4 cm sous certaines grilles et portes.

### 8. Perchoirs (empties, m)
| Id | Perchoir | (x, y, z) |
|---|---|---|
| H01 | Rebord du caisson S-07 | (−10,50 ; −1,00 ; 1,05) |
| H02 | Dessus d'instrument Halden | (−9,00 ; −2,50 ; 1,60) |
| H03 | Passerelle médiane T1 | (−9,50 ; 2,00 ; 4,00) |
| H04 | Poutrelle haute sous R-12 | (−8,00 ; 0,50 ; 7,80) |
| H05 | Caisson R-12 | (−7,50 ; 1,20 ; 8,50) |
| H06 | Filet cargo de la voûte | (−4,00 ; 0,00 ; 11,20) |
| H07 | Coin lecture suspendu | (−7,00 ; −4,50 ; 4,20) |
| H08 | Rebord de tasse, coin vie | (−9,50 ; −5,50 ; 1,00) |
| H09 | Haut d'écran, poste perso | (−3,00 ; −5,80 ; 1,70) |
| H10 | Poste médian | (−2,00 ; −4,80 ; 4,60) |
| H11 | Vélo suspendu | (−8,00 ; 4,50 ; 7,50) |
| H12 | Cadre haut de la baie | (−2,00 ; 6,60 ; 8,80) |
| H13 | Garde-corps médian face baie | (2,00 ; 5,20 ; 4,90) |
| H14 | Sommet rack Bromo | (5,00 ; −5,50 ; 2,40) |
| H15 | Haut de la serre | (7,50 ; −4,00 ; 3,20) |
| H16 | Passerelle haute T5 | (6,00 ; −2,00 ; 8,00) |
| H17 | Rail orange suitport | (10,50 ; −3,00 ; 1,80) |
| H18 | Grille de gaine de voûte T6 | (9,00 ; 1,00 ; 11,00) |
| H19 | Gaine transparente médiane | (3,00 ; 0,50 ; 6,50) |
| H20 | Poutrelle traversante centrale | (0,00 ; 0,00 ; 8,20) |
| H21 | Sas de collecte (intro) | (−11,60 ; 0,00 ; 1,20) |
| H22 | Station à café | (−8,80 ; −5,60 ; 1,10) |
| H23 | Bord de mini-serre | (−5,00 ; −5,20 ; 1,40) |
| H24 | Nœud électrique rack Bromo | (4,20 ; −5,30 ; 1,60) |

Règle : deux voisins à ≤ 3 m et un voisin de secours à ≤ 1 m ; grands lancers avec ligne de vue dégagée.

### 9. Collections
\`\`\`
StationInvaders_NefTerminus_Venus
├── Env_Structure
│   └── Zones            Zone_SampleAirlock
├── Modules_Bays
├── Catwalks
├── Sticky_Surfaces
├── NonSticky_Surfaces
├── Reflective_Surfaces  RF1–RF5
├── Props_Interactive    Prop_R12_Tank, Prop_CleanerBot, Prop_CoffeeStation, Prop_CoffeePuddle, Prop_ElecNode, …
├── Props_Static         Prop_BioPlant, Zone_Greenhouse, Char_Pip_Guardian, …
├── Vents_Routes
├── Exterior_Backdrop    skybox Vénus, quai, bras, vaisseau
├── Perches              H01–H24
├── Lighting_Refs
├── Colliders
└── Refs_Scale           (non exporté)
\`\`\`
Nommage général : \`SM_<Collection>_<Zone>_<Nom>_<nn>\` pour la structure ; les noms \`Prop_\`, \`Zone_\`, \`Char_\` ci-dessus sont les noms de prefab Unity et priment pour ces objets. Colliders \`COL_\`. Anglais, sans accents.

### 10. Budget
| Ensemble | Triangles max |
|---|---|
| Structure + travées + passerelles | 45 000 |
| Props statiques | 55 000 |
| Props interactifs (dont robot nettoyeur magnétique, R-12, café, nœuds) | 22 000 |
| Gaines | 10 000 |
| Surfaces réfléchissantes | 2 000 |
| Décor extérieur + skybox | 10 000 |
| **Total rendu** | **≤ 150 000** |

Instances liées pour les éléments répétés. ≤ 12 matériaux. ≤ 150 draw calls.

### 11. Matériaux et palette
| Matériau | RGB linéaire | sRGB hex |
|---|---|---|
| \`M_Enamel_Red\` | 0.395 / 0.041 / 0.019 | #A93926 |
| \`M_Graphite\` | 0.033 / 0.029 / 0.026 | #33302D |
| \`M_Steel_Brushed\` | 0.58 / 0.56 / 0.51 | #C8C5BD |
| \`M_Rubber_Dark\` | 0.02 / 0.019 / 0.018 | #272624 |
| \`M_Ivory\` | 0.73 / 0.67 / 0.55 | #DED6C4 |
| \`M_Signal\` | 0.68 / 0.063 / 0.018 | #D74724 (commandes seulement) |

Ajouts : \`M_Chrome_Mirror\` (RF2, RF4), \`M_Glass_Dark\` (RF1, RF3, RF5), \`M_Coffee\` (brun chaud), \`M_Venus_Clouds\` (skybox). +10 % saturation.

### 12. Export
Échelle 1.0, transformations appliquées. GLB \`export_yup = True\`. FBX \`axis_forward = '-Z'\`, \`axis_up = 'Y'\`, \`apply_scale_options = 'FBX_SCALE_ALL'\`. UV0 + UV1 lightmap. Colliders primitifs. \`Exterior_Backdrop\` exporté séparément. Vérifier dans Unity : 1 unité = 1 m, Y en haut.

### 13. Script
\`build_nef_venus.py\` + \`lib/\` (units, structure, catwalks, airlock, islands_z1…z6, props_v3, reflective, vents, exterior_venus, materials, colliders, uv, export, checks). Rejouable à l'identique.

### 14. Contrôles (PNG 1920 × 1080)
1. \`check-01-venus-baie.png\` — même cadrage que ref-07.
2. \`check-02-living-corner.png\` — coin vie et station à café.
3. \`check-03-glue-egg-scale.png\` — hauteur de glue, sphère 0,06 m près d'une tasse et de RF2.
4. \`check-04-sample-airlock.png\` — sas de collecte.
5. \`check-05-r12-robot nettoyeur magnétique.png\` — R-12 perché et robot nettoyeur magnétique.
6. \`check-06-section.png\` — 3 hauteurs.
7. \`check-07-top.png\` — îlots et perchoirs.

- [ ] 24 × 14 × 12 m, 6 travées, 3 hauteurs.
- [ ] **Vénus dehors, aucune Terre ; lumière chaude dorée.**
- [ ] Sas de collecte présent.
- [ ] R-12 à z ≈ 8,5 m avec le petit visible en silhouette.
- [ ] robot nettoyeur magnétique, station à café, flaques, nœuds électriques, plantes, serres, Pip présents et nommés.
- [ ] RF1–RF5 présentes.
- [ ] 24 perchoirs.
- [ ] Aucune marque réelle ; photos stylisées.
- [ ] ≤ 150 000 triangles ; ≤ 12 matériaux.
- [ ] Échelle et orientation correctes dans Unity.

### 15. Livrables
\`.blend\`, \`.glb\`, \`.fbx\` (+ décor extérieur séparé), script, 7 rendus, \`REPORT.md\` (triangles, matériaux, vérification zéro marque, écarts).
Ne modélise ni la glue adulte, ni les humains ; le petit n'apparaît que comme silhouette douce dans R-12.
