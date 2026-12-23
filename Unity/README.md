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

## Boot test scene

`Assets/Scenes/BootTest.unity`: ground plane, orange 0.5 m cube 2 m ahead, directional light, and `XR Origin (PICO)` (floor tracking origin, `TrackedPoseDriver` on the camera, `PXR_Manager`).

`Assets/Editor/BootTestSetup.cs` rebuilds this configuration and the scene, and builds the APK:

```
Unity.exe -batchmode -nographics -quit -projectPath <this folder> -executeMethod BootTestSetup.Configure -logFile Logs/configure.log
Unity.exe -batchmode -nographics -quit -projectPath <this folder> -executeMethod BootTestSetup.BuildAndroid -logFile Logs/build-boottest.log
```

The APK is written to `Builds/BootTest.apk` (ignored by git).

## Emulator

```
pico-cli emulator start --avd Pico_Emulator_6_3
pico-cli emulator input mode controller_right
pico-cli app install Builds/BootTest.apk --replace
pico-cli app launch com.prophetieproduction.stationinvaders
pico-cli capture screenshot --spatial --size 1920x1080 --out Builds/BootTest-emulator-spatial.png
```

In eye-hand mode the emulator refuses to start the app ("ControllerOnly app: controller paired but not connected"). Switch to controller mode first.
