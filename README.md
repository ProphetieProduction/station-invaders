# Station Invaders

*Prophétie Production*

**Station Invaders** is a standalone VR game set in 2049, in the Prophétie universe. You are a 6 cm translucent Venusian creature from the golden clouds of Venus. You slip into **Meridian**, a Venus orbital station, to find **your young**, collected by mistake and locked inside **R-12**, in the Halden Instruments lab.

Away from the living world, the creature can only survive near life. It follows the crew inside their **mobile biological bubbles**, takes refuge near plants and greenhouses, and learns to read the humans' gestures and gibberish to draw them where it needs them. Everything is told through gaze, sound and movement, with no dialogue.

## Track

- **Platform:** standalone VR headset running **PICO OS 6**, developed on the PICO OS 6 emulator, with final validation on a real headset.
- **Engine:** **Unity 6**.
- **Milestone:** a playable slice, a complete 20 to 40 minute experience playable end to end, due **1 February 2027**.

## The slice

- One closed, continuous station, **Meridian**, above the golden clouds of Venus, seen through pressurized bays.
- The creature: soft movement, slingshot throws with real ballistics, shape change and a buoyancy bladder.
- The mobile biological bubble around humans, plants and greenhouses, with discomfort outside it.
- Crew routines, coffee absorption, electric charge and other substances that change what the creature can do.
- A magnetic station cleaner robot, a comic predator for a 6 cm creature.
- **Pip (`CP-04`)**, the station's floating Guardian orb.
- Diversions to reach R-12 and free the young.

## Current state (work in progress)

The game is **not finished**, and the full route is **not demonstrated** end to end.

- The Unity 6 project is in `Unity/`. The active scene in the build settings is `Unity/Assets/Scenes/GlueLab.unity`, the creature workshop: the 6 cm translucent Venusian creature and its floor mirror.
- **Pip (`CP-04`)** is the floating Guardian orb, with a smiling face, a halo and pulse arcs. Pip is not the player creature.
- The station built in the project is the Venus orbital station **Meridian**.
- Modular, blueprint-based level design continues in `LevelDesign/`, with kits for Tableau 1, Tableau 2 and Tableau 3.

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
├── Blender/                   station source: build scripts, .blend file and FBX/GLB exports
├── LevelDesign/               modular level design: blueprint schema, checker, boards and tableau kits
└── Unity/                     Unity 6 project (scenes, scripts, models, audio)
```

## Testing

No public build is available yet. `Unity/README.md` describes the Unity project setup and the emulator commands.

## Design documents

- [Project brief](Docs/BRIEF.md)
- [Level design](Docs/station-invaders-level-design.md) (in French)
- [Modular level design method](Docs/methode-level-design-modulaire.md) (in French)
- [Soft creature research](Docs/blob-squishy-architecture.md) (in French)
- [Blender prompt for the station](Docs/station-invaders-astra-blender-prompt.md) (in French)
- [Vertical slice integration](Unity/Integration.md) (in French)
- [Modular level design folder](LevelDesign/README.md) (in French), with the [Tableau 1 reference dossier](LevelDesign/tableau-01/dossier-references.md)

## Branding

The game and this repository use no real-world brand, logo or third-party trademark in their content. Names such as Meridian, Bromo, Halden Instruments and Talla belong to the Prophétie universe.

## License

Source code and project files are released under the [MIT License](LICENSE). Copyright remains with Steve Martineau / Prophétie Production.
