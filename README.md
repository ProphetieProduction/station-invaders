# Station Invaders

*Prophétie Production*

**Station Invaders** is a standalone VR game set in 2049, in the Prophétie universe. You are a 6 cm translucent glue from the golden clouds of Venus. You slip into the great nave of the Terminus relay station to find **your young**, collected by mistake and locked inside **R-12**, a container perched high in the Halden Instruments lab.

Away from the living world, the glue can only survive near life. It follows the crew inside their **mobile biological bubbles**, takes refuge near plants and greenhouses, and learns to read the humans' gestures and gibberish to draw them where it needs them. Everything is told through gaze, sound and movement, with no dialogue.

## Track

- **Platform:** standalone VR headset running **PICO OS 6**, developed and tested on the PICO OS 6 emulator.
- **Engine:** **Unity 6**.
- **Milestone:** a playable slice, a complete 20 to 40 minute experience playable end to end on the emulator, due **1 February 2027**.

## The slice

- The whole nave (24 × 14 × 12 m, three living heights, panoramic bay facing Venus), with its six islands and the sample-collection airlock.
- The intro in the sample airlock, where the glue sees its young carried off to R-12.
- The glue: soft movement, dynamic throws, shape change (squeeze in, camouflage, express) and a buoyancy bladder.
- The mobile biological bubble around humans, plants and greenhouses, with discomfort outside it.
- Three watch shifts that move the crew and their bubbles.
- Coffee absorption, which speeds the glue up but leaves puddles behind, and a simple electric charge.
- A magnetic station cleaner robot, a comic predator for a 6 cm glue.
- The twist: the first time the glue is seen in the open, a human greets it kindly.
- Small diversions and sabotages to draw a human toward R-12, then opening R-12 and freeing the young.

Later ideas, kept for after the slice, are listed in the design document.

## Current state (work in progress)

The game is **not finished**, and the playable loop is **not demonstrated**.

- The Unity 6 project is in `Unity/`. The main scene is `Unity/Assets/Scenes/VerticalSlice.unity`, and **New game** in the main menu loads it.
- The nave is still the original model exported in one piece from Blender (`Blender/`). The modular, blueprint-based level design has started in `LevelDesign/`: the dimensioned blueprint of Tableau 1 (leaving the sample airlock) is proposed and checked, and waits for validation before any modelling.
- The scene brings together the nave, the intro, the crew, Pip, the young in R-12, the cleaner robot and the glue systems.
- The latest automated Play test (23 December 2026) fails before the electric node: the glue gets stuck on the way and never reaches it. The route from the airlock to freeing the young is therefore not playable end to end yet.
- The playable glue uses the `Glue_Squishy` visual, which still looks like a rigid cream sphere. The soft, slow-recovering Venusian cloud look is not achieved yet.

## Folder structure

```
station-invaders/
├── README.md                  this file
├── LICENSE                    MIT license
├── .gitignore                 ignore rules for Unity 6, 3D sources and build artifacts
├── game.manifest.json         project manifest (game name, repository)
├── Docs/
│   ├── BRIEF.md               project brief
│   ├── station-invaders-level-design.md   level design of the nave (v3)
│   ├── methode-level-design-modulaire.md  modular level design method
│   ├── blob-squishy-architecture.md       research on the soft Venusian glue
│   ├── station-invaders-astra-blender-prompt.md  Blender prompt for the nave
│   └── refs/                  reference images
├── Blender/                   nave source: build scripts, .blend file and FBX/GLB exports
├── LevelDesign/               modular level design: blueprint schema, checker, board drawing and Tableau 1
└── Unity/                     Unity 6 project (scenes, scripts, models, audio)
```

## Testing

No public build is available yet. `Unity/README.md` describes the Unity project setup, the boot test scene and the emulator commands. The planned test route goes from the sample airlock to R-12, across the three watch shifts.

## Design documents

- [Project brief](Docs/BRIEF.md)
- [Level design v3](Docs/station-invaders-level-design.md) (in French)
- [Modular level design method](Docs/methode-level-design-modulaire.md) (in French)
- [Soft glue research](Docs/blob-squishy-architecture.md) (in French)
- [Blender prompt for the nave](Docs/station-invaders-astra-blender-prompt.md) (in French)
- [Vertical slice integration](Unity/Integration.md) (in French)
- [Modular level design folder](LevelDesign/README.md) (in French), with the [Tableau 1 reference dossier](LevelDesign/tableau-01/dossier-references.md)

## Branding

The game and this repository use no real-world brand, logo or third-party trademark in their content. Names such as Terminus, Bromo, Halden Instruments and Talla belong to the Prophétie universe.

## License

Source code and project files are released under the [MIT License](LICENSE). Copyright remains with Steve Martineau / Prophétie Production.
