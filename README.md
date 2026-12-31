# StickLab X

Advanced controller deadzone customization and low-latency
virtual controller software for Windows.

![Version](https://img.shields.io/badge/version-0.0.11--alpha-orange)
![Platform](https://img.shields.io/badge/platform-Windows-blue)
![Language](https://img.shields.io/badge/language-C%23-512BD4)
![Framework](https://img.shields.io/badge/.NET-10-512BD4)
![Status](https://img.shields.io/badge/status-Active%20Development-green)

## Overview

StickLab X is a controller input customization tool designed
for players who demand greater precision, flexibility,
and minimal processing overhead.

Unlike traditional deadzone tools, StickLab X provides
independent directional deadzones, customizable input
geometry, response curves, and real-time input visualization.

The application processes physical controller input and
forwards the modified reports through a virtual controller
using HIDMaestro.

A modular controller adapter architecture separates device-specific
report handling from calibration and deadzone processing.

## Features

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

### Advanced Profile Management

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
- DualShock 4 virtual controller output.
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

## Screenshots

### Main interface

![StickLab X Interface](docs/images/interface.png)

### Analog stick calibration (Alpha 0.0.10 HF1)

![StickLab X Calibration](docs/images/calibration.png)

## Performance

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

## Calibration Results

Example independent circularity measurement from Alpha 0.0.10 HF1,
using the right stick of the tested DualShock 4 V2:

| Metric | Observed result |
|---|---:|
| Physical radial error | 5.85% |
| Calibrated radial error | 0.92% |
| Relative error reduction | 84.27% |

The screenshot captures a test in progress. The left stick had no
rotation samples in this test. These results are specific to the tested
controller and are not a guarantee of identical correction on other devices.
The diagnostic samples the live input through the UI, independently of the
saved calibration samples.

## Supported Controllers

| Controller | Connection | Status |
|---|---|---|
| DualShock 4 V2 | USB | Validated |
| DualShock 4 V1 | USB | Experimental |
| DualShock 4 | Bluetooth | Planned |
| DualSense | USB / Bluetooth | Planned |
| Xbox One | USB / Wireless | Planned |
| Xbox Series X/S | USB / Wireless | Planned |
| Nintendo Switch Pro | USB / Bluetooth | Planned |

## Architecture

```mermaid
flowchart TD
    A[Physical Controller] --> B[HID Input Reader]
    B --> J[Controller Adapter]
    J --> K[Optional Calibration Engine]
    K --> C[StickLab Deadzone Engine]
    J --> L[Calibration Visualizer]
    K --> L
    C --> D[Modified HID Report]
    D --> E[HIDMaestro Virtual Controller]
    E --> F[Game]
    C --> G[Real-Time Visualizer]
    B --> H[Performance Monitor]
    D --> H
    I[HidHide Manager] -.-> A
    M[Profile Manager] --> N[Atomic Stick Tuning Pair]
    N --> C
```

Device-specific adapters decode and encode controller reports. Calibration
is applied before deadzones, and can be disabled. Each report uses a single
snapshot of the left and right tuning pair. Profile persistence runs outside
the HID input loop.

The input processing engine is separated from the graphical
interface and device-hiding operations to minimize
unnecessary overhead.

## Technology Stack

- C#
- .NET 10
- Windows Presentation Foundation (WPF)
- Windows HID API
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
git clone https://github.com/Doshino/StickLab-X.git
cd StickLab-X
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
.\bin\Release\net10.0-windows\StickLab.exe
```

Accept the administrator permission request.

## Usage

1. Connect a supported controller.
2. Launch StickLab X.
3. Configure the desired deadzones and response curves.
4. Enable Virtual Output.
5. Allow StickLab X to configure HidHide automatically.
6. Launch your game.

Disable Virtual Output to restore normal physical
controller visibility.

### Managing profiles

1. Open **Manage Profiles** in the Profiles section.
2. Enter a unique name and click **New from current** to create a profile from the current tuning settings.
3. Select a profile and click **Activate** to apply it to both sticks.
4. Adjust tuning and click **Save Profile** in the main window or **Save active** in the manager to persist changes.
5. Use **Duplicate**, **Rename**, **Delete**, **Import JSON**, or **Export JSON** as needed.

The active profile cannot be deleted until another profile is activated.
An asterisk beside the active profile indicates unsaved changes. The last
saved active profile is restored at startup. Profile activation does not
require restarting the virtual controller.

Profiles and calibration are stored separately:

```text
%LOCALAPPDATA%/StickLab X/
├── profiles.json
└── calibration.json
```

On first initialization, if no profile store exists, StickLab creates a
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
`%LOCALAPPDATA%/StickLab X/calibration.json`. The global calibration toggle
can disable correction without deleting saved data. Calibration is not yet
bound to an individual controller serial number.

## Project Structure

```text
StickLab-X/
├── lib/
│   └── HIDMaestro.Core.dll
├── docs/
│   └── images/
│       ├── interface.png
│       └── calibration.png
├── Controllers/
│   ├── ControllerState.cs
│   ├── ControllerRegistry.cs
│   ├── IControllerAdapter.cs
│   └── DualShock4Adapter.cs
├── Calibration.cs
├── CalibrationWindow.cs
├── Bridge.cs
├── Devices.cs
├── Engine.cs
├── HidHideManager.cs
├── PerformanceMonitor.cs
├── Profile.cs
├── ProfileManager.cs
├── ProfileWindow.cs
├── Program.cs
├── VirtualOutput.cs
├── StickLab.csproj
├── app.manifest
├── .gitignore
└── README.md
```

## Roadmap

Next planned release: Alpha 0.0.12 — Custom Response Curve Editor.

- [x] Physical controller input
- [x] Directional deadzones
- [x] Hard Snap
- [x] Asymmetric axis configuration
- [x] Independent inner and outer shapes
- [x] Real-time input visualization
- [x] HIDMaestro virtual controller
- [x] Automatic HidHide integration
- [x] Performance monitoring
- [x] Modular controller adapter architecture
- [ ] DualSense support
- [ ] Xbox controller support
- [ ] Bluetooth support
- [x] Advanced profile management
- [x] Controller calibration
- [x] Independent circularity diagnostics
- [ ] Custom response curve editor
- [ ] Historical performance graphs
- [ ] End-to-end latency validation
- [ ] Crash recovery
- [ ] Force feedback forwarding
- [ ] Standalone installer
- [ ] Beta release

### Upcoming milestones

| Release | Planned focus |
|---|---|
| Alpha 0.0.12 | Custom Response Curve Editor |
| Alpha 0.0.13 | Performance History & Analytics |
| Alpha 0.0.14 | Crash Recovery & Safety |
| Beta 0.1.0 | First beta release |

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

## Development Status

StickLab X is currently in active alpha development.

Alpha 0.0.10 passed 14/14 functional checks and HF1 passed 13/13
functional checks on the tested DualShock 4 V2 USB setup.

Alpha 0.0.11 passed 19/19 functional checks, covering compilation, profile
creation and management, JSON import/export, independent stick settings,
profile switching with virtual output enabled, unsaved-change detection,
startup restoration, calibration, deadzones, HidHide, report rate, and
report/submission error counters.

Full performance benchmarks are reserved for changes to input processing,
calibration, HID communication, virtual output, and beta milestones, or
when functional checks reveal a performance regression.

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

Developed by [Doshino](https://github.com/Doshino).

---

**StickLab X — Precision without compromise.**