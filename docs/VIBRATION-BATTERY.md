# Vibration & Battery — Alpha 7.6

## Compatibility
Physical DS4 USB and Bluetooth: validated in 7.1–7.5. Virtual Xbox 360, DS4 and DualSense rumble to physical DS4: validated by user. DualSense battery parsing has synthetic coverage only. DS3 battery and physical rumble unsupported. Other physical devices and advanced haptics are not validated.

## Processing
HIDMaestro output events decode game motor commands. Each physical connection owns a bounded update channel and serialized output worker. Motor gains are 0–100%, default 100%; disabled game vibration yields zero. Manual tests bypass gains and serialize with game writes. On completion or cancellation, the latest game state is queued again unless closing. Virtual disposal queues zero and disconnect completes the worker. Physical delivery is best effort; unplugging or driver errors can prevent stop delivery. No watchdog; game exit depends on a zero command or virtual disposal.

## Profiles and alerts
Motor settings are saved per profile, legacy null means enabled at full gain. Link Motors is temporary. Low battery alerts are global, default enabled at 20%, checked every three seconds; only discharging devices with known charge qualify. Alerts rearm above threshold, on external power or reconnect. Windows notification settings may suppress display. Charge is approximate.

## Validation
Run dotnet build, dotnet run -- --self-test, then Get-Content .\self-test.log -Tail 10. Expected 142 tests. Synthetic tests do not verify hardware or driver behavior. Recheck manual-to-game transition, Stop, disconnect, profile switching and notifications on Windows. No new benchmark or hardware validation performed for 7.6.
