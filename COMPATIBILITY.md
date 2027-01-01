# Controller compatibility — 0.2.0 Beta

| Controller | Connection | Status |
|---|---|---|
| DualShock 4 V2 | USB / Bluetooth | Physically validated through Alpha 5 |
| Flydigi Direwolf 2 (Xbox 360 mode) | XInput / USB interface | Physically validated in Alpha 3.2; retest pending |
| DualShock 4 V1 | USB / Bluetooth | Experimental |
| Xbox 360 compatible | USB XInput | Experimental except tested Flydigi |
| Xbox One / Series | USB / wireless | Not confirmed; native detection not guaranteed |
| DualSense / DualSense Edge | USB / Bluetooth | Experimental; simulated reports tested |
| Generic HID | USB / Bluetooth | Experimental; compatible descriptors required |

XInput detection currently targets VID 045E, PID 028E, IG interfaces. Connect only one physical XInput controller; close other virtual controller tools. Native Xbox One/Series and Bluetooth XInput support are not guaranteed. Generic HID requires compatible axes in a single report; this is not universal DirectInput support. Generic devices use Xbox 360 virtual output; Sony Bluetooth devices use corresponding USB virtual profiles. Generic mappings are editable JSON under `%LOCALAPPDATA%\BANGPad\HidMappings`, loaded on reconnect. No force feedback forwarding, adaptive triggers or haptic feedback support. Touchpad and motion forwarding are not physically validated for PS5. Calibration is not bound to a hardware serial; disable or recalibrate when changing controllers. If a crash leaves a device hidden, restore it using HidHide Configuration Client. No clean-machine validation or new controlled latency benchmark has been recorded.

Report issues with controller model, connection, version, reproduction steps, and sanitized logs. Never include personal device identifiers or credentials.
