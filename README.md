# DuoCam Studio

Windows 11 desktop application for combining two independently selectable camera sources into one composed video output.

## Target
- .NET 8 / WPF desktop UI
- OpenCV-based camera discovery and preview
- Two independent camera inputs; no fixed camera models
- Live layout selection: Picture-in-Picture, Side-by-Side, Split 70/30, Camera 1, Camera 2, and Swap
- 1920x1080 composition target at 60 FPS
- No audio
- Saved configuration

## Demo mode (no webcams required)
The source selectors include two built-in synthetic sources:
- **Demo · Color bars** — static broadcast color bars with a DuoCam test slate.
- **Demo · Moving target** — animated target and grid for checking motion and preview updates.

Select either demo source independently for Camera 1 and Camera 2. You can use the two different demos together, or select the same demo in both slots. All six composition layouts can be tested without connecting physical cameras.

The demo sources are generated locally by OpenCV; they do not require internet access once the application is installed. The displayed FPS is the observed preview rate, not a guarantee of 60 FPS.

## Windows installer

GitHub Actions builds a **self-contained Windows x64 installer** named `DuoCamStudio-Setup-1.0.0-win-x64.exe`. It bundles the .NET 8 runtime and the application's managed/native dependencies, so the target PC does not need a separate .NET installation or Visual Studio.

To download it, open the repository's **Actions** tab, select the latest successful **Windows build and installer** run, then download the `DuoCamStudio-Setup-win-x64` artifact. Run the setup on Windows 10/11 x64. A portable self-contained build is also produced.

The installer currently installs the DuoCam desktop application and its dependencies. It does **not** install a selectable virtual webcam yet: the Media Foundation virtual-camera source is still pending (see output pipeline status below).

## Build from source

Open DuoCamStudio.sln in Visual Studio 2022 (or later) on Windows with the .NET 8 desktop development workload.

```powershell
dotnet restore DuoCamStudio.sln
dotnet build DuoCamStudio.sln -c Release
```

## Current implementation status
The WPF application includes generic camera-index discovery, independent source selection, built-in demo sources, live preview/composition, layout controls, and persisted preferences.

### Output pipeline status

The app now publishes each composed 1920x1080 BGR24 frame to a named Windows memory-mapped channel (`Local\\DuoCamStudio.VideoFrame.v1`) using a two-slot latest-frame buffer. The publisher runs directly from the OpenCV composition path, before WPF preview conversion. It intentionally drops stale frames rather than queueing them.

**The Windows Media Foundation virtual-camera source is still pending.** The shared-memory bridge alone is not a selectable webcam device. The remaining work is to integrate a Media Foundation COM media source that reads this channel, register its COM host (administrator access is required on Windows 11), start/stop the virtual camera from DuoCam, and verify it in vMix/OBS on a Windows machine. No hardware or vMix/OBS test has been claimed.

## Project structure
- src/DuoCamStudio.App — WPF application
- .github/workflows/windows-build.yml — Windows CI build

## Notes
Camera enumeration is best-effort and probes DirectShow/OpenCV device indices. Some capture devices expose only a subset of their advertised modes; actual supported modes are validated when opening the device. Camera names and available modes depend on the Windows capture stack and installed drivers.
