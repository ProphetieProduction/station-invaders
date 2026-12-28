# Station Invaders · Meridian au-dessus de Vénus

T-000804 · v3 · 21 décembre 2026 · Pour examen par Arthur

[Ouvrir la nef dans Blender](StationInvaders_NefTerminus_Venus.blend) · [Vue d’ensemble](checks/check-01-venus-baie.png) · [Plan des prises](checks/check-07-top.png) · [Vue à 6 cm](checks/check-03-glue-egg-scale.png)

La scène reprend la [conception v3](../Docs/station-invaders-level-design.md) et le [cahier Blender](../Docs/station-invaders-astra-blender-prompt.md). L’implantation au-dessus de Vénus est propre à cette production. Aucun changement au livre de l’univers.

## Reprise pour Arthur

**[05 · R-12 et nettoyeur](checks/check-05-r12-cleanerbot.png)** réunit deux vues du même caisson. À gauche, le petit apparaît à l’échelle du robot. À droite, la caméra est à 9,7 cm devant la face extérieure de la vitre de 12 mm. Le [gros plan complet](checks/check-10-r12-window.png) montre un corps arrondi à contre-jour, deux bourgeons, un bras levé, un bras pendant et trois lobes. La silhouette mesure **29,97 mm de haut**, 34,54 mm bras compris et 17,55 mm de profondeur. Elle reste sans visage. Le maillage fermé `Prop_R12_Silhouette` est enfant de `Prop_R12_Tank`, avec son propre pivot pour la libération. Le dégradé menthe du diffuseur et le bord plus clair du petit utilisent `M_Beacon`.

**[02 · Coin vie](checks/check-02-living-corner.png)** montre Pip en suspension au-dessus du socle. Le [gros plan de la niche](checks/check-11-pip-guardian.png) permet d’examiner la coque dorée de **30 cm de diamètre**, le halo, la caméra et le visage au repos. Le pivot de `Char_Pip_Guardian` reste au centre de l’orbe en (−8,820, −5,873, 1,972) m. Le générateur reprend la géométrie visible du [Guardian T-000810](../Assets/Models/Characters/Pip/Pip.md) dans une pose fixe, sans noyau masqué, armature ni pistes d’animation. La niche reste solidaire du mur. Pour utiliser le modèle animé, remplacer la version fixe et tenir compte des 24 cm entre la racine d’origine et le centre de sa coque.

La coque, l’anneau lumineux et le reflet doré au fond de la niche partagent la [texture d’émission](textures/Beacon.png) des instruments. Les vues 02 et 11 ajoutent une diffusion optique légère au rendu. Pour retrouver l’éclat dans Unity, vérifier l’émission de `M_Beacon` (texture en sRGB, multiplicateur linéaire 5) et le mode transparent de `M_Glass_Dark` (alpha 0,064), surtout après import FBX. La diffusion du compositeur Blender reste propre aux images de contrôle.

## Fichiers pour Unity

| Ensemble | GLB | FBX | Emploi |
|---|---|---|---|
| Nef | [NefTerminus](export/NefTerminus.glb) | [NefTerminus](export/NefTerminus.fbx) | Coque, passerelles, îlots, sas, objets, RF1–RF5 et repères |
| Extérieur | [Exterior_Backdrop](export/Exterior_Backdrop.glb) | [Exterior_Backdrop](export/Exterior_Backdrop.fbx) | Nuages sur sphère inversée, quai, deux bras et véhicule |
| Collisions | [Colliders](export/Colliders.glb) | [Colliders](export/Colliders.fbx) | Boîtes orientées COL_ séparées de la géométrie visible |

Choisir un seul format par ensemble. Utiliser l’importeur FBX de l’éditeur ou un importeur glTF 2.0 compatible avec les matériaux métalliques, la transparence et l’émission. Aligner les trois racines à l’origine sans rotation supplémentaire, échelle 1. Le sol est centré en (0, 0, 0). Dans Blender, +X suit les travées, +Y vise la baie, +Z monte. GLB utilise Y haut et transforme (x, y, z) en (x, z, −y) avant la conversion de convention de l’importeur. FBX utilise −Z avant, Y haut, FBX_SCALE_ALL. Contrôler 4 m entre nervures et 8,5 m de hauteur pour H05.

* Les boîtes de collision ont leur pivot au centre. Sur chaque enfant COL_, créer un BoxCollider aux dimensions du maillage local et désactiver le MeshRenderer. Rattacher les boîtes mobiles à leur objet en conservant leur transformation monde. Le champ `target` indique le propriétaire lorsqu’il est défini. Les boîtes sont des approximations pour l’intégration. Les prises et les appuis fins demandent les tests de contact du jeu.
* Conserver UV0 pour les finitions et UV1 pour les cartes de lumière. Les îlots UV1 sont projetés par face avec marge et rangement par hauteur. Lancer le calcul de lumière de la scène Unity après affectation statique. Réutiliser les matériaux de même nom entre ensembles. Activer le double côté pour les lames de feuillage et contrôler l’alpha du verre, l’émission des écrans et le champ de vision de la sphère. Désactiver les ombres de la sphère. Rayon de 145 m, plan lointain conseillé de 200 m ou plus.
* Le fichier de travail conserve les instances liées des racks, les caméras, une directionnelle chaude et deux sources ponctuelles. Les exports regroupent les éléments fixes par collection. Les commandes, le verrou, le caisson, la capsule et le couvercle gardent leurs pivots. Le couvercle S-07 est entrouvert. RF3 est à rattacher à ce couvercle pour l’animer. Le robot est posé près de R-12 pour le contrôle. Les deux poses sol et mur sont dans Refs_Scale.
* RF1 est le moniteur noir, RF2 le gobelet inox, RF3 le vitrage S-07, RF4 le miroir et RF5 la baie. Les reflets du rendu Cycles et les matériaux ne programment pas le gag VR. Prévoir les reflets localisés, les interactions et le comportement de Pip dans le jeu.

## Mesures finales

| Lot | Triangles | Plafond |
|---|---:|---:|
| Structure, sas, travées et passerelles | 42 368 | 45 000 |
| Objets fixes | 49 094 | 55 000 |
| Objets interactifs | 17 298 | 22 000 |
| Surfaces RF | 768 | 2 000 |
| Gaines et conduites | 4 584 | 10 000 |
| Quai, bras, vaisseau et ciel | 7 804 | 10 000 |
| **Total visible** | **121 916** | **150 000** |

Le fichier utilise **12 matériaux**. Les deux GLB visibles contiennent 109 + 6 = **115 primitives**. Les 307 boîtes de collision représentent 3 684 triangles auxiliaires dans un fichier distinct. Ne pas les dessiner. Les 115 primitives donnent un ordre de grandeur pour une passe. Le nombre réel d’appels de dessin, notamment en stéréo et avec les ombres, reste à mesurer dans le moteur.

**Essais réalisés.** Construction sans interface avec Blender 5.2.1 LTS installé sur Prophete. Cycles a signalé l’absence du module HIP facultatif lors de la détection des périphériques. Réouverture du .blend, vérification des plans intérieurs, des textures embarquées et des dimensions des onze PNG. Réimport séparé des trois GLB et trois FBX dans des scènes Blender vierges, avec contrôle du nombre de triangles, des deux canaux UV, des pivots et dimensions des objets nommés, des 24 positions H et des boîtes. Vérification supplémentaire des coordonnées Y haut, de l’alpha et de la texture d’émission directement dans le GLB.

Dans les trois formats, le test vise le petit depuis la caméra extérieure. Le rayon traverse les deux faces du verre et le petit avant de toucher le diffuseur. Des rayons décalés vérifient les deux bras et les espaces libres opposés. Le test de Pip mesure séparément la coque lumineuse et le halo. Le contrôle du maillage du petit a aussi vérifié l’orientation des faces, l’absence de trou et d’intersection entre faces disjointes, ainsi que l’aire non nulle des triangles dans les deux canaux UV.

Après réimport de la nef seule en GLB puis en FBX, les deux gros plans ont été rendus à nouveau dans Blender avec les caméras et lumières du fichier de travail, sans retoucher les matériaux. Dans les deux cas, le petit reste lisible à travers la vitre et Pip garde sa coque dorée et son halo. L’émission mesurée vaut 5 et l’alpha du verre vaut 0,064.

**Limites.** Blender 4.x n’est pas installé. Le compositeur des vues de contrôle utilise l’API de Blender 5.2. Unity 6 (6000.3.31f1) a interrompu l’essai en mode batch avant l’import, faute de licence valide (code 198). Aucun essai en casque ou sur émulateur PICO. L’échelle et le rendu dans Unity, la cuisson des lumières, la configuration des colliders et des reflets, ainsi que les performances en situation restent à vérifier à l’intégration. La validation artistique revient à Arthur.

## Contrôles visuels

| Image PNG 1920 × 1080 | Point à examiner |
|---|---|
| [01 · Baie](checks/check-01-venus-baie.png) | Cadrage inspiré de la référence 07, circulation verticale et lumière chaude |
| [02 · Coin vie](checks/check-02-living-corner.png) | Café, Pip, bocal, harnais, livre, photo de silhouettes abstraites |
| [03 · Taille œuf](checks/check-03-glue-egg-scale.png) | Caméra 6 cm au-dessus du plan à 0,88 m, sphère de diamètre 6 cm, tasse de 12 cm et RF2 |
| [04 · Collecte](checks/check-04-sample-airlock.png) | Bras, capsule, rails, rebord H21 et S-07 |
| [05 · R-12](checks/check-05-r12-cleanerbot.png) | Caisson, voyant, contacts, nettoyeur de 45 × 15 cm et détail du petit à travers la vitre |
| [06 · Coupe](checks/check-06-section.png) | Baie et voûte avant retirées pour lire les niveaux 0, 4, 8 m |
| [07 · Plan](checks/check-07-top.png) | Projection des 24 repères, passerelles et bagages hauts masqués |
| [08 · Côté serre](checks/check-08-upper-garden.png) | Serre verticale, racks, contact électrique, suitports |
| [09 · Quai](checks/check-09-cloud-deck.png) | Nuages, bras et appareil amarré |
| [10 · Hublot](checks/check-10-r12-window.png) | Vue extérieure du petit à contre-jour, sans déplacement de la vitre |
| [11 · Guardian](checks/check-11-pip-guardian.png) | Pip et son halo dans la niche de recharge |

Les plaques utilisent les noms de la fiction et des codes de module. Le surnom technique du robot reste dans la hiérarchie. Aucune marque réelle apposée, aucune personne identifiable, aucun humain ni modèle de glue adulte. La sphère unie de contrôle, les gabarits de 1,75 m et de 3 cm ainsi que les étiquettes de plan sont exclus de l’export.

## Parcours et arbitrages à examiner

Les 24 × 14 × 12 m désignent l’espace nominal entre les plans intérieurs. Les nervures aux abscisses −12, −8, −4, 0, 4, 8 et 12 m, les joints, les épaisseurs, le sas extérieur et le fond de scène étendent la boîte englobante. La baie mesure 18 × 7 m en projection de face. Le plancher plat et la partie plate du plafond font 8 m de large. Les coursives ont une largeur de 1,40 m avec lisse haute à 1 m. La coursive haute s’interrompt devant la baie pour dégager la vue.

**Conflits de cotes.** À 1 m de haut le pan bas théorique arrive à y = −5 m. H08 est à −5,50 m et H22 est à −5,60 m. Les postes et racks ont aussi besoin de place. Le côté −Y reçoit des niches techniques sur T1–T5 avec tablette à 0,60 m. L’autre côté conserve le pan bas. Les positions H01–H24 sont reprises telles quelles. Parmi elles, 22 n’ont aucun autre H à moins d’un mètre. Deux prises auxiliaires Grip_Hxx sont placées sur des surfaces proches de chaque H, chacune à moins de 1 m, dans Sticky_Surfaces. Cette lecture de la règle maintient les 24 repères demandés.

**Essais de géométrie.** Le générateur vérifie des lignes brisées avec une sphère de rayon 30 mm, échantillonnée tous les 10 mm au maximum. Il compare les boîtes puis les triangles réels avec un arbre de proximité. Chaque H fait aussi l’objet d’un test de support, de dégagement et de liaison vers ses deux prises. Les accroches au plafond H06 et H18 sont abordées par-dessous.

| Essai | Distance | Plus grand segment | Observation |
|---|---:|---:|---|
| Sas H21 → S-07 → instrument H02 → H04 → H05 | 14,59 m | 5,99 m | Contournement du rebord de la poutrelle par l’avant |
| Sas → S-07 → refuge H23 → lecture H07 → H04 → H05 | 22,99 m | 6,18 m | Détour par la serre et remontée devant le siège |
| Rattrapage après décalage de 48 cm près de H04 | 1,92 m | 0,96 m | Retour au rebord puis à H05 |
| H05 → caméra extérieure de R-12 | 0,77 m | 0,53 m | Monter en s’écartant du verrou pour voir le petit |
| H22 → devant la niche de Pip | 0,90 m | 0,66 m | Contourner le bec par l’avant, puis remonter vers l’orbe |
| Ligne libre depuis l’approche du refuge vers le centre | 9,89 m | 9,89 m | Corridor de grand lancer, sans garantie de réception |
| Sous la grille de service T6 | 32 mm de vide | — | Ø 60 mm bloqué, Ø 26 mm libre sur le trajet d’essai |

**Hypothèses de temps.** Un équipier immobile donne un rayon de 3 m, chaque bocal 1 m, chaque serre 2,5 m. Sur la voie labo, placer l’équipier en (−8,4, −1, 2) puis en (−8,7, −5, 1,5) donne respectivement 17,30 et 29,20 s d’exposition continue maximale à vitesse constante de 0,3 m/s. À 1,5 m/s le même calcul donne 3,46 et 5,84 s. Sur le détour par H23, la fin du parcours reste exposée pendant 33,65 s à 0,3 m/s et 6,73 s à 1,5 m/s. Le repère de malaise est de 20 s. Vérifier en jeu si le joueur doit provoquer un déplacement de l’équipier ou enchaîner un lancer. Ces trajets supposent des changements de direction en vol. Ils ne simulent ni inertie, ni routines, ni temps de décision, ni ouverture de R-12.

## Reproduction locale

Depuis le dossier Station-Invaders, avec PowerShell et l’installation disponible sur Prophete.

```powershell
$blender = 'C:\Program Files\Blender Foundation\Blender 5.2\blender.exe'
& $blender -b --factory-startup --python-exit-code 1 -P Blender/build_nef_venus.py
& $blender -b --factory-startup --python-exit-code 1 -P Blender/verify_delivery.py
```

Ajouter `-- draft 2 5 10 11` au générateur pour les quatre aperçus de la reprise, `-- 2 5 10 11` pour les mêmes vues en pleine définition avec les modèles ou `-- export` pour reconstruire les seuls modèles. Le script réinitialise la scène dans le processus Blender. Les textures de finition sont calculées à graine fixe et empaquetées. Le .blend livré est autonome.

La reconstruction lit [Pip_Guardian.blend](../Assets/Models/Characters/Pip/Pip_Guardian.blend) et les textures `T_Pip_Shell_Emission.png` et `T_Pip_Face_Emission.png` dans le sous-dossier `textures` du [modèle T-000810](../Assets/Models/Characters/Pip/). Ces sources restent intactes. Conserver également [la source des nuages](textures/Venus.png) avec les scripts. Le PNG source de la sphère inversée mesure 1 774 × 887 pixels. Son empreinte SHA-256 est `15e9cf8271dd1c0870eefff661955c1c2ef3a1a9431d0ed2add7287572b253a8`.

<details>
<summary>Texture Vénus · outil intégré ImageGen · prompt original</summary>

Create a panoramic 2:1, 2048 x 1024 environment texture plate for a VR game. Only a magnificent dense ocean of Venusian clouds seen from high in the atmosphere, as though soaring above golden cloud tops. Frame filled completely with dramatically sculpted boiling cottony cumulus ridges, luminous buttery cream highlights, rich apricot amber and copper shadows, endless atmospheric perspective to the distance at upper quarter fading into luminous gold horizontal streaks of swirling high clouds. A great subtle curving spiral in the cloud banks, strong relief, sunlight grazing from upper left. Fine detailed cinematic realism, warm and inviting. Keep forms varied at all scales, pockets of deep copper contrast, white hot soft backlit edges. No visible sun disk, no surface, no blue, no black sky, no stars, no spacecraft, no structures, no characters, no window, no words or text. Seamless horizontally.

</details>
