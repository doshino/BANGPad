<p align="center">
  <img src="Assets/BANGPad.png" width="160" alt="BANGPad logo">
</p>

<h1 align="center">BANGPad</h1>

<p align="center"><strong>Precision without compromise.</strong></p>
<p align="center">Advanced controller customization and low-latency virtual controller software for Windows.</p>

<p align="center">
  <a href="#features"><img src="https://img.shields.io/badge/Features-C62828?style=flat-square" alt="Features"></a>
  <a href="#screenshots"><img src="https://img.shields.io/badge/Gallery-333333?style=flat-square" alt="Gallery"></a>
  <a href="#supported-controllers"><img src="https://img.shields.io/badge/Compatibility-333333?style=flat-square" alt="Compatibility"></a>
  <a href="#building-from-source"><img src="https://img.shields.io/badge/Build_from_source-333333?style=flat-square" alt="Build from source"></a>
</p>

<p align="center">
  <a href="https://github.com/Doshino/BANGPad/releases"><img src="https://img.shields.io/badge/version-0.4.0%20Beta-C62828?style=flat-square" alt="Version"></a>
  <img src="https://img.shields.io/github/downloads/Doshino/BANGPad/total?color=333333&amp;style=flat-square" alt="Downloads">
  <img src="https://img.shields.io/badge/platform-Windows%20x64-333333?style=flat-square" alt="Windows x64">
  <img src="https://img.shields.io/badge/.NET-10-333333?style=flat-square" alt=".NET 10">
  <a href="https://discord.gg/My2Dyr3SbV"><img src="https://img.shields.io/badge/Discord-Community-5865F2?logo=discord&amp;logoColor=white&amp;style=flat-square" alt="Discord community"></a>
</p>

## Download — 0.4.0 Beta

<p align="center">
  <a href="https://github.com/Doshino/BANGPad/releases/download/v0.4.0-beta/BANGPad-Setup-0.4.0-Beta.exe"><img src="https://img.shields.io/badge/Download_Installer-C62828?style=for-the-badge" alt="Download Installer"></a>
  <a href="https://github.com/Doshino/BANGPad/releases/download/v0.4.0-beta/BANGPad-Portable-0.4.0-Beta.zip"><img src="https://img.shields.io/badge/Download_Portable-333333?style=for-the-badge" alt="Download Portable"></a>
</p>

| Installer | Portable |
|---|---|
| Run the setup executable | Extract the entire ZIP and run `BANGPad.exe` |
| Settings in `%LOCALAPPDATA%/BANGPad` | Settings in the local `Data` folder |
| Windows shortcuts and uninstaller | No application installation required |

Both editions include the .NET 10 runtime. Windows x64 and administrator permissions are required. HIDMaestro and HidHide are needed for virtual output and physical device hiding; optional PS3 drivers depend on the device. First Launch Setup guides dependency installation and personalization.

Keep `portable.flag` beside the portable executable and preserve `Data` when moving or updating it. Do not run both editions simultaneously. The installer is unsigned and Windows may display a warning.

<p align="center"><a href="https://github.com/Doshino/BANGPad/releases/tag/v0.4.0-beta"><img src="https://img.shields.io/badge/Release_notes_%26_SHA--256-333333?style=flat-square&amp;logo=github&amp;logoColor=white" alt="Release notes & SHA-256"></a></p>

Automatic update checking is planned for a future release.

<p align="center"><img src="docs/images/dashboard.png" width="100%" alt="BANGPad 0.4.0 Beta — Crimson dashboard"></p>

## Overview

BANGPad (formerly StickLab X) is a controller input customization tool designed
for players who demand greater precision, flexibility,
and minimal processing overhead.

Unlike traditional deadzone tools, BANGPad provides
independent directional deadzones, customizable input
geometry, response curves, and real-time input visualization.

The application processes physical controller input and
forwards the modified reports through a virtual controller
using HIDMaestro.

A modular controller adapter architecture separates device-specific
report handling from calibration and deadzone processing.

## What's new in 0.4.0 Beta

- First Launch Setup with driver detection and guided personalization.
- Button Mapping and Bind Studio.
- Windows installer and self-contained portable distribution.
- Independent portable settings, profiles and calibration storage.
- Unified release builder with SHA-256 checksums.
- 142/142 self-tests and 22/22 portable functional checks passed locally.

## Highlights from 0.3.0

- Integrated dashboard, collapsible navigation and unified Start/Stop controls.
- Shape Studio: custom outer boundaries with eight directional radii, draggable handles, symmetric editing and five presets.
- Redesigned profiles with search, favorites, presets, quick switching and undo/redo.
- Controller management with automatic connection, reconnection and remembered device preferences.
- Application settings for startup, tray behavior, visualization and update preferences.
- Eight built-in color themes, custom HEX/RGB accent picker, Dark/Light modes and interface scaling.
- Dynamic logo recoloring that retains the original texture and transparency.
- Redesigned analytics, settings and numeric controls.

<a href="CHANGELOG.md"><img src="https://img.shields.io/badge/Full_changelog-333333?style=flat-square" alt="Full changelog"></a>

## Features

| Input customization | Controller management |
|---|---|
| Directional deadzones and custom shapes | Physical and virtual controller selection |
| Independent stick calibration and response curves | Profiles, presets and JSON import/export |
| Trigger tuning and stick clean-up controls | Button Mapping and offline-training Bind Studio |
| Live input visualization | Performance history and CSV export |

### Button Mapping & Bind Studio

- Map, swap, disable and restore supported buttons, with undo/redo and live input preview.
- Configure presets and custom sequences for offline training. Follow the rules of any game or platform you use.
- Virtual output is required for mapped output.


### Precision Tuning

- Independent left and right stick configuration.
- Directional deadzones.
- Asymmetric axis configuration.
- Independent upper, lower, left, and right adjustments.
- Directional Hard Snap.
- Customizable outer deadzone threshold.
- Adjustable response curves.
- Save and load named configuration profiles.

### Inner Deadzone Shapes

- Disabled
- Circular
- Square
- Cross
- X Shape

### Outer Shapes

- Default
- Circular
- Square
- Custom (Circle, Square, Octagon, Diamond, Cross presets and editable radii)

### Real-Time Visualization

- Raw controller input.
- Modified controller output.
- Directional deadzone visualization.
- Independent stick visualization.
- Immediate configuration feedback.

### Analog Stick Calibration

- Independent left and right stick calibration.
- Center offset correction and radial range normalization.
- 360-degree mapping across 36 angular sectors.
- Persistent calibration settings and optional activation.
- Side-by-side physical and calibrated input visualization.
- Independent circularity test with before/after radial error measurements.
- Software-only correction; no controller firmware modifications.

### Custom Response Curve Editor

- Interactive graph with three vertically draggable control points at 25%, 50%, and 75% input.
- Exponent mode (0.2–3.0), Linear, Precision, Aggressive, and Custom options.
- Smooth monotonic cubic interpolation with fixed endpoints at 0% and 100%.
- Independent response curves for each stick.
- Live preview, raw input and final output magnitude readouts.
- Apply or cancel changes without restarting virtual output.
- Curve settings saved and exported with named profiles.
- Backward compatibility with exponent-only profiles.
- Precomputed lookup table (LUT) with 1,025 samples per custom curve.

### Advanced Profile Management

- Search, favorites, factory presets, quick profile selector and session undo/redo.

- Create, rename, duplicate, and delete named profiles.
- Independent left and right stick tuning in each profile.
- Import and export individual profiles as JSON.
- Switch profiles without restarting virtual output.
- Active profile indicator and unsaved-change detection.
- Save, discard, or cancel when switching profiles or closing the application with unsaved changes.
- Restore the last active saved profile at startup.
- Automatic Default profile creation and legacy profile migration on first initialization.
- Calibration remains independent of tuning profiles.

### Virtual Controller

- HIDMaestro integration.
- Adapter-specific virtual controller output, including DualShock 4 and Xbox 360-compatible profiles.
- Automatic HidHide configuration.
- Physical controller hiding.
- Automatic visibility restoration on normal shutdown.
- Virtual output toggle.
- Preservation of non-stick input report data.

### Performance Monitoring

- Physical polling rate.
- Virtual report submission rate.
- Engine processing time.
- HID submission time.
- Internal processing time.
- P95 and P99 statistics.
- Report interval jitter.
- Invalid report counter.
- Submission error counter.

### Performance History & Analytics

- Live historical charts for physical report rate, internal processing time, and report interval jitter.
- Selectable 30-second, 1-minute, and 5-minute viewing ranges.
- Historical snapshots sampled approximately every 250 ms, with chart refreshes every 500 ms.
- Background collection while the analytics window is closed.
- Session report counters, sampled-window averages, and observed processing peaks.
- Pause and resume visualization without stopping collection or virtual output.
- Reset analytics history and session statistics independently of input processing.
- CSV export of retained snapshots, including connection state, virtual submission rate, timing percentiles, and error counters.
- Bounded in-memory history: up to five minutes and 1,201 snapshots.

## Screenshots

<p align="center"><strong>Precision in every detail.</strong></p>
<p align="center">Explore the BANGPad 0.4.0 Beta interface — from analog tuning to controller management and personalization.</p>
<p align="center"><sub>Expand a category below and select any screenshot to view it at full resolution.</sub></p>

<details>
<summary><strong>01 — Dashboard, Controllers & Profiles</strong></summary>

<p align="center"><em>Explore the main interface, connected devices and virtual output.</em></p>

<table>
  <tr>
    <td align="center" width="50%">
      <a href="docs/images/dashboard-light.png"><img src="docs/images/dashboard-light.png" width="100%" alt="Light Dashboard"></a><br>
      <strong>Light Dashboard</strong><br>
      <sub>A clean alternative to the signature Crimson Dark interface.</sub>
    </td>
    <td align="center" width="50%">
      <a href="docs/images/controllers.png"><img src="docs/images/controllers.png" width="100%" alt="Controller Management"></a><br>
      <strong>Controller Management</strong><br>
      <sub>Connected devices and independent controller sessions.</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <a href="docs/images/profiles.png"><img src="docs/images/profiles.png" width="100%" alt="Profiles & Presets"></a><br>
      <strong>Profiles & Presets</strong><br>
      <sub>Organize and switch between saved configurations.</sub>
    </td>
    <td align="center" width="50%">
      <a href="docs/images/virtual-output.png"><img src="docs/images/virtual-output.png" width="100%" alt="Virtual Output"></a><br>
      <strong>Virtual Output</strong><br>
      <sub>DualSense virtual controller recognized by Windows.</sub>
    </td>
  </tr>
</table>

</details>

<details>
<summary><strong>02 — Precision Tuning & Calibration</strong></summary>

<p align="center"><em>Fine-tune analog input, geometry and response.</em></p>

<table>
  <tr>
    <td align="center" width="50%">
      <a href="docs/images/precision-tuning.png"><img src="docs/images/precision-tuning.png" width="100%" alt="Precision Tuning"></a><br>
      <strong>Precision Tuning</strong><br>
      <sub>Independent directional stick adjustments.</sub>
    </td>
    <td align="center" width="50%">
      <a href="docs/images/custom-shape.png"><img src="docs/images/custom-shape.png" width="100%" alt="Shape Studio"></a><br>
      <strong>Shape Studio</strong><br>
      <sub>Custom outer boundaries with editable directional radii.</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <a href="docs/images/response-curve.png"><img src="docs/images/response-curve.png" width="100%" alt="Response Curve"></a><br>
      <strong>Response Curve</strong><br>
      <sub>Adjust the relationship between input and output magnitude.</sub>
    </td>
    <td align="center" width="50%">
      <a href="docs/images/calibration.png"><img src="docs/images/calibration.png" width="100%" alt="Stick Calibration"></a><br>
      <strong>Stick Calibration</strong><br>
      <sub>Center and radial calibration for both analog sticks.</sub>
    </td>
  </tr>
</table>

</details>

<details>
<summary><strong>03 — Button Mapping, Bind Studio & Analytics</strong></summary>

<p align="center"><em>Customize supported inputs and inspect live performance.</em></p>

<table>
  <tr>
    <td align="center" width="50%">
      <a href="docs/images/button-mapping.png"><img src="docs/images/button-mapping.png" width="100%" alt="Button Mapping"></a><br>
      <strong>Button Mapping</strong><br>
      <sub>Visual button remapping and input feedback.</sub>
    </td>
    <td align="center" width="50%">
      <a href="docs/images/bind-studio.png"><img src="docs/images/bind-studio.png" width="100%" alt="Bind Studio"></a><br>
      <strong>Bind Studio</strong><br>
      <sub>Configurable sequences and offline-training presets.</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%" colspan="2">
      <a href="docs/images/performance.png"><img src="docs/images/performance.png" width="65%" alt="Performance Analytics"></a><br>
      <strong>Performance Analytics</strong><br>
      <sub>Live report rate, processing time and jitter history.</sub>
    </td>
  </tr>
</table>

</details>

<details>
<summary><strong>04 — Appearance, Settings & First Launch</strong></summary>

<p align="center"><em>Personalize the experience and configure the application.</em></p>

<table>
  <tr>
    <td align="center" width="50%">
      <a href="docs/images/settings.png"><img src="docs/images/settings.png" width="100%" alt="General Settings"></a><br>
      <strong>General Settings</strong><br>
      <sub>Application behavior and startup preferences.</sub>
    </td>
    <td align="center" width="50%">
      <a href="docs/images/appearance.png"><img src="docs/images/appearance.png" width="100%" alt="Appearance"></a><br>
      <strong>Appearance</strong><br>
      <sub>Built-in themes and interface personalization.</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <a href="docs/images/custom-color.png"><img src="docs/images/custom-color.png" width="100%" alt="Custom Accent"></a><br>
      <strong>Custom Accent</strong><br>
      <sub>Fine-grained color selection using RGB values.</sub>
    </td>
    <td align="center" width="50%">
      <a href="docs/images/about.png"><img src="docs/images/about.png" width="100%" alt="About BANGPad"></a><br>
      <strong>About BANGPad</strong><br>
      <sub>Version, branding and community information.</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%" colspan="2">
      <a href="docs/images/first-launch.png"><img src="docs/images/first-launch.png" width="65%" alt="First Launch Setup"></a><br>
      <strong>First Launch Setup</strong><br>
      <sub>Welcome screen for the guided setup experience.</sub>
    </td>
  </tr>
</table>

</details>

## Performance

The 0.4.0 Beta screenshot shows a physical-only DualShock 4 V2 USB session: 250 Hz physical report rate, 2.66 µs current internal processing mean, 0.042 ms current interval jitter, and zero invalid reports or submission errors in the displayed session. This is a live observation, not a controlled benchmark or end-to-end latency measurement.


The 0.3.0 Alpha 6 HF1 analytics screenshot illustrates physical-only input (virtual output off): 250 Hz, 0.55 µs internal processing mean, 0.021 ms interval jitter, 35,819 reports and zero invalid reports or submission errors. This is a rolling snapshot, not a controlled benchmark or end-to-end latency measurement.

Measured on Alpha 0.0.10 using an original DualShock 4 V2 over USB,
before the HF1 interface refinement.

| Metric | Cal. OFF / Virtual OFF | Cal. ON / Virtual OFF | Cal. OFF / Virtual ON | Cal. ON / Virtual ON |
|---|---:|---:|---:|---:|
| Physical polling rate | 250 Hz | 250 Hz | 250 Hz | 250 Hz |
| Virtual submissions | 0/s | 0/s | 250/s | 250/s |
| Engine + decode | 1.03 µs | 2.58 µs | 0.95 µs | 2.39 µs |
| HID submission | 0.00 µs | 0.00 µs | 8.28 µs | 8.56 µs |
| Internal processing | 1.06 µs | 2.61 µs | 11.22 µs | 12.87 µs |
| P95 | 1.50 µs | 3.80 µs | 14.60 µs | 16.10 µs |
| P99 | 1.70 µs | 4.30 µs | 15.90 µs | 18.20 µs |
| Maximum | 3.80 µs | 5.90 µs | 21.00 µs | 22.50 µs |
| Interval jitter (SD) | 0.029 ms | 0.069 ms | 0.025 ms | 0.027 ms |
| Invalid reports | 0 | 0 | 0 | 0 |
| Submission errors | 0 | 0 | 0 | 0 |

With calibration and virtual output enabled, observed internal processing
was 0.01287 ms. The observed difference with calibration enabled was
1.65 µs in the virtual-output scenario.

Timing statistics use rolling windows of 512 reports. These are internal
application measurements, not end-to-end input latency or measurements of
report delivery to a game. Results may vary by system and configuration.
HF1 retained the calibration algorithm; its active circularity-test UI
has not been separately benchmarked.

Alpha 0.0.11 passed functional validation with approximately 250 Hz physical
report rate, zero invalid reports, and zero submission errors on the tested
setup. Detailed timing benchmarks were not repeated for this release; the
numbers above remain historical Alpha 0.0.10 measurements.

Alpha 0.0.12 also passed functional checks at approximately 250 Hz, with
zero invalid reports and zero submission errors reported during validation.
No new detailed timing benchmark was recorded for the response curve editor;
the LUT's actual processing cost has not been quantified.

Alpha 0.0.13 passed 20/20 functional checks, including live analytics,
CSV export, reconnection, and continued operation at approximately 250 Hz
with zero invalid reports and submission errors reported during validation.
The existing HID loop and rolling performance monitor were retained.
No separate timing benchmark was recorded for the analytics UI.

Session averages in Analytics are averages of sampled rolling windows,
not exact per-report session averages. Observed peaks are maxima from
sampled windows. Counters are accumulated from periodic observations;
very rapid counter resets between samples may not be captured exactly.

## Calibration Results

Example independent circularity measurement from Alpha 0.0.10 HF1,
using the right stick of the tested DualShock 4 V2:

| Metric | Observed result |
|---|---:|
| Physical radial error | 5.85% |
| Calibrated radial error | 0.92% |
| Relative error reduction | 84.27% |

The historical Alpha 0.0.10 HF1 measurement was captured during a test in progress; the current interface screenshot is not that measurement. The left stick had no
rotation samples in this test. These results are specific to the tested
controller and are not a guarantee of identical correction on other devices.
The diagnostic samples the live input through the UI, independently of the
saved calibration samples.

## Supported Controllers


| Controller | Connection | Status |
|---|---|---|
| DualShock 4 V2 | USB / Bluetooth | Physically validated in 0.2.0 development; USB also validated in 0.3.0 development |
| Flydigi Direwolf 2 (Xbox 360 mode) | XInput / USB interface | Physically validated in Alpha 3.2; retest pending |
| DualShock 4 V1 | USB / Bluetooth | Experimental |
| Xbox 360 compatible | USB XInput | Experimental except tested Flydigi |
| Xbox One / Series | USB / wireless | Not confirmed; native detection not guaranteed |
| DualSense / DualSense Edge | USB / Bluetooth | Experimental; simulated reports tested |
| Generic HID | USB / Bluetooth | Experimental; compatible descriptors required |

XInput detection currently targets VID 045E, PID 028E, IG interfaces. Connect only one physical XInput controller; close other virtual controller tools. Native Xbox One/Series and Bluetooth XInput support are not guaranteed. Generic HID requires compatible axes in a single report; this is not universal DirectInput support. Generic devices use Xbox 360 virtual output; Sony Bluetooth devices use corresponding USB virtual profiles. Generic mappings are editable JSON under `%LOCALAPPDATA%\BANGPad\HidMappings`, loaded on reconnect. No force feedback forwarding, adaptive triggers or haptic feedback support. Touchpad and motion forwarding are not physically validated for PS5. Calibration is not bound to a hardware serial; disable or recalibrate when changing controllers. If a crash leaves a device hidden, restore it using HidHide Configuration Client. No clean-machine validation or new controlled latency benchmark has been recorded.

Report issues with controller model, connection, version, reproduction steps, and sanitized logs. Never include personal device identifiers or credentials.

## Architecture

```mermaid
flowchart TD
    A[Physical Controller] --> B[HID / XInput Reader]
    B --> J[Controller Adapter]
    J --> K[Optional Calibration Engine]
    K --> C[BANGPad Deadzone Engine]
    J --> L[Calibration Visualizer]
    K --> L
    C --> R[Response Curve Stage]
    R --> D[Modified HID Report]
    D --> E[HIDMaestro Virtual Controller]
    E --> F[Game]
    R --> G[Real-Time Visualizer]
    B --> H[Performance Monitor]
    D --> H
    H --> U[Performance History]
    U --> V[Analytics Window]
    U --> W[CSV Export]
    I[HidHide Manager] -.-> A
    M[Profile Manager] --> N[Atomic Stick Tuning Pair]
    N --> C
    Q[Response Curve Editor] --> T[Precomputed LUT]
    T --> R
```

Device-specific adapters decode and encode controller reports. Calibration
is applied before deadzones, and can be disabled. Each report uses a single
snapshot of the left and right tuning pair. Profile persistence runs outside
the HID input loop.

The response curve is applied after inner and directional deadzones, outer
shape processing, and outer threshold adjustment. It preserves the direction
of the processed stick vector, using radial magnitude for Circular outer
shape and maximum absolute axis magnitude otherwise.

Custom curves use a 1,025-entry immutable lookup table generated when the
curve is constructed, outside the HID loop. Runtime evaluation uses a table
lookup and linear interpolation. The traditional exponent mode retains its
original calculation. This design aims to limit processing overhead; it is
not a measured latency improvement.

The input processing engine is separated from the graphical
interface and device-hiding operations to minimize
unnecessary overhead.

Performance History reuses the existing rolling snapshots on the UI thread.
The analytics window renders historical data independently of the HID loop.
History is bounded in memory and CSV files are written only on demand.

## Technology Stack

- C#
- .NET 10
- Windows Presentation Foundation (WPF)
- Windows HID API
- XInput 1.4
- Windows SetupAPI
- HIDMaestro
- HidHide

## Requirements

- Compatible Windows operating system.
- .NET 10 SDK for building from source.
- HIDMaestro drivers.
- HIDMaestro.Core.dll.
- HidHide.
- Supported physical controller.
- Administrator privileges.

## Building from Source

Clone the repository:

```powershell
git clone https://github.com/doshino/BANGPad.git
cd BANGPad
```

Place the required HIDMaestro library in:

```text
lib/HIDMaestro.Core.dll
```

The third-party library is not included in this repository.

Install the required HIDMaestro and HidHide drivers
from their respective official distribution sources.

Build the application:

```powershell
dotnet build -c Release
```

Run the executable:

```powershell
.\bin\Release\net10.0-windows\BANGPad.exe
```

Accept the administrator permission request.

## Portable installation

Download the release ZIP, extract the entire folder, install the required HIDMaestro and HidHide drivers from their official sources, and run `BANGPad.exe` with administrator privileges. The self-contained win-x64 package does not require a separate .NET SDK or runtime installation. See `INSTALL.txt` in the portable package.

## Usage

1. Connect a supported controller.
2. Launch BANGPad.
3. Configure the desired deadzones and response curves.
4. Enable Virtual Output.
5. Allow BANGPad to configure HidHide automatically.
6. Launch your game.

Disable Virtual Output to restore normal physical
controller visibility.

### Editing response curves

1. Select **LEFT STICK** or **RIGHT STICK** in the main interface.
2. Open the **Response Curve** tab in Precision Tuning.
3. Choose **Exponent**, **Linear**, **Precision**, **Aggressive**, or **Custom**.
4. Drag the three red control points vertically to customize the response.
5. Observe the live raw input and final output magnitude readouts.
6. Click **Apply** to retain the changes, or **Cancel** to restore the previous curve.
7. Click **Save Profile** to persist the curve in the active profile.

| Option | Behavior |
|---|---|
| Exponent | Traditional adjustable power curve |
| Linear | Proportional magnitude response |
| Precision | Reduced output for small movements |
| Aggressive | Increased output for small movements |
| Custom | User-defined monotonic response |

The Precision and Aggressive presets use interpolated control points rather
than exact power functions. The live readouts show raw physical input and
final processed output, not isolated input and output of the curve stage.
Older profiles without custom curve data retain their exponent behavior.

### Managing profiles

1. Open **Profiles** from the sidebar.
2. Click **New profile** and enter a unique name.
3. Select a profile and click **Activate profile** to apply it to both sticks.
4. Adjust tuning and click **Save Profile** in the main window or **Save active** in the manager to persist changes.
5. Use **Duplicate**, **Rename**, **Delete**, **Import JSON**, or **Export JSON** as needed.

The active profile cannot be deleted until another profile is activated.
An asterisk beside the active profile indicates unsaved changes. The last
saved active profile is restored at startup. Profile activation does not
require restarting the virtual controller.

Existing profiles and calibration files are copied from `%LOCALAPPDATA%/StickLab X` on first use when the corresponding BANGPad file does not exist. Original files are retained.

Profiles and calibration are stored separately (in the installed edition, as shown below; the portable edition uses its local `Data` directory):

```text
%LOCALAPPDATA%/BANGPad/
├── profiles.json
└── calibration.json
```

On first initialization, if no profile store exists, BANGPad creates a
Default profile and imports a valid legacy `profile.json` if found in the
working directory or executable directory. The legacy file is left intact.
Imported profiles require unique names; calibration is not included in
profile exports.

### Analog stick calibration

1. Disable Virtual Output and open **Calibration**.
2. Select the left or right stick and release it completely.
3. Click **Sample center** and wait at least two seconds.
4. Click **Sample rotation** and slowly rotate the stick against its outer gate in both directions.
5. Cover all 36 sectors, then click **Save & apply**.
6. Repeat for the other stick if needed.
7. Enable calibration and use **Start circularity test** to compare physical and corrected input. Rotate slowly and finish the test when sampling is complete.

Calibration is stored separately from tuning settings in
`%LOCALAPPDATA%/BANGPad/calibration.json` (Installer) or `Data/calibration.json` (Portable). The global calibration toggle
can disable correction without deleting saved data. Calibration is not yet
bound to an individual controller serial number.

### Performance Analytics

1. Open **Performance** from the main window.
2. Choose a viewing range: **30 seconds**, **1 minute**, or **5 minutes**.
3. Observe the physical report rate, internal processing mean, and interval jitter charts.
4. Review the session statistics beneath the charts.
5. Use **Pause visualization** or **Resume visualization** to control chart updates.
6. Click **Export CSV** and choose a destination to save the retained history.
7. Use **Reset statistics** to clear the analytics history and restart its session counters.

Collection continues while the analytics window is closed or visualization
is paused. History is stored in RAM and is not restored after restarting
the application. Export before closing if you want to retain the data.
CSV export covers the retained history, not just the selected viewing range
or the entire session. Reset does not reset the underlying HID report loop.

## Project Structure

```text
BANGPad/
├── lib/
│   └── HIDMaestro.Core.dll
├── docs/
│   └── images/
│       ├── logo.png
│       ├── dashboard.png
│       ├── dashboard-light.png
│       ├── custom-shape.png
│       ├── profiles.png
│       ├── controllers.png
│       ├── settings.png
│       ├── appearance.png
│       ├── calibration.png
│       ├── response-curve.png
│       ├── performance.png
│       ├── precision-tuning.png
│       ├── button-mapping.png
│       ├── bind-studio.png
│       ├── virtual-output.png
│       ├── custom-color.png
│       ├── about.png
│       └── first-launch.png
├── Assets/
│   ├── BANGPad.png
│   └── BANGPad.ico
├── AppStorage.cs
├── AppSettings.cs
├── AppTheme.cs
├── SettingsPage.cs
├── ControllerPage.cs
├── CustomShape.cs
├── CustomShapeEditor.cs
├── Controllers/
│   ├── ControllerState.cs
│   ├── ControllerRegistry.cs
│   ├── IControllerAdapter.cs
│   ├── DualShock4Adapter.cs
│   ├── DualShock4BluetoothAdapter.cs
│   ├── DualSenseAdapter.cs
│   ├── XInputAdapter.cs
│   ├── GenericHidAdapter.cs
│   ├── GenericHidMapping.cs
│   ├── IControllerInput.cs
│   ├── HidControllerInput.cs
│   └── ControllerSelfTests.cs
├── Calibration.cs
├── CalibrationWindow.cs
├── Bridge.cs
├── Devices.cs
├── Engine.cs
├── HidHideManager.cs
├── PerformanceHistory.cs
├── PerformanceMonitor.cs
├── PerformanceWindow.cs
├── Profile.cs
├── ProfileManager.cs
├── ProfileWindow.cs
├── Program.cs
├── ResponseCurve.cs
├── ResponseCurveWindow.cs
├── VirtualOutput.cs
├── StickLab.csproj
├── app.manifest
├── .gitignore
└── README.md
```

## Roadmap

- [x] Universal adapter architecture and device selection
- [x] DualShock 4 Bluetooth
- [x] Xbox 360-compatible XInput and virtual output
- [x] Experimental DualSense / Edge and generic HID adapters
- [x] Simulated controller report tests
- [x] Integrated UI, custom shapes, profiles, controller management, settings and themes
- [x] First Launch Setup, button mapping, installer and portable release
- [ ] Automatic update checking
- [ ] Broader physical validation and native Xbox detection
- [ ] End-to-end latency validation
- [ ] Force feedback forwarding
- [ ] Clean-machine installation testing

## Version History

| Version | Description |
|---|---|
| Alpha 0.0.2 | Initial application |
| Alpha 0.0.3 | Physical controller input |
| Alpha 0.0.4 | Directional deadzones and Hard Snap |
| Alpha 0.0.5 | Independent inner and outer shapes |
| Alpha 0.0.6 | HIDMaestro virtual output |
| Alpha 0.0.7 | Automatic HidHide integration |
| Alpha 0.0.8 | Performance monitoring and optimization |
| Alpha 0.0.9 | Modular controller adapter architecture |
| Alpha 0.0.10 | Analog stick calibration system |
| Alpha 0.0.10 HF1 | Calibration UI refinement and circularity diagnostics |
| Alpha 0.0.11 | Advanced profile management and atomic stick tuning updates |
| Alpha 0.0.12 | Interactive response curve editor and precomputed LUT |
| Alpha 0.0.13 | Performance history, session analytics, and CSV export |
| Beta 0.1.0 | BANGPad rebranding, red and black theme, application icon, and settings migration |
| Beta 0.2.0 | Bluetooth, XInput, experimental PS5 and generic HID support |
| Beta 0.3.0 | Integrated UI, Shape Studio, advanced profiles, controller management, settings and themes |
| Beta 0.4.0 | First Launch Setup, button mapping, bindings, installer and portable distribution |

## Development Status

0.4.0 Beta Portable passed 22/22 local functional checks and 142/142 self-tests, including independent storage and generation of both release packages. Clean-machine and broader hardware validation remain outstanding.

The 0.3.0 development build Alpha 6 passed 35/35 local functional checks; HF1 passed 12/12 additional checks with zero build warnings or errors. The portable beta passed 12/12 local functional checks, and the extracted release ZIP passed 8/8 checks. No new controlled timing benchmark was recorded.

BANGPad 0.2.0 Beta is based on Alpha 5, which passed 15/15 functional checks and 15/15 simulated report tests. Flydigi Direwolf 2 passed 24/24 functional checks in Alpha 3.2. Other new devices remain experimental. No new controlled latency benchmark or clean-machine test has been recorded.

Alpha 0.0.10 passed 14/14 functional checks and HF1 passed 13/13
functional checks on the tested DualShock 4 V2 USB setup.

Alpha 0.0.11 passed 19/19 functional checks, covering compilation, profile
creation and management, JSON import/export, independent stick settings,
profile switching with virtual output enabled, unsaved-change detection,
startup restoration, calibration, deadzones, HidHide, report rate, and
report/submission error counters.

Alpha 0.0.12 passed 25/25 functional checks, covering the editor, presets,
custom control points, live preview, apply/cancel, independent stick curves,
profile persistence and compatibility, JSON import/export, virtual output,
calibration, deadzones, HidHide, report rate, and error counters.

Alpha 0.0.13 passed 20/20 functional checks, covering compilation, version
branding, analytics window, live graphs, viewing ranges, session statistics,
CSV export, pause/resume, reset, collection with the window closed,
controller reconnection, virtual output, HidHide, existing tuning features,
report rate, and error counters.

Functional validation is performed for each release. Detailed performance
benchmarks are prioritized for input processing, calibration, HID communication,
virtual output, and beta milestones, or when a regression is suspected.
For Alpha 0.0.12 and Alpha 0.0.13, functional validation was accepted
without additional recorded timing benchmarks.

Some features may be experimental, and controller
compatibility may vary between devices.

If the application terminates unexpectedly, physical
controller visibility may need to be restored manually
through the HidHide Configuration Client.

## Acknowledgments

- HIDMaestro — Virtual controller infrastructure.
- Nefarius HidHide — HID device hiding.
- Microsoft — .NET and WPF.

## License

A project license has not yet been selected.

Third-party components remain subject to their
respective licenses and distribution terms.

## Author

Developed by Doshino.

<a href="https://github.com/doshino"><img src="https://img.shields.io/badge/Doshino_on_GitHub-333333?style=flat-square&amp;logo=github&amp;logoColor=white" alt="Doshino on GitHub"></a>

---

**BANGPad — Precision without compromise.**

## Community

Join the BANGPad Discord server to share feedback, report controller compatibility issues, and discuss presets.

<a href="https://discord.gg/My2Dyr3SbV"><img src="https://img.shields.io/badge/Join_the_community-5865F2?style=for-the-badge&amp;logo=discord&amp;logoColor=white" alt="Join the community"></a>

 When reporting an issue, include the BANGPad version, controller model, connection type, and reproduction steps.

## Building release packages

Install the .NET 10 SDK and Inno Setup 6 or 7 before building release packages. Start with Windows is unavailable in portable mode.

Build both editions with `powershell -ExecutionPolicy Bypass -File .\Installer\Build-Release.ps1`.
