# La glue vénusienne squishy — recherche de fond et preuve empirique

*Station Invaders* (PICO Space Program) · cible Unity 6 URP, PICO OS 6 (Snapdragon XR2 Gen 2), 72–90 FPS · 21 décembre 2026

## 1. En bref

**Ce qu'on vise.** Une créature venue de l'atmosphère de Vénus : un petit **nuage gélatineux, un ectoplasme doux et translucide**, attachant dès la première seconde comme **Kirby**, et mou, vivant et « jiggly » comme **B.O.B.** (*Monsters vs. Aliens*). La palette est crème-pêche opalescente, avec un cœur or pâle/ambre vaporeux et un liseré rose-lavande/nacre selon la lumière. **Pas de vert slime, pas de reflet dur, pas d'effet Monsieur Patate.**

**La méthode retenue (hybride) :**
1. **Physique.** Une coque de particules en **XPBD** (contraintes de distance souples, plus une contrainte de **volume global** qui joue le rôle d'une pression), avec un **shape matching** (Müller 2005) qui ramène la forme pour produire le jiggle. Le tout tourne en **Burst + Jobs** sur 250–500 particules. Un **maillage visuel haute densité y est attaché** (skinning, ou embedding comme dans Ten Minute Physics n° 12).
2. **Vie interne.** Les yeux, le cœur lumineux et les bulles sont des **objets secondaires montés sur ressorts amortis**. Ils suivent le repère déformé du corps (centroïde + rotation et déformation du shape matching) **avec un retard d'inertie**, et leur décalage est borné.
3. **Rendu.** Un seul shader URP *forward*, transparent, **sans GrabPass, sans Opaque Texture et sans réfraction**. Il combine un diffus enveloppé (wrap lighting), une translucidité arrière façon GDC 2011, un Fresnel opalescent doux, un highlight large et faible, une épaisseur estimée et un bord vaporeux. Les yeux sont des **ellipsoïdes opaques placés dans la masse** et vus à travers la gelée laiteuse. La bouche et les joues sont des masques en champ de distance (méthode Slime Rancher) qui se déforment avec la membrane.

**Ce qui est prouvé** (banc d'essai exécuté sur la box, chiffres ci-dessous) : l'écrasement avec conservation du volume, le jiggle amorti, le retard interne mesuré, le gonflement, la compression dans un passage étroit et la lisibilité en gros plan. **Le solveur tient le budget CPU avec une marge énorme** : 0,10 ms par image à 500 sommets et 4 sous-pas, sur un seul cœur.

## 2. Sources vérifiées

Chaque lien ci-dessous a été ouvert et lu, sauf mention contraire.

### Le personnage de référence et les jeux

| Source | Ce qu'on en tire |
|---|---|
| **CGW, « Monsters of the Deep » (mars 2009)**, making-of de *Monsters vs. Aliens* — https://www.cgw.com/Publications/CGW/2009/Volume-32-Issue-3-Mar-2009-/Monsters-of-the-Deep.aspx | B.O.B. est décrit comme « un croisement entre un personnage et une simulation de fluide ». **Le truc : deux versions de B.O.B.**, une en patches (le rig animé, « une série d'anneaux avec un œil au milieu ») et une **surface implicite en metaballs** (« 30 metaballs plates le long d'une colonne »). « Tout le reste était une simulation qui apparaît au rendu. » **Leçon :** un rig simple et contrôlable, avec la mollesse ajoutée par-dessus. C'est notre architecture : squelette ou contrôleur + couche soft-body. |
| **Slime Rancher, « Slime Faces: Behind The Scenes »** (Ian McConville, Monomi Park) — https://store.steampowered.com/news/app/433340/view/4040248138380089715 | Les visages sont des **masques en champ de distance de 64×64 px** passés au *smoothstep* : ils restent nets même très près de la caméra. Les reflets des yeux sont **faux**, avec un décalage d'UV selon la vue. La bouche utilise un dégradé avec décalage de profondeur. **C'est la technique à prendre pour la bouche et les joues : nette en VR et peu coûteuse.** |
| **Rock Paper Shotgun, « State of the Art: The slimes of Slime Rancher »** (interview de Nick Popovich) — https://www.rockpapershotgun.com/slime-rancher-art | Les slimes ont été choisis parce qu'ils sont sans membres et très physiques : ils ont toujours l'air « corrects », même coincés à l'envers. Chaque silhouette doit réussir le « squint test » (rester reconnaissable les yeux plissés). |
| **Cowboy Programming, « Blob Physics »** (Mick West, Game Developer Magazine) — https://cowboyprogramming.com/page/9/ | **Gish et LocoRoco** utilisent un **système masse-ressort 2D** intégré en Verlet. C'est l'ancêtre direct de notre XPBD. |
| **Game Developer, interview Carrion** (Krzysztof Chomicki) — https://www.gamedeveloper.com/design/carrion-game-level-designer-krzysztof-chomicki-on-managing-amorphousness-gravity-and-screams | « 90 ou 95 % du monstre est basé sur la physique et généré procéduralement », avec quelques sprites seulement (bouches, yeux). L'amorphe pose des problèmes de contrôle, donc il faut garder un contrôleur autoritaire. |

*World of Goo, De Blob, Splatoon, A Boy and His Blob :* je n'ai trouvé aucun post-mortem technique sur leur rendu ou leur physique de blob. Seuls des articles généraux sont apparus, donc ce rapport ne s'appuie pas sur eux. Splatoon a un recréé open source en Unity par Mix and Jam (metaballs en Renderer Feature URP, https://github.com/mixandjam/Splatoon-Ink) : son existence est vérifiée, mais je n'ai pas lu le code.

### Physique

| Source | Ce qu'on en tire |
|---|---|
| **Müller et al., « Meshless Deformations Based on Shape Matching » (SIGGRAPH 2005)** — https://graphics.stanford.edu/courses/cs468-05-fall/Papers/p471-muller.pdf | La méthode est « stable en toutes circonstances » et ne souffre ni d'éléments inversés ni d'éléments mal formés. Elle est pensée pour les jeux, où la **contrôlabilité** compte. C'est la base de notre jiggle. |
| **Ten Minute Physics (Matthias Müller)** — https://matthias-research.github.io/pages/tenMinutePhysics/ | n° 09 : XPBD, « simple et incassable » ; n° 10 : soft bodies inconditionnellement stables ; **n° 12 : « 100x speedup » obtenu en attachant un maillage visuel détaillé à une simulation basse résolution**. C'est exactement notre découplage sim/visuel. |
| **Obi Physics, Performance Tips** — https://obi.virtualmethodstudio.com/manual/6.3/performancetips.html | Burst est indispensable (avec le Jobs Debugger et les safety checks coupés). Les **sous-pas sont le compromis qualité/coût principal** : on commence à 1 itération et 1 sous-pas, puis on monte. Ça confirme qu'un solveur générique lourd n'est pas nécessaire pour un seul personnage. |
| GitHub Unity : **Ideefixze/Softbodies** (« Softbodies, jiggly items and other slimy stuff in Unity ») https://github.com/Ideefixze/Softbodies · **andywiecko/PBD2D** (PBD Unity) https://github.com/andywiecko/PBD2D | Les dépôts existent et sont ceux qui sont décrits. Ce sont des exemples communautaires que je n'ai pas audités : à lire avant d'en réutiliser quoi que ce soit. |
| Reddit r/Unity3D : « Playing with slime physics in VR » https://www.reddit.com/r/Unity3D/comments/1ku0jc4/playing_with_slime_physics_in_vr/ · « Simple animation and procedural jelly slime in Ven VR Adventure » https://www.reddit.com/r/Unity3D/comments/fuvanj/simple_animation_and_procedural_jelly_slime_in/ | Les posts existent (titres vérifiés), mais leur contenu vidéo n'est pas lisible ici. Ils montrent que d'autres font des slimes procéduraux en VR autonome. |

### Rendu en VR autonome

| Source | Ce qu'on en tire |
|---|---|
| **Unity 6 Manual, « Optimize for untethered XR devices in URP »** — https://docs.unity3d.com/6000.6/Documentation/Manual/xr-untethered-device-optimization.html | Citation : « **Disable the Opaque Texture and Depth Texture properties** … Enabling those options causes extra texture copy operations, which requires extra GMEM loads. » Le manuel recommande aussi le MSAA 2x, le post-traitement *on-tile* et le rendu fovéal. **C'est la raison officielle de ne pas faire de réfraction GrabPass.** |
| **John Austin, « Fast Subsurface Scattering for the Unity URP »** (projet Quest) — https://johnaustin.io/articles/2020/fast-subsurface-scattering-for-the-unity-urp | « On ne peut pas se permettre de passes de post-traitement séparées sur le Quest. » Le SSS est fait en **wrap lighting dans un rendu forward** : c'est notre diffus enveloppé. |
| **Barré-Brisebois & Bouchard, GDC 2011, « Approximating Translucency for a Fast, Cheap and Convincing Subsurface Scattering Look »** — https://media.gdcvault.com/gdc2011/slides/Colin_BarreBrisebois_Programming_ApproximatingTranslucency.pdf | La translucidité arrière (V·-(L+N·δ))^p modulée par l'épaisseur. *Lien trouvé par recherche, je n'ai pas relu les slides ici.* |
| **Spécifications PICO 4 Ultra** — https://www.picoxr.com/global/products/pico4-ultra/specs | Snapdragon XR2 Gen 2, **résolution de rendu 1920 × 1920 × 2**, 90 Hz. |
| **Guide de performance PICO Unity XR SDK** — https://sdk.picovr.com/docs/UnityXRSDK/en/chapter_six.html | Il exige au moins **72 FPS** réels et indique les outils pour mesurer l'overdraw et les draw calls (Frame Debugger, heat map d'overdraw). |

## 3. Les 5 grandes méthodes comparées

| # | Méthode | Pour | Contre | PICO VR 90 FPS ? |
|---|---|---|---|---|
| 1 | **Shader de vertex seul** (wobble sinusoïdal ou « jiggle » piloté par la vitesse) | Presque gratuit, 1 draw call | Le blob ne s'écrase pas sur le sol, ne conserve pas son volume et ne passe pas dans les trous : il fait « goutte d'eau rigide qui tremble », exactement le reproche fait au candidat A | ✅ performance / ❌ squish |
| 2 | **Metaballs ou SDF en raymarching plein écran** (l'approche « surface implicite » de B.O.B. au cinéma) | Fusion et séparation magnifiques, pseudopodes naturels | Coût **par pixel × 2 yeux**, sans borne quand le blob remplit le champ de vision. Il faut une passe et un buffer de profondeur supplémentaires, ce qui revient à copier ce que la doc Unity déconseille. Les bords aliasés scintillent en VR. Au cinéma, ce coût est payé hors temps réel | ❌ (sauf petits effets locaux) |
| 3 | **Marching cubes ou isosurface sur GPU, reconstruite à chaque image** | Topologie libre | Compute + readback, maillage qui « bouillonne » d'une image à l'autre (popping), coût mémoire, normales instables de près | ⚠️ cher et instable |
| 4 | **Soft body générique lourd** (Obi Softbody, FEM tétraédrique, des milliers de particules et de collisions) | Physique riche, collisions partout | Surdimensionné pour un seul personnage : le coût vient des sous-pas et des collisions. Sur le forum Obi, un fil s'intitule « Softbody lags SEVERELY but only during collision » | ⚠️ possible, mais pas nécessaire |
| 5 | **✅ Hybride : coque XPBD + volume + shape matching (Burst) → maillage visuel attaché + objets internes en retard d'inertie + faux SSS forward** | Vrai squish (volume conservé), jiggle stable, contrôlable par l'animation, yeux dans la masse, **1 shader sans copie d'écran** | Pas de séparation topologique (B.O.B. qui perd un morceau) : on la simule par un « pseudopode » rigué ou par des objets séparés qui se rattachent | ✅ **recommandé** |

**Pourquoi les candidats A, B et C ratent la cible**, vu sous cet angle : A est la méthode 1 (forme rigide plus shape keys), donc rien ne bouge en physique. B colle les yeux et les sourcils *sur* la surface avec des reflets forts, d'où l'effet Monsieur Patate. C mise sur un rendu réfractif et spéculaire dur, qui est exactement l'Opaque Texture, coûteuse et agressive de près.

## 4. Architecture exacte recommandée (Unity 6 URP + Blender)

### Blender (asset)
- **`Char_Glue_Visual`** : maillage visuel de 3 000 à 6 000 triangles en forme de goutte aplatie (base plus large que le sommet, pas de sphère). Une seule UV. Pas de shape keys de visage.
- **`Char_Glue_SimCage`** : coque basse résolution de **250 à 500 sommets** (icosphère ou Fibonacci) qui englobe le visuel. Elle est exportée à part et sert de source aux particules.
- **Les yeux** : 2 ellipsoïdes séparés (semi-axes ≈ 0,11 R × 0,19 R × 0,08 R, style Kirby : ovales verticaux sombres, dégradé bleu en bas, 2 reflets). Ils sont placés à **≈ 0,7 R** du centre vers l'avant, donc **sous** la membrane.
- **Le cœur** : un nuage interne (ellipsoïde doux ou volume émissif) et **6 à 10 bulles** (petites sphères, rendu en liseré seulement).
- **Une texture de visage en champ de distance 64×64** (bouche et joues roses), à la manière de Slime Rancher.

### Unity : un composant de simulation (`GlueBody`, Burst + Jobs)
- Particules de la coque. Par sous-pas (**4 sous-pas à 90 Hz** en départ) :
  1. prédiction de position (gravité, propulsion du contrôleur sur les particules du bas) ;
  2. contraintes de distance XPBD (compliance de l'ordre de 1e-5) ;
  3. **contrainte de volume global**, dont la cible sert au **gonflement de la vessie de flottaison** (×1,5) ;
  4. **shape matching** (k ≈ 0,008 par sous-pas, rotation par itération polaire, sans SVD) ;
  5. un léger rappel vertical (k ≈ 0,0025) pour que la créature ne roule pas ;
  6. collisions contre les primitives du niveau (sol, poutres, sas), avec friction.
- Sorties par image : les positions des particules, **le centroïde c**, la **rotation R** et la **déformation linéaire M** (normalisée à det = 1).
- **Maillage visuel** : skinning de chaque sommet visuel sur les 3 particules les plus proches de la cage (poids calculés une fois). On peut aussi lisser à la Taubin (3 passes), comme dans la démo.
- **Objets internes** : ressort amorti vers `c + M·pos_local`, avec une **anticipation partielle de l'accélération** (20 % pour les yeux, 16 % pour le cœur, 14 % pour les bulles) et un **décalage borné** (yeux 0,13 R, cœur 0,26 R, bulles 0,23 R) pour qu'ils restent dedans. Les raideurs de la démo sont 90 pour les yeux, 60 pour le cœur et 14 à 26 pour les bulles.
- Regard : les reflets des yeux se décalent selon la vitesse et la direction de la caméra (faux reflets en UV, sans coût d'éclairage).

### Unity : le shader `Glue_Ectoplasm` (URP forward, transparent, un seul passage)
- **Désactivés** : Opaque Texture, Depth Texture, GrabPass et réfraction (doc Unity XR).
- Couleur = `inscatter · α + fond · (1 − α) + Fresnel opalescent · 0,3 + highlight doux`, où :
  - **épaisseur** ≈ `2 · r_local · (N·V)`. Variante plus jolie, testée dans la démo : profondeur des faces arrière du blob seul, ce qui ajoute un petit pré-passage limité à ses pixels ;
  - **α** = `1 − exp(−σ · épaisseur)` avec σ chaud (R 2,4 / G 3,3 / B 4,4 par mètre en unités démo) pour un rendu laiteux, multiplié par `smoothstep(0, 0,22, N·V)` pour un **bord vaporeux** ;
  - **inscatter** = crème-pêche (1,00 / 0,86 / 0,74) × (0,42 + 0,55 × wrap(N·L)) + translucidité arrière (V·-(L+0,45N))³ + **lueur du cœur** or pâle (1,00 / 0,80 / 0,45), modulée par un bruit lent pour l'effet « nuage » ;
  - **Fresnel** (1 − N·V)³ teinté lavande-nacre (0,80 / 0,72 / 1,00), donc pas de miroir ;
  - **un seul highlight** Blinn large et faible (exposant 24 × 0,16).
- Yeux : shader opaque simple, teinté par la gelée qui est devant eux (alpha de la membrane). Bulles : shader additif, liseré plus petit reflet, avec instancing.
- **Draw calls** : membrane 1, yeux 1, bulles 1 (instanciées), cœur 1 (ou intégré à la membrane), soit **3 ou 4 au total**, une seule fois pour les deux yeux en Single-Pass Instanced.
- **Miroirs RF1–RF5** : on garde le même matériau. Si le reflet passe par une caméra de reflet, on fait une version LOD (maillage visuel réduit, sans bulles) pour ne pas doubler le coût. Le Fresnel doux et l'absence de spéculaire dur évitent les scintillements gênants en VR.

### À transformer en tâches
1. Blender : la cage de simulation, le maillage visuel « goutte aplatie », les yeux Kirby en ellipsoïdes, le cœur, les bulles et la texture SDF du visage.
2. Unity : le solveur `GlueBody` en Burst (porter `sim_fast.py`), avec tests de conservation du volume.
3. Unity : le skinning cage → visuel et les objets internes à ressorts.
4. Unity : le shader `Glue_Ectoplasm` (Shader Graph ou HLSL) avec les paramètres ci-dessus.
5. Contrôleur : propulsion, freinage, vessie de flottaison, passage dans les fentes.
6. The Sword : profilage sur l'appareil PICO (temps CPU de `GlueBody` et temps GPU du blob en plein champ).

## 5. Résultats empiriques mesurés

Fichiers dans `/workspace/pico-docs/blob-research/` : `sim.py` (solveur de référence), `sim_fast.py` (solveur optimisé), `sim_run.py` (scénario), `render.py` et `render_frames.py` (rendu), `metrics.json`, `bench.json`, `bench_fast.json`, `equivalence.json`, `coverage.json`.

### Comportement physique (scénario de démo : 3 000 sommets, 480 Hz, 16 sous-pas par image de 30 FPS)

| Pilier | Mesure | Ce que la démo montre |
|---|---|---|
| Écrasement à l'impact | **hauteur 78 %, largeur 113 %** du repos | 0–1 s : il tombe et s'aplatit sur le sol |
| Conservation du volume | **écart max ±0,6 %** hors gonflement | il s'aplatit sans « perdre de matière » |
| Rebond et jiggle | étirement jusqu'à **113 %** de la hauteur, puis ondes amorties en ≈ 2 s | 1–3 s |
| Retard interne en glisse et au freinage | **cœur jusqu'à 21 % R, yeux jusqu'à 13 % R** (maximum sur toute la démo : cœur 26 % R, plafonné par la borne) | 3–5,4 s : les yeux et le cœur partent en avant au freinage puis reviennent |
| Vessie de flottaison | volume **×1,54**, la créature décolle puis redescend en douceur | 5,4–7,5 s |
| Passage étroit | **hauteur 59 %, largeur 114 %** sous la poutre | 7,5–10 s : il s'écrase sous la poutre, ressort et se reforme |
| Gros plan VR | les yeux restent nets *à travers* la gelée, aucun miroir agressant | panneau 6 de la planche |

### Coût CPU (mesuré, 1 cœur, Xeon de la box, Numba en JIT, 7 à 9 répétitions, médiane)

| Sommets | Triangles | Référence (`sim.py`) ms/sous-pas | **Optimisé (`sim_fast.py`) ms/sous-pas** | Optimisé, 4 sous-pas/image | % du budget de 11,1 ms (90 Hz) |
|---|---|---|---|---|---|
| 250 | 496 | 0,505 | **0,013** | 0,054 ms | 0,5 % |
| 500 | 996 | 1,007 | **0,026** | 0,103 ms | 0,9 % |
| 1 500 | 2 996 | 3,010 | **0,079** | 0,315 ms | 2,8 % |
| 3 000 | 5 996 | 6,001 | **0,159** | 0,637 ms | 5,7 % |

- **Équivalence vérifiée** : sur 2 s de chute avec rebond, les deux solveurs donnent les mêmes positions (écart max 1e-11 % de R, à 500 comme à 3 000 sommets). Le gain d'environ **×38** vient seulement de l'implémentation : arithmétique en ligne sans allocations et itération polaire au lieu d'une SVD. C'est le style de code à porter en Burst.
- **Mémoire de simulation** : de 23 Ko (250 sommets) à 281 Ko (3 000 sommets).
- **Prudence** : ces chiffres viennent d'un cœur x86 de serveur. Un cœur de XR2 Gen 2 sera plus lent, d'un facteur que je n'ai pas mesuré. Même avec une marge de ×5 par prudence (hypothèse), **500 sommets × 4 sous-pas restent sous 0,6 ms**. La mesure réelle sur l'appareil est à faire (tâche 6).

### Coût GPU (analyse, pas une mesure sur l'appareil)
- Rendu PICO 4 Ultra : 1920 × 1920 × 2 = **7,37 Mpx par image**.
- **Couverture d'écran du blob**, mesurée par rastérisation avec un champ de vision de 96° : **0,8 %** à distance de jeu, **4,7 %** en gros plan (≈ 1 R du visage) et **22 %** quand le visage colle à la caméra.
- **Faux SSS forward** : le coût n'existe que sur les pixels du blob, soit de 0,06 à 1,6 Mpx par image, avec une seule couche transparente (faces arrière masquées).
- **Réfraction GrabPass / Opaque Texture** : une **copie de toute la cible (7,37 Mpx) à chaque image, même quand le blob occupe 0,8 % de l'écran**, plus les chargements GMEM que la doc Unity signale. C'est le pire rapport coût/bénéfice possible en VR autonome.
- **Raymarching plein écran** : il faut lancer les rayons sur au moins la zone englobante, de 0,8 à 22 % de l'écran, multipliés par 30 à 64 pas de marche. C'est environ 30 à 64 fois le coût par pixel du faux SSS, plus une passe de profondeur.
- Budget de draw calls : 3 ou 4 pour toute la créature.

## 6. Comment la démo prouve chaque pilier

- **`demo-blob-bob.mp4`** (10 s, 30 FPS, 1280×720, H.264 `yuv420p`, 300 images) : chute et écrasement, rebond, glisse et freinage, gonflement puis compression sous une poutre. Tout est simulé, rien n'est animé à la main.
- **`planche-empirique.png`** (2796×2018) : 6 images clés légendées avec leurs mesures (écrasement, rebond, retard interne, gonflement, passage étroit, gros plan sur les yeux dans la gelée) et une **courbe temporelle** de la hauteur, du volume et du retard des yeux et du cœur. C'est la preuve chiffrée de ce qu'on voit.
- **Esthétique** : membrane crème-pêche laiteuse, cœur or pâle nuageux, liseré nacre-lavande, joues roses et petit sourire en masque sur la membrane, grands yeux ovales sous la surface, fond doux de crépuscule vénusien. Il n'y a aucun vert et aucun reflet de miroir.

## 7. Limites connues et prochaines étapes
- La démo est un rastériseur CPU (Numba) écrit pour l'occasion, faute de Blender ou Unity sur la box. Il reproduit la logique du shader forward. Le rendu final Unity se validera dans l'éditeur, puis sur l'émulateur PICO.
- L'épaisseur de la démo est mesurée par les faces arrière. La variante `N·V`, sans passe, est à comparer visuellement dans Unity.
- Les bornes du retard interne apparaissent comme de petits plateaux sur la courbe : c'est volontaire, elles gardent les yeux dans la masse.
- Pas de séparation topologique façon B.O.B. (perdre la tête, faire sortir des bras) : à faire, si Steve le veut, avec des pseudopodes rigués qui se fondent dans la membrane.
