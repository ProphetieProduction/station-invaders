# Station Invaders — VR main menu and game start

Prophétie Production · PICO OS 6 · Unity 6 (6000.3.31f1) with the PICO SDK socle.

## What is here

| Path | Content |
|---|---|
| Assets/Scenes/MainMenu.unity | Main menu scene: XR Origin (PICO), the station nave and its exterior as backdrop, the menu panel, the stereo fade. First scene in Build Settings. |
| Assets/Scenes/Chapter1.unity | Start of Chapter 1: the sample-collection airlock end of the nave, seen at glue scale (eye about 8 cm above the rim H21), fade-in from black. No text, no tutorial. |
| Assets/UI/MainMenuPanel.prefab | World-space menu panel (enamel frame, graphite plate, ivory text, signal colour for the selection). |
| Assets/UI/VrFade.prefab | Black fade canvas parented to the camera, works in stereo. |
| Assets/UI/Backdrop/ | Copies of Blender/export/NefTerminus.fbx and Exterior_Backdrop.fbx used as the menu backdrop (Blender/ itself is untouched). |
| Assets/Scripts/UI/MainMenuController.cs | Menu flow, navigation, confirmations, transition to Chapter 1, credits text. |
| Assets/Scripts/UI/ComfortSettings.cs | VR comfort options, saved in PlayerPrefs and applied to the glue systems. |
| Assets/Scripts/UI/Chapter1Arrival.cs | Marks that Chapter 1 started, fades in, applies comfort options. |
| Assets/Scripts/UI/PlaceInFrontOfHead.cs | Places the panel 2.2 m in front of the head at start. |
| Assets/Scripts/UI/VrFade.cs | Keeps the fade in front of the camera beyond the near clip. |
| Assets/Scripts/UI/DesktopEyeHeight.cs | Editor/desktop only: puts the camera at standing eye height when no headset is active. |
| Assets/Scripts/UI/Editor/MainMenuSceneBuilder.cs | Rebuilds both scenes and the prefabs (menu Station Invaders > Build Main Menu). |
| Assets/Scripts/UI/Editor/MainMenuCheck.cs | Play-mode check (see Verification). |

## Flow (Game Template sections 1, 2, 4, 5, 14; brief deviations D-01, D-03)

- Launch opens MainMenu, fading in from black. The studio logo order is still **to be defined** in the brief, so no logo sequence is invented here.
- Title: **Station Invaders**, with "Prophétie Production" underneath.
- Entries: **New game**, **Settings**, **Credits**, **Quit**. Continue and Load appear only if a save exists; no save system exists yet, so they stay hidden (unimplemented features stay out of menus). MainMenuController.SaveExists is the hook for a future save system. With a save, New game asks for confirmation.
- Quit asks for confirmation in a box in the game style, defaulting to No.
- New game fades to black and loads Chapter1 (sample-collection airlock). A repeated confirmation never starts two sessions.
- Panels open one at a time; B (or Esc) closes the last one and returns to the main menu.
- Navigation with headset controllers: thumbstick up/down to move, left/right to change a setting, trigger or A to confirm, B to go back. Keyboard fallback in the editor: arrows or WASD, Enter/Space, Esc.
- English baseline for menu text (D-01). No tutorial text anywhere.

## Comfort options (level design v3, section 11)

| Option | Default | Effect |
|---|---|---|
| Comfort vignette | On | GlueComfort.vignetteEnabled |
| Turning | Snap | GlueSurfaceLocomotion.snapTurn (Snap / Smooth) |
| Snap angle | 30° | GlueSurfaceLocomotion.snapAngle (15°, 30°, 45°) |
| Horizon realignment | On | GlueSurfaceLocomotion.maxRealignSpeed = 75°/s; Off removes the limit so the body follows the surface at once |
| Reduced motion | Off | no credits scrolling, shorter fades |
| Restore defaults | — | resets all of the above |

Settings are stored in PlayerPrefs under StationInvaders.Comfort.*, separate from saved games, and applied on every scene load.

## Credits

A Prophétie Production game · Created by Steve Martineau · Prophétie Production · Terminus relay station, above the clouds of Venus · Acknowledgments. No third-party brand, logo or tool name. The team list in the brief is still *to be defined*.

## Not done here / open

- Gameplay of Chapter 1 (intro sequence, infiltration) is out of scope; Chapter1 is the starting scene that later integration can fill or replace. If it is replaced, keep the scene name Chapter1 or update MainMenuController.Chapter1Scene.
- Menu sounds (hover, click) are not included: no interface sounds exist yet and no third-party sound may be used.
- The sky outside the bay is still the plain exterior; the Venus skybox is described in `Assets/Art/VenusSkybox/VenusSkybox.md`.
- Studio logos at opening: to be defined in the brief.

## Verification

Play-mode check, run in batchmode without -quit:

    Unity.exe -batchmode -projectPath Unity -executeMethod StationInvaders.UI.EditorTools.MainMenuCheck.Run -logFile Logs/ui-check.log

It writes Logs/ui-check-report.txt and screenshots in Logs/ui-check/. It checks the exact title, the entries, the backdrop, every comfort option and its effect on GlueComfort / GlueSurfaceLocomotion, persistence, restore defaults, credits content and brands, quit confirmation, and the transition to Chapter1. Not tested in a headset or on the PICO emulator.
