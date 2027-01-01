# Advanced Stick Tuning — 0.4.0 Alpha 3.6

- Independent X/Y sensitivity (0–200%), inversion, clockwise rotation (-180° to +180°).
- Copy L/R and temporary Link Sticks synchronize settings, not physical calibration or filter state.
- Smoothing: 0% bypass, 1–100% exponential filter with time constant strength × 0.4 ms. Higher values delay movement response.
- Pipeline: physical input → calibration → inner/directional deadzones → outer shape/deadzone → response curve → sensitivity/inversion → rotation → smoothing → virtual output. Custom outer shape combines outer scaling and curve.
- Filter state is local to each stick and read loop; reset on tuning reference or calibration reference changes, bypass, or invalid/long report intervals.
- Existing profile fields remain compatible; defaults are neutral.
- Alpha 3.5: 39/39 synthetic tests and 20/20 user checks reported. Alpha 3.6: 42 synthetic tests expected; Windows build and hardware validation pending.
