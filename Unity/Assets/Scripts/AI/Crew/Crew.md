# Crew routines and casual greeting of the glue

*Station Invaders · PICO Space Program · task T-000822*

Design source: `Docs/station-invaders-level-design.md` (v3, prevails), `Docs/BRIEF.md`, `Docs/station-invaders-astra-blender-prompt.md` (naming, palette). Built on the Unity 6 + PICO SDK base of T-000806.

## What this is

The three astronauts (Mara, Idris, Soo-jin) follow a schedule over the three watch shifts of the level design:
work / lab, coffee break / sport / cards, watch / rest. There is **no solar cycle**: the clock is board time,
and a shift change is signalled by the interior lights (level and tint per shift) and by what the crew does.

The humans change place in a readable way so the player can anticipate that a human, and the biological
bubble around them, is about to leave. Twist "Ah, t'étais là ?": after the stealth beginning, the crew ends up
greeting the glue casually.

Out of scope here: the astronaut 3D models (placeholders are used) and the refuge / biological-bubble system.
Each astronaut only exposes its position (`CrewMember.Position`) plus readable state.

## Files

| File | Role |
|---|---|
| `CrewSchedule.cs` | Schedule as data (ScriptableObject): shifts, per-member entries, greeting plan, walk speed, validation. |
| `Data/CrewSchedule_3Quarts.asset` | The schedule used by the test scene: 3 shifts of 240 board seconds. |
| `CrewDirector.cs` | Board clock, shift changes, interior-light ambience, ticks the crew and the greeting. |
| `CrewMember.cs` | One astronaut: follows its entries, walks between POIs, plays the departure tell, greets. |
| `CrewPointOfInterest.cs` | A place where an astronaut stands and looks (id, facing). |
| `CrewGreeting.cs` | Twist logic: stealth beginning, first casual greeting, later casual greetings. |
| `GluePresence.cs` | Minimal view of the glue for the crew: position and `isInTheOpen`. |
| `CrewPlaceholderVisual.cs` | Placeholder cues: activity prop, status ring colour, departure marker. |
| `CrewRoutineCheck.cs` | Automatic check, only active with `-crewCheck`. |
| `Editor/CrewTestSceneBuilder.cs` | Rebuilds the schedule asset and the test scene. |
| `Editor/CrewCheckLauncher.cs` | Opens the test scene in play mode for the automatic check. |
| `Assets/Scenes/CrewRoutineTest.unity` | Test scene with dummy nave, dummy POIs and placeholder crew. |

## Schedule (board seconds)

| Shift | Board time | Interior light | Mara | Idris | Soo-jin |
|---|---|---|---|---|---|
| Q1 Travail / labo | 0 – 240 | 1.00 | 0 suitports (`POI_Suitports`), 120 sample airlock (`POI_SasCollecte`) | 0 Bromo racks (`POI_RacksBromo`), 130 personal station (`POI_PostePerso`) | 0 Halden lab (`POI_LaboHalden`), 140 under R-12 (`POI_LaboHalden_R12`) |
| Q2 Pause café / sport / cartes | 240 – 480 | 0.85 | 240 coffee (`POI_Cafe_Mara`), 350 cards (`POI_Cartes_Mara`) | 240 sport facing the bay (`POI_Sport_Tapis`), 350 cards (`POI_Cartes_Idris`) | 240 coffee (`POI_Cafe_SooJin`), 350 cards (`POI_Cartes_SooJin`) |
| Q3 Veille / repos | 480 – 720 | 0.35 | bunk (`POI_Couchette_Mara`), sleep | watch round: labo → postes → serre → suitports, 14 s dwell each | bunk (`POI_Couchette_SooJin`), sleep |

Durations are production values for the test and can be retuned in the asset. `CrewDirector.timeScale` speeds up board time;
`loopShifts` loops after the last shift (full bible). The slice plays the shifts as a progression.

## Readable departures

`departureTellSeconds` (8 s by default) before an entry that moves the astronaut to another place, the astronaut enters
`PrepareDepart`: it stops its activity, puts away its activity prop, glances down at its wrist (board clock), then turns
toward the next place. A small signal-orange marker bobs above its head and the floor ring turns signal orange and pulses.
Then it walks there (ring ivory), arrives and takes the pose and prop of the new activity.

Placeholder poses: work = slight lean with tablet; coffee = cup; sport = bobbing with elastic band; cards = seated lower with cards;
sleep = lying down with strap; round = looks around between patrol points.

Readable state exposed by `CrewMember`: `Position`, `CurrentActivity`, `Phase`, `CurrentPoiId`, `NextPoiId`, `NextActivity`,
`IsPreparingToLeave`, `SecondsUntilDeparture`, `IsMoving`, `IsGreeting`. Events: `ActivityChanged`, `DepartureAnnounced`, `Greeted`.

## Casual greeting (twist)

- Before `greeting.stealthUntilSeconds` (300 s, during the pause of shift 2) the stealth beginning is on: nobody greets the glue, even in the open.
- After that, when the glue is in the open (`GluePresence.isInTheOpen`) within `noticeRadius` (4 m) of a crew member for `noticeSeconds` (1.5 s),
  the planned first greeter greets it: Idris if he notices it, otherwise the nearest member who does.
- The greeting: the astronaut turns toward the glue, looks down at it and waves casually with one arm for 3 s; the floor ring turns aqua-mint.
- Afterwards, any crew member greets the glue casually again when it is in the open nearby, at most once per `repeatCooldownSeconds` (25 s).
- The glue controller (another task) sets `GluePresence.isInTheOpen` to false when the glue is hidden or camouflaged.

## Coordinates

Level design frame: +X length, +Y bay, +Z up. Unity frame: X = x, Y = z (up), Z = y. POIs are placed on the floor at the
zones of section 5 of the level design. Bunks are not placed by the level design; their dummy positions near the living corner
are placeholders.

## Run

Open `Assets/Scenes/CrewRoutineTest.unity` and press Play. Rebuild the asset and scene if needed:

```
Unity.exe -batchmode -quit -projectPath <Unity folder> -executeMethod CrewTestSceneBuilder.Build -logFile Logs/crew-build.log
```

Automatic check (report in `Library/CrewCheck/crew-check-report.txt`, exit code 0 = pass):

```
Unity.exe -batchmode -projectPath <Unity folder> -executeMethod CrewCheckLauncher.Run -crewCheck -logFile Logs/crew-check.log
```

## Verification done

- Compile: no error, no warning in the crew scripts.
- Automatic check, board time ×6, full 720 s: **PASS**.
  - Each astronaut starts at its first scheduled place and reaches the activity and POI of every block.
  - 4 departure tells per astronaut for 4 changes of place each.
  - Glue placed in the open next to Soo-jin during shift 1: no greeting.
  - Glue placed in the open near the sport area at board time 300: Idris greets at 301.5; one later casual greeting by Idris at 326.5.
- Not checked here: look of the final astronaut models and animations (placeholders only), integration with the refuge system, headset run.
