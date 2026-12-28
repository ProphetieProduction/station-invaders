# QA T-000826 — APK VerticalSlice sur PICO Emulator v6.3.0

Date : 22 décembre 2026, vers 01 h 38–01 h 55 (heure de Toronto).
Testeur : The Sword.
Build testé : scène `Assets/Scenes/VerticalSlice.unity`, paquet `com.prophetieproduction.stationinvaders`, version 0.1.0.
APK : `Unity/Builds/StationInvaders-VerticalSlice.apk` (64 128 832 octets, non versionné).
Émulateur : PICO Emulator, appareil « Pico swan_oversea_x86_64 », Android 16 (API 36). Outil : pico-cli 1.0.0.

## Verdict

**Ne passe pas la validation complète.**

L'APK s'installe, et l'application arrive jusqu'à la nef et à la fin de l'intro. La validation échoue pour quatre raisons constatées :

1. Au chargement, Unity journalise que `level0` est corrompu et écrit un dump SIGTRAP, sur les deux lancements.
2. La glue visible est une petite goutte verte rigide. Arthur a déjà refusé cette apparence sur T-000825.
3. Le lancer (Espace) et le camouflage (C) ne sont pas visibles sur les captures.
4. Le contrôle zéro marque tierce échoue : un nom d'objet interdit est dans l'APK, et l'écran de démarrage montre le logo Unity.

Cette passe a été libérée à 01 h 58 (Toronto) parce que T-000825 a été refusée et est de nouveau en cours. Ce rapport décrit le build fait avant cette reprise. Il faudra refaire le build et la passe quand la scène corrigée sera finie.

## Installation — passe

- Build Unity 6 (6000.3.31f1), cible Android, scène VerticalSlice seulement. Journal : `Unity/Logs/t826-apk-build.log`. Résultat : Succeeded, 0 erreur, 13 avertissements.
- Installation : `install_app_result ... result:1;fail_reason:null`, puis `installation completed for package:com.prophetieproduction.stationinvaders`. Journal : `Unity/Logs/t826-logcat-full.txt`, 22 déc. 01:38:57.

## Démarrage — passe avec réserve

- L'application démarre. Le journal donne le produit « Station Invaders », version 0.1.0.
- À 01:39:15.782, puis encore au second lancement à 01:43:09.103 :
  `The file '.../base.apk/assets/bin/Data/level0' is corrupted! Remove it and launch unity again!`
  suivi de `[Position out of bounds!]` et d'un dump `CRASH` `signal 5 (SIGTRAP)` sur le fil `Loading.Preload`.
- Le processus continue ensuite. L'intro se termine : `[VerticalSlice] Intro finished: the glue is free to look for its young in R-12.` à 01:39:46.
- Dans l'APK, `level0` est découpé en `level0.split0` à `level0.split5`. Le message peut venir de cette découpe plutôt que d'un fichier abîmé. Ce n'est pas vérifié. Le dump, lui, est réel et se reproduit.
- Reproduction : installer l'APK, lancer l'application, lire `adb logcat` dans les cinq premières secondes.

Captures : `intro-t04.png` (écran de démarrage), `intro-t12.png`, `intro-t20.png`, `intro-t28.png`, `intro-t36.png`, `31-video-intro-fin.png`.

## FPS

Source : lignes `PXRSDK_PM ENGINE FPS` du logcat. C'est l'émulateur, pas un casque. La cible affichée par PxrMetric est 60.

| Lancement | Échantillons | Min | Max | Moyenne | Médiane | Sous 45 |
|---|---:|---:|---:|---:|---:|---:|
| 1 (`t826-logcat-app.txt`) | 37 | 17 | 60 | 56,4 | 60 | 3 |
| 2 (`t826-logcat-run2.txt`) | 43 | 28 | 60 | 57,5 | 60 | 3 |

Les creux sont au début, pendant le chargement et l'intro. Ensuite la mesure reste à 60, avec quelques 56, 57 ou 59. Ce n'est pas une mesure PresentMon.

## Mécaniques

Les entrées ont été envoyées par `adb shell input` après la fin de l'intro. La plupart des captures utiles sont la caméra d'observation de l'émulateur, au-dessus de la plateforme. La glue y est un petit disque vert.

| Mécanique | Résultat | Preuve |
|---|---|---|
| Intro du sas jusqu'à la libération | Passe côté journal. L'intro finit et rend la main. | logcat, `31-video-intro-fin.png` |
| Avancer (W) | Passe. La vue et la position de la glue changent entre le départ et W maintenu. | `32-video-glue-depart.png`, `33-video-W-2s.png`, `34-video-W-encore-2s.png` |
| Pas de côté (D) | Non concluant. Le changement de vue est faible. | `35-video-D-1s5.png` |
| Rotation par cran (E) | Passe. La vue tourne. | `36-video-E-cran.png` |
| Gonfler (G) | Passe. Le disque vert devient nettement plus gros. | `37-video-G-gonfle.png`, `42-zoom-glue-gonfle.png`, image vidéo `video-frames/f-09.png` |
| Aplatir (F) | Passe. Le disque redevient petit et plus sombre. | `38-video-F-aplatit.png` |
| Camouflage (C) | Échoue à l'observation. La glue reste verte, même taille qu'après l'aplatissement. | `39-video-C-camouflage.png` |
| Lancer (Espace) | Échoue à l'observation. La glue reste sur la plateforme, aucun vol visible. | `40-video-espace-lancer.png`, `41-video-apres-lancer.png`, `17-sas-lancer-espace.png` |
| Flottaison | Non isolée. | — |
| Absorption de café | Non atteinte dans cette passe. | — |
| Charge électrique et verrou R-12 | Non atteints par un parcours joué. | — |
| Robot nettoyeur magnétique | Non observé dans les captures de cette passe. | — |
| Apparence de la glue | Échoue. Petite goutte verte opaque et rigide, sans yeux ni bouche visibles à cette distance. | `13-zoom-glue.png`, `42-zoom-glue-gonfle.png` |

## Bugs

### B1 — Message « level0 is corrupted » et dump SIGTRAP au chargement
- Gravité : majeure pour le journal, non bloquante pour l'affichage observé.
- Étapes : installer l'APK, lancer, lire le logcat.
- Vu : deux lancements, même message, même signal, puis l'intro continue.

### B2 — La glue est la goutte verte rigide
- Gravité : bloquante pour la direction déjà refusée par Arthur sur T-000825.
- Vu : disque vert sur la plateforme, y compris gonflé.
- Captures : `32-video-glue-depart.png`, `37-video-G-gonfle.png`.

### B3 — Lancer non observé
- Étapes : attendre la fin de l'intro, appuyer sur Espace.
- Vu : la glue ne quitte pas la plateforme.
- Captures : `40-video-espace-lancer.png`, `41-video-apres-lancer.png`.

### B4 — Camouflage non observé
- Étapes : après l'intro, touche C.
- Vu : la glue reste verte.
- Capture : `39-video-C-camouflage.png`.

### B5 — Membre d'équipage en pose flottante, de travers
- Vu : dans l'image vidéo `video-frames/f-12.png`, un astronaute est couché dans l'air au-dessus de la plateforme, tête en bas à gauche, jambes écartées. Dans `intro-t20.png`, un astronaute est penché en avant, jambes tendues.
- Reproduction : lancer l'application, laisser l'intro et la suite se dérouler, regarder l'équipage près de la plateforme.

### B6 — La caméra entre dans la géométrie
- Étapes : depuis le sas, maintenir W plusieurs secondes.
- Vu : `17-sas-lancer-espace.png` est presque entièrement une face grise, avec un morceau de décor au bord droit.
- Captures : `17-sas-lancer-espace.png`, `27-apres-W-4s.png`.

## Contrôle zéro marque tierce — échoue

- Recherche des noms interdits dans le contenu de l'APK. Une occurrence du nom de marque de robot aspirateur interdit se trouve dans `assets/bin/Data/sharedassets0.assets.split15`.
- Dans le projet, ce nom est l'objet `Prop_CleanerBot`, cherché par `Unity/Assets/Editor/VerticalSliceBuilder.cs` ligne 241, et présent dans les modèles `Models/Nef/NefTerminus.fbx`, `Models/Nef/Colliders.fbx` et `UI/Backdrop/NefTerminus.fbx`. Le nom autorisé est « robot nettoyeur magnétique ».
- `intro-t04.png` montre l'écran « MADE WITH Unity » et son logo. C'est un logo commercial affiché au démarrage.
- Aucune autre occurrence des autres noms interdits n'a été trouvée dans les entrées de l'APK lues.
- Les captures de la nef ne montrent pas de logo commercial lisible, hors cet écran de démarrage.

Le code n'a pas été corrigé.

## Vidéo

- `QA/gameplay-t826.mp4`, 66 091 201 octets, durée 144,17 s, donc moins de 3 minutes.
- Contenu : écran noir avec l'anneau de chargement, puis la nef, la glue sur la plateforme, le gonflement, et l'équipage.
- Images extraites : `QA/video-frames/f-01.png` à `f-12.png`.
- Les PNG et le MP4 restent locaux : le `.gitignore` de la racine ne suit que les fichiers texte, dont ce rapport.

## Hors de cette passe

- Pas de casque PICO réel.
- Pas de correction de code, de scène ou de modèles.
- Rien n'a été publié ni poussé.
