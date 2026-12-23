# SFX et ambiance — Station Invaders, nef Terminus au-dessus de Vénus

*Station Invaders · proposition de sons, à vérifier puis à juger. Rien ici n'est approuvé tant que Steve ne l'a pas choisi.*

Effets sonores de la glue et ambiance de la station, livrés dans `Unity/Assets/Audio/` du projet Unity. Une partie de ces sons (ambiance de la nef, sursaut miroir, résonance de R-12, bourdonnement du nettoyeur) est utilisée dans la scène `VerticalSlice` ; les autres ne sont pas encore branchés.

## Origine

Tous les sons sont **originaux, produits pour ce projet par synthèse procédurale** : oscillateurs, bruit filtré, résonances de bulles, enveloppes et une réverbération synthétique courte (convolution par un bruit décroissant). **Aucun échantillon, enregistrement, musique ou son tiers** n'est utilisé. Aucune voix.

Le script `build_sfx_procedural.py` (à côté de ce fichier) régénère tous les fichiers à l'identique : il n'utilise que Python 3 et numpy, avec des graines fixes. Sur Prophète, le Python livré avec Blender 5.2 convient :

```
& "C:\Program Files\Blender Foundation\Blender 5.2\5.2\python\bin\python.exe" build_sfx_procedural.py .
```

Format commun : WAV PCM 16 bits, 48 000 Hz. SFX en mono (sources ponctuelles à spatialiser dans le moteur) ; ambiance en stéréo.

Direction suivie (level design v3, BRIEF, prompt Blender, refs 01 à 07) : échelle de la glue (6 cm), matière translucide et humide (ref-04, ref-06), ambiance chaude et immense de la nef face aux nuages de Vénus (ref-07), ton comique et tendre, jamais violent. Le robot est nommé « robot nettoyeur magnétique » ; aucune marque tierce n'apparaît dans les fichiers ni dans ce document.

## Effets sonores — `SFX/`

| Fichier | Durée | Type | Usage | Origine |
|---|---|---|---|---|
| `SFX_Glue_Deplacement_Ventouse_Loop.wav` | 2,40 s | boucle | Déplacement ventouse de la glue au contact (croisière ≈ 0,15 m/s) : six pas, chacun une pose molle « plop » puis un décollement aspiré « schlick ». À jouer tant que la glue rampe, hauteur liée à la vitesse. | Synthèse procédurale originale |
| `SFX_Glue_Vessie_Gonflement.wav` | 1,50 s | one-shot | Gonflement de la vessie de flottaison : aspiration d'air dont la bande monte, membrane qui s'étire. Montée lente ≤ 0,3 m/s. | Synthèse procédurale originale |
| `SFX_Glue_Vessie_Degonflement.wav` | 1,20 s | one-shot | Dégonflement de la vessie : souffle qui descend et petit pétillement de membrane en fin de course. | Synthèse procédurale originale |
| `SFX_Glue_Propulsion.wav` | 0,70 s | one-shot | Propulsion : compression élastique puis détente « boing » molle et souffle de poussée, au départ d'un lancer de perchoir en perchoir. | Synthèse procédurale originale |
| `SFX_Glue_Lancer_Volee.wav` | 2,90 s | one-shot | Lancer en volée : souffle d'air qui passe, avec une légère ondulation gélatineuse et une petite queue de nef. Pour les lancers dynamiques (petit bond à grand lancer). | Synthèse procédurale originale |
| `SFX_Glue_Collage.wav` | 1,51 s | one-shot | Collage à l'arrivée sur une surface ou un perchoir : « splatch » mou, choc grave doux, puis succion qui accroche. | Synthèse procédurale originale |
| `SFX_Glue_Cafe_Absorption.wav` | 1,40 s | one-shot | Absorption de café (tasse, goutte en apesanteur, réservoir) : aspiration humide, gorgées et petites bulles. | Synthèse procédurale originale |
| `SFX_Glue_Cafe_Splash.wav` | 2,22 s | one-shot | Splash de café et flaque laissée derrière la glue : éclaboussure liquide puis gouttes. | Synthèse procédurale originale |
| `SFX_Glue_Arc_Electrique.wav` | 0,80 s | one-shot | Arc électrique : crépitements secs quand la glue sert de pont ou de court-circuit (robot nettoyeur, porte, verrou de R-12). | Synthèse procédurale originale |
| `SFX_Glue_Charge_Electrique.wav` | 1,80 s | one-shot | Charge électrique absorbée sur un nœud (`Prop_ElecNode`) : bourdonnement qui monte, grésillement, petit tintement de charge pleine à la fin. | Synthèse procédurale originale |
| `SFX_RobotNettoyeur_Bourdonnement_Loop.wav` | 4,00 s | boucle | Bourdonnement du robot nettoyeur magnétique en patrouille : moteur, sifflement, brosses, roulement. | Synthèse procédurale originale |
| `SFX_RobotNettoyeur_Aspiration_Loop.wav` | 3,00 s | boucle | Aspiration du robot nettoyeur quand il fonce sur une flaque ou attire la glue : souffle continu pulsé. | Synthèse procédurale originale |
| `SFX_Glue_Sursaut_Miroir.wav` | 1,86 s | one-shot | Sursaut comique de la glue devant son reflet (gag des reflets, RF2, RF4) : bond gélatineux, tremblement, petite retombée molle. Sans voix. | Synthèse procédurale originale |
| `SFX_R12_Resonance_Douce.wav` | 3,60 s | one-shot | Résonance douce du caisson R-12 : trois notes cristallines (mi, si, sol) et le corps grave du caisson, comme l'appel tendre du petit enfermé. À placer en 3D sur `Prop_R12_Tank`. | Synthèse procédurale originale |

## Ambiance — `Ambience/`

| Fichier | Durée | Type | Usage | Origine |
|---|---|---|---|---|
| `AMB_Nef_Terminus_Venus_Loop.wav` | 60,00 s | boucle stéréo | Ambiance de la nef Terminus en orbite au-dessus de Vénus : ventilation large et grave lentement modulée, grondement de coque, nappes lointaines des racks Bromo, cliquetis métalliques lointains, bips doux et lointains d'instruments Halden, deux grincements graves de structure. Fond continu commun aux trois quarts de bord ; les sons de changement de quart ne font pas partie de cette tâche. | Synthèse procédurale originale |

## Contrôles effectués

Mesures faites sur les fichiers livrés (lecture du PCM) :

- Les 15 fichiers se lisent comme WAV PCM 16 bits, 48 000 Hz (14 mono, ambiance stéréo).
- Aucun échantillon saturé. Crêtes : −3,0 dBFS pour les one-shots (−4,0 dBFS pour R-12), −2,0 dBFS au plus pour les boucles ; ambiance à −8,5 dBFS de crête et −23 dBFS RMS.
- One-shots : premier et dernier échantillon à zéro (fondus de début et de fin), donc pas de clic au déclenchement.
- Boucles : construites pour être périodiques (fréquences calées sur la durée de boucle, bruit périodique, événements dont la queue est repliée sur le début). Au raccord fin → début, le saut d'échantillon reste inférieur aux plus grands sauts ordinaires du même fichier, et la forme d'onde comme le spectrogramme ne montrent pas de rupture. Ambiance : niveau stable sur toute la minute (fenêtres de 100 ms entre −25,6 et −20,7 dBFS RMS).
- La boucle de déplacement ventouse comporte de courts silences entre les pas : ce sont les intervalles du rythme de reptation, pas des coupures.

L'écoute humaine reste à faire par Steve : les contrôles ci-dessus sont des mesures, pas une écoute.
