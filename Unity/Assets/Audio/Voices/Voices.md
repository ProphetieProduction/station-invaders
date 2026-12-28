# Voices — Station Invaders

Pack vocal de T-000815 : charabia humain expressif et bips de Pip.

Les humains de la station-relais Meridian ne disent aucun mot. Leurs voix sont un charabia : des syllabes inventées, sans parole intelligible, dont l'intention se lit dans l'intonation, le débit et le souffle. Pip, le Comp Guardian (CP-04), s'exprime par des bips.

Trois voix distinctes, une par astronaute :

| Voix | Rôle | Fondamentale de synthèse | Caractère |
|---|---|---|---|
| Mara | cheffe de maintenance | 152 Hz | médium, posée |
| Idris | technicien | 118 Hz | grave, un peu soufflé |
| Soo-jin | analyste | 226 Hz | aiguë, plus légère |

Format commun : WAV PCM 16 bits, mono, 48 000 Hz. Crête normalisée à −1,0 dBFS. Aucun échantillon saturé. Fondu d'entrée de 6 ms et de sortie de 25 ms. Composante continue retirée.

## Fichiers

| Fichier | Durée | Voix | Intention |
|---|---:|---|---|
| `VO_WorkConversation_Mara.wav` | 1,490 s | Mara | Conversation de travail, quart 1 : débit moyen, hauteur stable, petites inflexions. |
| `VO_WorkConversation_Idris.wav` | 1,630 s | Idris | Même intention, voix grave. |
| `VO_WorkConversation_Soojin.wav` | 1,310 s | Soo-jin | Même intention, voix aiguë, syllabes plus courtes. |
| `VO_GreetingGlue_Mara.wav` | 1,060 s | Mara | Salut décontracté quand un humain voit la glue : la hauteur monte, puis se pose. |
| `VO_GreetingGlue_Idris.wav` | 1,180 s | Idris | Même intention, voix grave. |
| `VO_GreetingGlue_Soojin.wav` | 0,970 s | Soo-jin | Même intention, voix aiguë. |
| `VO_Surprise_Mara.wav` | 0,785 s | Mara | Surprise : petit souffle, saut brusque vers le haut, puis redescente. |
| `VO_Surprise_Idris.wav` | 0,915 s | Idris | Même intention, voix grave. |
| `VO_Surprise_Soojin.wav` | 0,715 s | Soo-jin | Même intention, voix aiguë, saut plus haut. |
| `VO_CardsLaugh_Mara.wav` | 2,078 s | Mara | Rires de soirée cartes, quart 2 : impulsions rythmées, deux salves. |
| `VO_CardsLaugh_Idris.wav` | 2,095 s | Idris | Même intention, rire plus grave et plus lent. |
| `VO_CardsLaugh_Soojin.wav` | 2,075 s | Soo-jin | Même intention, rire plus aigu et plus rapide. |
| `VO_EndShiftFatigue_Mara.wav` | 2,470 s | Mara | Fatigue de fin de quart : lent, plus grave, hauteur qui s'affaisse, soupir final. |
| `VO_EndShiftFatigue_Idris.wav` | 2,800 s | Idris | Même intention, voix grave, soupir plus long. |
| `VO_EndShiftFatigue_Soojin.wav` | 2,290 s | Soo-jin | Même intention, voix aiguë qui descend. |
| `PIP_Friendly_01.wav` | 0,540 s | Pip | Bip amical : deux notes douces, la seconde plus haute. |
| `PIP_Friendly_02.wav` | 0,690 s | Pip | Bip amical : trois notes montantes, la dernière tenue. |
| `PIP_Alert_01.wav` | 0,640 s | Pip | Bip d'alerte : quatre impulsions brèves qui alternent aigu et un peu plus bas. |
| `PIP_Alert_02.wav` | 0,975 s | Pip | Bip d'alerte : trois paires de chirps montants, plus pressés. |

## Méthode de production

Tous les fichiers sont originaux et produits pour ce projet par synthèse procédurale. Aucun échantillon, aucune voix enregistrée, aucune banque sonore, aucune musique.

Script : `build_voices.py`, exécuté avec le Python fourni par Blender 5.2 (numpy). Il réécrit les WAV à l'identique.

Voix humaines :

- Source : train d'impulsions périodique, léger jitter, pente spectrale douce, un peu d'aspiration.
- Filtre : quatre résonateurs en parallèle, formants de voyelles inventées (a, e, i, o, u, y, oe, uh) qui glissent d'une cible à l'autre. Ce ne sont pas des mots.
- Chaque voix a sa fondamentale, sa longueur de conduit (formants décalés) et son souffle.
- L'intention est portée par le contour de hauteur, la durée des syllabes, les silences, et pour la fatigue un soupir de bruit filtré.
- Les rires sont des impulsions voisées répétées, groupées en deux salves.
- La surprise commence par un court souffle, puis un saut de hauteur.

Pip :

- Somme de sinus (fondamental et deux ou trois harmoniques faibles), enveloppe douce.
- Amical : notes qui montent, attaque douce.
- Alerte : impulsions plus courtes, plus hautes, répétées.

Normalisation : retrait de la moyenne, fondus, puis gain pour amener la crête à −1 dBFS.

`voices_checks.json` contient la durée, la crête, le niveau RMS, le nombre d'échantillons saturés et la composante continue de chaque fichier, mesurés par le script.

Contrôle fait ici : fichiers relus comme WAV 48 kHz mono 16 bits, crête −1,0 dBFS, 0 échantillon saturé. Les trois fondamentales se séparent (Idris le plus grave, Mara au milieu, Soo-jin le plus aigu). Les contours mesurés descendent pour la fatigue, sautent puis redescendent pour la surprise, et restent stables pour la conversation de travail. L'écoute des intentions reste à faire par Arthur.
