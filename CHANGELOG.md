# Changelog

## 0.4.0 Beta — Official Release

- First Launch Setup with driver detection, appearance and animated tray/reconnect preferences.
- Self-contained Windows x64 installer, shortcuts and uninstall with user data preservation.
- Centralized version metadata and installer version arguments.
- Startup crash log in local application data; installer excludes debug symbols and logs.
- Alpha 13 validation: 31/32 functional checks and 142/142 self-tests reported passed; direct upgrade deferred to Beta validation.
- Public beta and stable update detection, including same-core version transitions.
- SHA-256 sidecar file generated with installer.
- Beta functional validation approved by the developer; installer remains unsigned.
- Portable edition with independent local Data storage, automatic mode detection and unified release builder.
- Portable validation: 22/22 functional checks and 142/142 self-tests reported passed.


## 0.3.0 Beta

### Added
- Integrated navigation and unified Start/Stop controls.
- Shape Studio with eight editable directional radii, symmetric editing, five presets and profile persistence.
- Profile search, favorites, presets, quick switching and undo/redo.
- Controller management, automatic connection/reconnection and remembered controller.
- Startup, tray, window, visualization and update-check preferences.
- Eight built-in themes, custom HEX/RGB picker, Dark/Light and interface scaling.
- Dynamic texture-preserving logo recoloring.

### Improved
- Dashboard, profiles, settings, analytics and custom shape editor layouts.
- Compact numeric inputs, profile selector alignment and theme-aware virtual output.
- Dashboard rendering skips unnecessary updates when not visible; analytics collection continues.
- Removed two obsolete fields and compiler warnings.

### Validation and limitations
- Alpha 6: 35/35 local functional checks; HF1: 12/12 additional checks.
- Final portable package validation pending.
- Controller compatibility limitations from 0.2.0 remain; no new controlled latency benchmark.
