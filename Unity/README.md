
# Station Invaders — Unity 6 project

Unity 6000.3.31f1 (Unity 6.3), URP template, Universal Render Pipeline 17.3.
PICO XR SDK `com.bytedance.pico.xr` 6.3.2, pulled from `https://github.com/Pico-Developer/PICO-Unity-SDK.git?path=/XR` (see `Packages/manifest.json`). The SDK itself is not vendored: its licence is proprietary to PICO.

## Project setup (Android / PICO OS 6)

- Build target Android, application entry **Activity** (the PICO SDK rejects GameActivity).
- IL2CPP, ARM64, minimum API 29, target API automatic, Vulkan, linear colour space.
- XR Plug-in Management: PICO loader (`ByteDance.PICO.XR.PXR_Loader`) on Android, initialised on start.
- PICO settings registered as the `ByteDance.PICO.XR.Settings` config object (`Assets/XR/Settings/PXR_Settings.asset`). Without it the PICO build processors throw NullReferenceException and the APK loses its PICO manifest entries.
- Android quality level: **Mobile** (mobile URP asset).
- 1 unit = 1 metre (Unity default).

## Two-hand locomotion

Aim both controllers at surfaces and hold both triggers until the tendons attach. Draw the controllers back up to 24 cm, then release both triggers together (140 ms tolerance). For seated play the left stick sets direction and extension. The right stick sets elevation and turn. The beads forecast first contact. Hold one trigger after releasing the other to cancel. A fires a loaded sling and inflates an acquired bladder. Keep A held on the thermal to ride its plume. A single hand can manipulate equipment without launching. On desktop, hold both mouse buttons and select a short or long draw with W or S.

The two campaign rehearsals feed paired controller samples through ReadXR, use different arc heights and reach R-12 by lift or chemical thrust. The archived walking tape only reconstructs the earlier exposure failure on CPU. The sling check exercises fixed geometry with the runtime sweep, draw equations and foam solver. Tracked hand feel and comfort require a headset.

## Local art and campaign checks

Pip and both sweepers load the PBR fittings exported from their local GLB and measurement JSON pairs. The station prefab keeps the gameplay pivots. The export records the source and output hashes in `LevelDesign/Terminus/station-robots.json`. Use the regular catalogue export below, or add `--robots-only` to refresh just those pairs.

The player and R-12 cultures share the GLB-derived contour profile and a separate inner mesh. The headset excludes the player's nucleus from the inside view. The exterior art probe uses a fixed camera and the impact speed of a 1.46 m fall. FoamReview shows rest, first contact and two stages of recovery one simulation second apart. These are controlled poses. Campaign shots show the actual sling from inside the gel.

Regenerate the metre-scale deck material with `node ../LevelDesign/Terminus/deck-finish.cjs` followed by `node ../LevelDesign/Terminus/fit-catalog.cjs ../../../.. --local-only`. Six existing floor meshes retain their collision and bevels. Check the Art completion event for all six panels and eight neutral robot texture bindings.

Before choosing the campaign preview, preserve the previous eye PNGs in a separate directory. After shutdown, run `node ../QA/station-comparison.cjs Logs/StationPico/Before-2485112` with the desired baseline directory. The top row shows the old frames, the bottom row shows the new ones. The review checks the current preview timestamp to reject stale files.

Station fittings store GLB dimensions in metres before instancing. A fitted footprint may specify a longest side in metres under the bay, or in tracking units under a tracked prop. The bay applies LabHabitat.Units once. The GLB adapter converts glTF handedness and keeps a floor pivot in the manifest. It supports static triangles with normals and UV0. Material masks store metal in red, ambient occlusion in green and smoothness in alpha. A missing AO map defaults to unoccluded. The mobile copies of the maps are at most 1024 pixels per side.

From this directory, install the local reader with npm.cmd install --prefix Logs/Fitting --no-save @gltf-transform/core@4 sharp@0.34.5. To refresh source assets, run node ../LevelDesign/Terminus/fit-catalog.cjs ../../../.. and python ../Blender/station_wear.py ../../../.. with NumPy and Pillow. The garment export requires the two local crew files.

Run the light checks before acquiring the heavy lock.

~~~powershell
node ../QA/station-art.cjs
pwsh -File ../QA/Test-StationMembrane.ps1
pwsh -File ../QA/Test-StationSling.ps1
pwsh -File ../QA/Test-StationCampaign.ps1
pwsh -File ../QA/Test-StationScripts.ps1
pwsh -File ../QA/Test-MeridianBudgetBatches.ps1
~~~

The C# check reuses references from an earlier Android build. The campaign check reconstructs the exposed lane from recorded contacts at 30 Hz and runs selected production rules against a limited collision fixture. Its reserve and jet flight are predictions. An occupied tray, crew timing or different launch pose can change the outcome in the live scene.

For the final session run ./Play-MeridianPico.ps1 -BuildPreview -Campaign inside the studio heavy lock. The isolated preview uses separate processes for the in-station lighting reference, service lift rescue, Continue and jet rescue. Camera poses are confined to the art probe. Campaign tests feed synthetic controller samples through the normal input decoder. Check the complete events, save sequence and process IDs in Logs/StationPico. StationPico.png and CrewKit.png are contact sheets of left-eye Art captures. The art report records image hashes and the fraction of near-white pixels. Inspect the faces, fabric and highlights visually before accepting the result.

## Play GlueLab on the PICO emulator

From this folder, with the PICO CLI and Android platform tools on PATH, run

~~~powershell
pwsh -File ./Play-MeridianPico.ps1 -BuildPreview -Measure
~~~

The build needs both local crew animation files (`Assets/Art/TerminusCrew/F.bytes` and `M.bytes`). Close any running preview first and leave only the target emulator connected to ADB. The command builds and verifies the preview, starts the emulator, updates only the preview package, checks stereo arrival, taps the right trigger and records two ten-second performance samples. Screenshots and logs go to `Logs/StationPico/`.

Omit `-Measure` to stay at the title for manual play. Use `-UpdatePreview` instead of `-BuildPreview` to verify and install the existing preview APK. [PicoBuild.json](PicoBuild.json) defines the production, preview and automated route packages.

### VR comfort

On first launch, tap the main trigger to cycle through snap turns (15, 30 or 45 degrees) and smooth turning. Hold for one second, release, then tap to toggle reduced motion. Hold again to save. From the title, hold the same trigger to reopen Settings. A short tap starts or continues play.

A snap turns once per tilt. Center the stick before turning again. Reduced motion halves the maximum smooth turn speed and automatic camera rotation speed. Head tracking stays live. Preferences are independent of campaign saves. The scripted Trial routes retain their original smooth steering.

### Campaign and Continue

In the standalone preview or production build, use the main trigger to start or continue. The title shows the saved day and deck. Hold A (X with only the left controller) for 1.2 seconds to replace an existing campaign. The prologue also starts a fresh campaign. The lab and crew shortcuts leave campaign saves alone.

The game keeps two generations in its app data. It saves at the start, on objective changes, every 15 seconds of station time, and on application pause, focus loss or quit. Continue returns to the last fixed refuge recorded for the current deck, or its starting point. Temporary effects, moving shelters, rides and crew interactions reset. Comfort preferences, field notes and achievements stay separate. Editor and automated route builds skip campaign storage.

Use `-Restart` with the preview command to test a forced exit and controller-driven Continue. On first setup the restart test changes both comfort options. On subsequent runs it opens Settings and keeps the existing choices. It checks the new process against the selected options, saved sequence, time and refuge. It updates the isolated preview save.

### Pausing in VR

During play press Menu or press A and B together (X and Y with only the left controller). The stick moves between entries. A selects and B goes back. With one trigger, tap to move down and hold for one second to select. Release the controls before resuming.

Save records the current campaign at its last fixed refuge. Load asks before discarding later progress. Settings opens the same comfort controls as the title. Main Menu and Quit ask for confirmation and save an active campaign before leaving. The lab and observation shortcuts cannot replace the campaign save.

### Reading the crew

Each suit carries a CP-01. Watch for light at the chest and matching arcs at the wearer's feet. Three quick pulses signal station equipment or an upcoming duty change. Two spaced pulses signal Pip (CP-04). The wearer looks down briefly, giving the gel a chance to move. A crew member already handling a sample keeps hold of it.

- Use the floor pad beside Bromo to draw Idris toward the pad and racks. Charging an empty salt film at the garden coil can distract the nearby gardener.
- On the lower deck, use B (Y with just the left controller) on the floor within sight of Pip's glowing ring. Move away while the nearest available crew member checks the ping location. The ring goes dark during recharge. Pip provides no biological shelter.

[StationSignals.json](Assets/Resources/StationSignals.json) sets the gameplay distances and timings. The catalogue identifies the personal Comp (CP-01) and Guardian (CP-04). The station's notification access is local to this game.

Add `-Integration` to the preview build command for a restart, Pause and Comp test in the same emulator session. The preview maps a gameplay trigger to Menu for this test because the emulator CLI only sends trigger presses. The separate signal exercise selects the lab shortcut, simulates two Use presses and stages the second position beside the Bromo pad. Normal crew movement, perception and notifications run in both exercises.

## Compare crew detail on the PICO emulator

Use one Trial APK for both passes. Start with the emulator running and the QA app closed. From this folder run

~~~powershell
pwsh -File ./Build-MeridianPico.ps1 -Action Trial
pwsh -File ../QA/Test-MeridianRoute.ps1 -Install -Solo -ReleaseLift -ProfileCrew Full
~~~

Close the QA app after the verdict. Repeat the route with `-ProfileCrew Auto` and omit `-Install`. To check for warm-up effects, repeat in reverse order. Pass the printed evidence folders to `node ../QA/Compare-MeridianCrew.js <Full-folder> <Auto-folder>` in any order. It accepts multiple pairs.

Full keeps the original crew meshes. Auto uses the game's distance rules. The comparison checks the input, route events, stereo resolution and consecutive Halden ticks. Frame intervals run from one Update to the next in wall time. Unity's thread and GPU counters arrive later and can be unavailable. Blank counters cannot establish where a stall occurred. Emulator results need confirmation on hardware.

## Check hull visibility and timing

From this folder, run `pwsh -File ../QA/Test-MeridianBudgetDeck.ps1` to check hull winding, stereo margins, rail transitions and pressure-wall coverage against the exported meshes.

For an emulator comparison, use the same Trial setup with `-Solo -ReleaseLift -CompareHull`. Run `node ../QA/Compare-MeridianCrew.js <route-folder>` with that single folder. Crew detail stays automatic. Each 240-frame cycle uses four 60-frame blocks with hull filtering on, off, off and on. The report excludes incomplete cycles and the first six frames of each block. These are adjacent views, so compare timing trends across the whole route.

Use `pwsh -File ../QA/Test-MeridianBudget.ps1 -Trace <route-folder>/Run.log -RequireHullSavings` to check the entry and lift counts. The lift must save at least 25,000 visible mesh triangles beyond the existing rail reduction. The counts come from mesh index buffers. They do not measure GPU workload.

## Check the view from the Halden lift

Run `pwsh -File ../QA/Test-MeridianBudgetBatches.ps1` to regenerate the atrium ribs, terraces and core samples in memory. The check projects every omitted triangle onto the opaque pressure wall from the limits of the stereo viewing area. It also checks the doorway dimensions and the switch back to full detail.

On a completed Trial replay with `-Solo -ReleaseLift`, run `pwsh -File ../QA/Test-MeridianBudget.ps1 -Trace <route-folder>/Run.log -RequireApertureSavings`. This checks the upper lift sample and restoration after descent. Use a separate replay with `-Capture` to inspect the doorway and upper deck.

## Historical boot test scene

`Assets/Scenes/BootTest.unity`: ground plane, orange 0.5 m cube 2 m ahead, directional light, and `XR Origin (PICO)` (floor tracking origin, `TrackedPoseDriver` on the camera, `PXR_Manager`).

`Assets/Editor/BootTestSetup.cs` rebuilds this configuration and the scene, and builds the APK:

```
Unity.exe -batchmode -nographics -quit -projectPath <this folder> -executeMethod BootTestSetup.Configure -logFile Logs/configure.log
Unity.exe -batchmode -nographics -quit -projectPath <this folder> -executeMethod BootTestSetup.BuildAndroid -logFile Logs/build-boottest.log
```

The APK is written to `Builds/BootTest.apk` (ignored by git).

The boot test uses the production identifier. Installing it over the game can replace the production app.
