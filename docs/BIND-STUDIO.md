# Advanced Bind Studio

BANGPad 0.4.0 Alpha 6.9

## Library and profiles
My Binds stores definitions per controller profile. Enable/Disable, rename, duplicate, delete and individual JSON import/export are available. Imported and duplicated definitions start disabled. Enabled definitions must have distinct activation buttons. Profile exports include the library. Runtime state is not serialized.

## Execution
Custom sequences support timed actions, synchronized hold and continuous repeat. Activation modes include On Press, On Release, While Held, Toggle and Repeat Count. After arming, an activation button must first be observed released. Digital output is combined with physical/remapped output; later active definitions take priority per specified analog channel. Physical buttons are not suppressed by the overlay. Timing is limited by incoming reports; requested repeat rates are not guaranteed measured output rates.

## Pipeline
Physical input → calibration → stick/trigger tuning → button mapping → bind overlay → virtual output.

Stop and profile changes reset runtime state. Disconnect ends the virtual session. Enabled definitions persist separately from execution. Native digital overlays support DS4, DualSense and Xbox 360 profiles; other native profiles require further validation. Converted outputs use the canonical encoder.

## Validation
Run `dotnet build`, `dotnet run -- --self-test`, then inspect `self-test.log`. Synthetic tests do not validate physical HID or driver behavior. Test profile changes, disconnect/reconnect, held activation buttons, simultaneous binds and restoration of physical input in offline training. Game automation may violate competitive game rules; consult applicable rules.
