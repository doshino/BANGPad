
# StickLab X

Advanced controller deadzone customization and low-latency
virtual controller software for Windows.

![Version](https://img.shields.io/badge/version-0.0.8--alpha-orange)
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

## Features

### Precision Tuning

- Independent left and right stick configuration.
- Directional deadzones.
- Asymmetric axis configuration.
- Independent upper, lower, left, and right adjustments.
- Directional Hard Snap.
- Customizable outer deadzone threshold.
- Adjustable response curves.
- Save and load configuration profiles.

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

## Screenshot

![StickLab X Interface](docs/images/interface.png)

## Performance

Measured on Alpha 0.0.8 using an original
DualShock 4 V2 connected through USB.

| Metric | Virtual OFF | Virtual ON |
|---|---:|---:|
| Physical polling rate | 250 Hz | 250 Hz |
| Virtual submissions | 0/s | 250/s |
| Engine + decode | 0.67 us | 0.56 us |
| HID submission | 0.00 us | 9.64 us |
| Internal processing | 0.71 us | 11.66 us |
| P95 | 1.10 us | 15.60 us |
| P99 | 1.40 us | 20.60 us |
| Maximum | 1.80 us | 35.90 us |
| Interval jitter | 0.038 ms | 0.044 ms |
| Invalid reports | 0 | 0 |
| Submission errors | 0 | 0 |

The observed internal processing time with virtual output
enabled was approximately 0.01166 ms.

These results represent internal application measurements
within the observed sample windows.

They do not represent complete end-to-end input latency
or guarantee identical performance on other systems.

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
    B --> C[StickLab Engine]
    C --> D[Modified HID Report]
    D --> E[HIDMaestro Virtual Controller]
    E --> F[Game]
    C --> G[Real-Time Visualizer]
    B --> H[Performance Monitor]
    D --> H
    I[HidHide Manager] -.-> A
```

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

## Project Structure

```text
StickLab-X/
├── lib/
│   └── HIDMaestro.Core.dll
├── docs/
│   └── images/
├── Bridge.cs
├── Devices.cs
├── Engine.cs
├── HidHideManager.cs
├── PerformanceMonitor.cs
├── Program.cs
├── VirtualOutput.cs
├── StickLab.csproj
├── app.manifest
├── .gitignore
└── README.md
```

## Roadmap

- [x] Physical controller input
- [x] Directional deadzones
- [x] Hard Snap
- [x] Asymmetric axis configuration
- [x] Independent inner and outer shapes
- [x] Real-time input visualization
- [x] HIDMaestro virtual controller
- [x] Automatic HidHide integration
- [x] Performance monitoring
- [ ] Multi-controller architecture
- [ ] DualSense support
- [ ] Xbox controller support
- [ ] Bluetooth support
- [ ] Advanced profile management
- [ ] Controller calibration
- [ ] Historical performance graphs
- [ ] End-to-end latency validation
- [ ] Crash recovery
- [ ] Force feedback forwarding
- [ ] Standalone installer
- [ ] Beta release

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

## Development Status

StickLab X is currently in active alpha development.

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
