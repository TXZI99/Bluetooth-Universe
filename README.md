# Bluetooth Universe

**A live Windows wallpaper that turns nearby Bluetooth Low Energy signals into an interactive 3D universe.**

[**Download v3.0.0 for Windows x64 (47 MB)**](https://github.com/TXZI99/Bluetooth-Universe/releases/download/v3.0.0/Bluetooth-Universe-V3-Windows.zip) · [All releases](https://github.com/TXZI99/Bluetooth-Universe/releases) · [Quick start](#quick-start) · [Controls](#controls) · [Build from source](#build-from-source)

![Bluetooth Universe in wallpaper mode, with the spiral galaxy on the left, Umbra above it and the rings of Aurelia on the right](docs/screenshots/wallpaper.png)

Press **Ctrl + Space** to leave the desktop and fly through the map. Select a star to see its signal history, zoom in on a planet to inspect a Bluetooth service, or press **B** to orbit the black hole. Press **Esc** to return to your desktop.

## Quick start

You need 64-bit Windows, a Bluetooth LE adapter with a working Windows driver, and a GPU that supports Direct3D 11 compute shaders. The release was tested on Windows 10 with a TP-Link UB500 and a Radeon RX 9060 XT. The **v3 interface is in Turkish**.

1. [Download the Windows ZIP](https://github.com/TXZI99/Bluetooth-Universe/releases/download/v3.0.0/Bluetooth-Universe-V3-Windows.zip) and extract the entire archive.
2. Close any older version from the system tray, then run **`UniverseV3\Bluetooth Universe V3.exe`**. Keep the support files alongside the executable. The app starts `OrbitHost.exe` automatically.
3. Press **Ctrl + Space** or double-click the tray icon. Select a system in **Blackbox** to inspect a live signal.

The packaged app runs without Unity Editor or a separate wallpaper manager. To quit completely, right-click the tray icon and select **Çıkış**.

<details>
<summary>Verify the Windows ZIP with SHA-256</summary>

Run this command in PowerShell from the download folder.

```powershell
Get-FileHash .\Bluetooth-Universe-V3-Windows.zip -Algorithm SHA256
```

Expected SHA-256 for v3.0.0

```text
f58535b04c6391096e3752f67860dd963da1137a8ba029366c7aad7dfb99c8dd
```

</details>

## What you can explore

| On the map | In Blackbox |
| --- | --- |
| **Galaxy** | A group of broadcasts with similar device or service information |
| **Star system** | A detected BLE advertiser, its last appearance and signal strength (RSSI) over time |
| **Planet** | A service UUID from an advertisement or a connected device |
| **Moon** | A GATT characteristic and its value, when the device permits access |

- **Passive discovery.** Read advertised names, service data, company identifiers and transmit power when available. The parser supports 16-, 32- and 128-bit service UUIDs.
- **Optional device inspection.** For a device you own, select **Derin Analiz** and confirm the connection. Blackbox can read supported characteristics and subscribe to notifications, including battery level, heart rate and environmental measurements.
- **Signal history.** Stars fade after 35 seconds without a broadcast. When the same address appears again, its star lights up. Export session records as CSV or JSON from **Gelişmiş görünüm**.
- **Adaptive rendering.** The app targets 30 FPS on the desktop and 60 FPS in exploration mode. Adjust reflections, nebula density, star dust and camera sensitivity under **Ayarlar**.

Map positions are artistic. RSSI does not establish a physical direction or an exact distance. Devices that rotate their BLE addresses can appear as new systems.

## Screenshots

| Aurelia · Ringed gas giant | Umbra · Black hole |
| :---: | :---: |
| [![Aurelia’s cloud bands and ring shadows in orbit view](docs/screenshots/aurelia.png)](docs/screenshots/aurelia.png) | [![Umbra’s curved accretion disk in close-up](docs/screenshots/umbra.png)](docs/screenshots/umbra.png) |

Aurelia and Umbra are permanent landmarks. Dual view keeps both in frame as you orbit. In free flight, a direction marker helps you find Umbra when it moves off-screen or passes behind Aurelia. The light bending and ring shadows are visual approximations.

## Controls

| Input | Action |
| --- | --- |
| <kbd>Ctrl</kbd> + <kbd>Space</kbd> | Toggle exploration mode |
| <kbd>Esc</kbd> | Return to the desktop |
| Left click | Select a labeled object or Blackbox entry |
| Right drag · Middle drag · Wheel | Rotate · Pan · Zoom |
| <kbd>B</kbd> | Focus on Umbra |
| <kbd>R</kbd> | Reset to dual view |
| <kbd>F</kbd> | Toggle free flight |
| <kbd>W</kbd> <kbd>A</kbd> <kbd>S</kbd> <kbd>D</kbd> | Move through space |
| <kbd>Q</kbd> / <kbd>E</kbd> · <kbd>Left Shift</kbd> | Descend / ascend · Accelerate |

## Local data and privacy

The map is stored in SQLite under `%USERPROFILE%\AppData\LocalLow\Astral\Bluetooth Universe V3`. On first launch, V3 can copy the map and local key from an earlier version. Raw advertisements and sensor readings stay in session memory unless you export them. Review exports and diagnostic screenshots before sharing them.

**Esc keeps Bluetooth discovery running.** To end an active GATT session, choose **Analizi durdur**, select another system or quit the app.

## Build from source

The build uses Unity **6000.6.11f1** with Windows x64 Mono support, HDRP **17.6.0**, the .NET Framework 4.x compiler and Windows SDK **10.0.26100.0**. Open `work/Orbit` to inspect the Unity project. Close the editor before running the batch build.

```powershell
git clone https://github.com/TXZI99/Bluetooth-Universe.git
cd Bluetooth-Universe
.\AirTests.ps1
.\Build.ps1
```

The build writes the Windows package to `outputs/UniverseV3`. Use `-Editor` and `-WindowsSdk` with `Build.ps1` to override the defaults. The test script assumes the default Unity installation path.

> [!IMPORTANT]
> The build regenerates `Main.unity`. Save hand-edited scenes under another name before building.

<details>
<summary>Architecture and diagnostic modes</summary>

| Component | Responsibility |
| --- | --- |
| [OrbitHost](work/HostV3.cs) | Windows desktop integration, tray controls, hotkeys, BLE scanning and GATT access |
| [AirPacket](work/Orbit/Assets/AirPacket.cs) | Advertisement parsing and a subset of [Bluetooth SIG assigned numbers](https://www.bluetooth.com/specifications/assigned-numbers/) |
| [Atlas](work/Orbit/Assets/Atlas.cs) | Local map persistence through Windows SQLite |
| [Universe](work/Orbit/Assets/Universe.cs) and [Panel](work/Orbit/Assets/Panel.cs) | Camera movement, selection, rendering and Blackbox |
| [Cosmos](work/Orbit/Assets/Resources/Cosmos.compute) | GPU passes for ray intersections, volumetric gas, particle projection and screen-space reflections |

The project uses a custom compute renderer. Review [OrbitStrip](work/Orbit/Assets/Editor/OrbitStrip.cs) before adding standard HDRP camera effects or new compute shaders.

Run the executable with `-preview` for a standalone window, `-smoke` for a short startup check, `-tour` for a camera and occlusion test, or `-deskcheck` for a desktop transition test. Diagnostic captures under `%TEMP%\Astral\Bluetooth Universe V3\OrbitTestV3` may include nearby broadcasts.

</details>

[User guide in Turkish](Kullanim.md) · [V3 test notes in Turkish](Testler.md)
