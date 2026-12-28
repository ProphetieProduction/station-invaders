# VenusSkybox — ciel de Vénus 2049 et éclairage chaud (T-000824)

Skybox des nuages de Vénus vus depuis la station, et éclairage URP chaud pensé pour 72–90 FPS sur PICO OS 6.
Référence qui fait foi : \`Docs/refs/ref-07-venus-baie-2049.png\` (nuages dorés, ambrés et cuivrés, lumière chaude qui entre par la baie).
La scène de test utilise une nef **provisoire** en boîtes : elle ne dépend pas du mesh final de T-000804 et ne touche pas \`Blender/\`.

## Contenu

| Fichier | Rôle |
| --- | --- |
| \`VenusClouds_Equirect_2048.png\` | Panorama équirectangulaire 2048 × 1024, généré par \`generate_venus_skybox.py\` (numpy, Pillow, scipy, numba). Sous l'horizon : nappe de cumulus dorés, ambrés et cuivrés vue d'en haut, bosses arrondies crème et or, creux d'ombre cuivrés, profondeur par la brume de distance. Au-dessus de l'horizon : plafond nuageux doré en bandes superposées, comprimé par la perspective vers l'horizon. Brume dorée à l'horizon. Révision après le second refus : le panorama est ensuite incliné de 34° (fonction `pitch_for_bay`) autour de l'axe horizontal perpendiculaire à la vue de `Cam_Baie_CommeRef07`, pour que la nappe de cumulus monte dans toute la baie ; l'inclinaison est cuite dans la texture, le shader et le matériau restent inchangés (rotation 0). |
| `generate_venus_skybox.py` | Générateur reproductible de la texture (numpy, Pillow, scipy, numba) : `python generate_venus_skybox.py 2048 VenusClouds_Equirect_2048.png`. Il termine par `pitch_for_bay`, qui applique l'inclinaison de 34° vers la nappe de cumulus (constantes `BAY_PITCH_DEG` et `BAY_PITCH_AXIS`). |
| \`VenusSkybox.shader\` | Shader \`StationInvaders/VenusSkybox\` : une seule texture, teinte, exposition, rotation, dérive et respiration de luminosité. Un seul échantillon par pixel. |
| \`M_Venus_Clouds.mat\` | Matériau de skybox (exposition 1, teinte légèrement chaude). |
| \`VenusSkyEnvironment.cs\` | Composant \`StationInvaders.VenusSkybox.VenusSkyEnvironment\` : assigne la skybox, dérive lente des nuages (0,1°/s), respiration ±4 % sur 90 s, orages lumineux lointains doux, lumière de baie qui suit la respiration, trois quarts (Travail, Pause, Veille) qui ne changent que l'ambiance intérieure. Pas de faux lever ni coucher de soleil. |
| \`VenusSkybox_URP_MobileVR.asset\` + \`_Renderer.asset\` | Profil URP mobile VR, copie du profil mobile du socle T-000806 avec les réglages ci-dessous. Le profil mobile du projet n'est pas modifié. |
| \`VenusSkybox_LightingSettings.lighting\` | Réglages d'éclairage (GI) de la scène. |
| \`VenusLighting_Quart1_Travail.asset\`, \`VenusLighting_Quart2_Pause.asset\`, \`VenusLighting_Quart3_Veille.asset\` | Profils de volume : étalonnage chaud, bloom léger. |
| \`VenusSkyboxTest.unity\` | Scène de test : nef provisoire 24 × 14 × 12 m, baie de 18 × 7 m sur +Y avec vitre, passerelle, quelques props, lumière directionnelle chaude venant de la baie, volume global, caméras de capture. |
| \`Materials/\` | Matériaux provisoires de la nef de test (ivoire, graphite, acier, émail, caoutchouc, vitre de baie). |
| \`Editor/VenusSkyboxBuilder.cs\` | Reconstruit tous les assets, la scène et les captures : menu ou \`-executeMethod VenusSkyboxBuilder.Build\`. |
| \`Captures/\` | Captures PNG de vérification et \`capture-report.txt\`. |

## Mise en place dans une scène

1. Ouvrir la scène et ajouter un objet vide avec \`VenusSkyEnvironment\`.
2. \`skyboxMaterial\` = \`M_Venus_Clouds\`, \`bayLight\` = la lumière directionnelle de la baie.
3. Pour le rendu mobile VR, assigner \`VenusSkybox_URP_MobileVR\` dans Project Settings > Graphics (ou dans le niveau de qualité Android) quand la nef de T-000804 est intégrée. Ce dossier ne change pas les réglages globaux du projet.
4. Convention : +Y pointe vers la baie ; la lumière de baie va de +Y vers −Y, légèrement vers le bas.

## Réglages URP mobile VR (PICO OS 6, cible 72–90 FPS)

- HDR activé, MSAA 4x, render scale 1,0.
- Une lumière directionnelle principale avec ombres, shadowmap 2048, distance d'ombre 25 m, 1 cascade, ombres douces désactivées.
- Lumières additionnelles en mode par pixel, 2 par objet au maximum, sans ombres.
- Depth texture et opaque texture désactivées.
- SRP Batcher activé.
- Étalonnage LDR, LUT 32 : moins cher sur mobile.
- Bloom léger, filtrage haute qualité désactivé.
- Texture de skybox : Android ASTC 6x6, taille max 2048, mipmaps, sRGB. La skybox coûte un draw.
- Budget lumière : 1 directionnelle chaude + au plus 2 lumières ponctuelles.

Les FPS réels sur casque n'ont pas été mesurés ici : la compilation et les captures ont été faites dans l'éditeur Windows. Les réglages ci-dessus sont le budget documenté à mesurer sur PICO OS 6.

## Vérification

- Unity 6000.3.31f1 en batchmode, \`VenusSkyboxBuilder.Build\` : code de sortie 0, aucune erreur CS ni erreur de shader.
- \`capture-report.txt\` : shader supporté, skybox \`M_Venus_Clouds\` assignée, ambiance en mode Skybox, espace colorimétrique linéaire.
- `capture-01-baie-comme-ref07.png` : vue depuis `Cam_Baie_CommeRef07` dans la nef provisoire vers la baie. Révision après le second refus : la caméra de la baie voit des élévations d'environ −38° à +20°, donc la moitié haute montrait le plafond de bandes. Après l'inclinaison de 34° du panorama, toute l'ouverture de la baie, du haut de l'arche jusqu'à la rambarde, est remplie de gros cumulus dorés, ambrés et cuivrés, avec des sommets crème éclairés, des creux d'ombre cuivrés et de la profondeur, sans plafond de bandes striées ni bande d'horizon pâle. La lumière chaude entre toujours dans la nef (capture-05).
- `capture-02` à `capture-04` : mêmes caméras qu'avant, maintenant inclinées par rapport au panorama ; elles montrent la nappe de cumulus vue de biais (capture-02), et les bandes du plafond nuageux, désormais obliques, seulement dans les directions hautes (capture-04).
- \`capture-05\` et \`capture-06\` : intérieur en lumière chaude, quart 1 et quart 3 (veille, plus sombre).

Aucune marque tierce. Rien n'a été publié ni poussé.
