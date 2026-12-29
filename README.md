# Station Invaders

*Prophétie Production*

**Station Invaders** is a standalone VR game set in 2049, in the Prophétie universe. During an EVA, the crew of the Venus orbital station **Meridian** collects what looks like an inert deposit from the hull. You are inside that sample, watching the other specimens carried away in different directions. You have **three days** to find and free the scattered specimens — including **your young**, held in **Lab R-12** (Halden Instruments) — before the crew realizes they have captured extraterrestrial life.

At six centimeters wide, crossing a galley is an expedition. Away from living matter, the creature cannot survive long. It follows crew members inside their **mobile biological bubbles**, shelters near plants and greenhouses, and reads humans purely through voice tone, laughter, posture, routines, and gestures — with zero written human dialogue.

## Links

- [Devpost](https://devpost.com/software/station-invaders)
- [Demo video](https://youtu.be/YdG1eXt3cDc)
- [Release](https://github.com/ProphetieProduction/station-invaders/releases/tag/v0.1.0-preview)

## Core pillars

- **Two-handed VR slingshot & soft body:** Plant both grips, pull, aim, release, cling to walls, flatten under doors, or drop into a cup. You can also wrap and carry rigid objects with your own mass.
- **Involuntary mimicry (stealth-object rule):** Just before a human gaze locks on, the creature reflexively takes the shape of a plausible object or liquid in the room. Humans do not immediately realize they are handling alien life: **a single human can be danger, refuge, and transport at once**.
- **Matter & chemistry interactions:** Combine water, coffee, chewing gum, gases, electricity, and a buoyancy bladder — absorb water to conduct current, lighten your body with gas, ignite another gas for thrust, or jam a mechanism with gum.
- **One continuous station over three days:** **Meridian** is a single closed, continuous orbital station overlooking the golden clouds of Venus through pressurized bays. Over three days, crew shifts, sample transfers, and suspicion evolve as the crew pieces together what they brought aboard.
- **Non-verbal life & machines:**
  - **Crew & personal Comps (`CP-01`):** Distinct voices, accents, habits, and exchanges with their Comps make intentions readable without intelligible words or subtitles.
  - **Pip (`CP-04`):** The station's floating Guardian orb (orange and black sphere with a smiling screen, halo, and pulse arcs) can cooperate with the creature through sound, light, and alerts. Pip provides no biological bubble (`hasBioBubble: false`).
  - **Magnetic cleaner robot (`CleanerBot`):** Treats the creature as dust or a spill to vacuum or scrub — a comic hazard you can dodge, jam, or redirect.

## Track & standalone VR target

- **Platform:** Standalone VR headset running **PICO OS 6** (iterated on the PICO OS 6 emulator, final validation on a real headset).
- **Engine & build:** **Unity 6** (`6000.3.31f1`), PICO OpenXR (`6.3.2`), Android ARM64 IL2CPP, Vulkan Multiview, Linear (`com.prophetieproduction.stationinvaders`).
- **Standalone VR polish:** Opening sequence, main and pause menus with freeze and audio mute on headset removal/focus loss, separate VR comfort and save storage, separate audio mixer, remappable PICO controllers, and **100% English in-game UI**.
- **Milestone:** Playable standalone VR slice due **1 February 2027 (3:00 PM EST)**.

## Current state (work in progress)

The game is **not finished**, and the full three-day route is **not demonstrated** end to end yet.

- The Unity 6 project lives in `Unity/`. The active scene in the build settings is `Unity/Assets/Scenes/GlueLab.unity`, the creature workshop featuring the 6 cm translucent Venusian creature (`LabGel.shader`, `GelSurface.cs`, `GlueViscoelasticSolver`) and its floor mirror.
- **Pip (`CP-04`)** is the floating Guardian orb with a smiling face, halo, and pulse arcs (distinct from the player creature).
- Modular, blueprint-based level design continues in `LevelDesign/`, with kits for Tableau 1, Tableau 2, and Tableau 3.

## Folder structure

```
station-invaders/
├── README.md                  this file
├── LICENSE                    MIT license
├── .gitignore                 ignore rules for Unity 6, 3D sources and build artifacts
├── game.manifest.json         project manifest (game name, repository)
├── Docs/
│   ├── BRIEF.md               project brief
│   ├── station-invaders-level-design.md   level design of the station
│   ├── methode-level-design-modulaire.md  modular level design method
│   ├── blob-squishy-architecture.md       research on the soft Venusian creature
│   ├── station-invaders-astra-blender-prompt.md  Blender prompt for the station
│   └── refs/                  reference images
├── Blender/                   station source: build scripts, .blend file and GLB exports
├── LevelDesign/               modular level design: blueprint schema, checker, boards and tableau kits
└── Unity/                     Unity 6 project (scenes, scripts, models, audio)
```

## Testing

A public preview APK, [v0.1.0-preview](https://github.com/ProphetieProduction/station-invaders/releases/tag/v0.1.0-preview), is available as a standalone PICO build tested in the PICO OS 6 emulator ([direct download](https://github.com/ProphetieProduction/station-invaders/releases/download/v0.1.0-preview/StationInvaders-Preview.apk)). `Unity/README.md` describes the Unity project setup and emulator commands.

## Design documents

- [Project brief](Docs/BRIEF.md)
- [Level design](Docs/station-invaders-level-design.md) (in French)
- [Modular level design method](Docs/methode-level-design-modulaire.md) (in French)
- [Soft creature research](Docs/blob-squishy-architecture.md) (in French)
- [Blender prompt for the station](Docs/station-invaders-astra-blender-prompt.md) (in French)
- [Vertical slice integration](Unity/Integration.md) (in French)
- [Modular level design folder](LevelDesign/README.md) (in French), with the [Tableau 1 reference dossier](LevelDesign/tableau-01/dossier-references.md)

## Branding

The game and this repository use no real-world brand, logo, or third-party trademark in their content. Names such as Meridian, Bromo, Halden Instruments, and Talla belong to the Prophétie universe.

## License

Source code and project files are released under the [MIT License](LICENSE). Copyright remains with Steve Martineau / Prophétie Production.