# DuoCam Studio

Windows 11 desktop application for combining two independently selectable camera sources into one composed video output.

## Target
- .NET 8 / WPF desktop UI
- OpenCV-based camera discovery and preview
- Two independent camera inputs; no fixed camera models
- Live layout selection: Picture-in-Picture, Side-by-Side, Split 70/30, Camera 1, Camera 2, and Swap
- 1920x1080 composition target at 60 FPS
- No audio
- Device reconnect detection and saved configuration

## Build
Open DuoCamStudio.sln in Visual Studio 2022 (or later) on Windows 11 with the .NET 8 desktop development workload.

```powershell
dotnet restore DuoCamStudio.sln
dotnet build DuoCamStudio.sln -c Release
```

## Current implementation status
The initial repository foundation includes the WPF application, generic camera-index discovery, independent source selection, live preview/composition, layout controls, and persisted preferences.

**Virtual camera output is not yet implemented.** It requires a Windows Media Foundation virtual-camera source/registration component and installation/signing considerations. The app must not report a virtual camera as available until that native component is integrated and verified on Windows.

## Project structure
- src/DuoCamStudio.App — WPF application
- .github/workflows/windows-build.yml — Windows CI build

## Notes
Camera enumeration is best-effort and probes DirectShow/OpenCV device indices. Some capture devices expose only a subset of their advertised modes; actual supported modes are validated when opening the device. Camera names and available modes depend on the Windows capture stack and installed drivers.