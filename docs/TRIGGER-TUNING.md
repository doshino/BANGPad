# Trigger Tuning — BANGPad 0.4.0 Alpha 4.7

## Processing
Physical input (8-bit normalized trigger sample) → inner/outer deadzones → sensitivity → response curve → optional Hair Trigger → virtual output. The displayed processed value is a software sample, not driver readback.

- Inner/outer: independently 0–40%; normalized as clamp((input-inner)/(1-inner-outer),0,1).
- Sensitivity: 0–200%, default 100%; clamp before curve.
- Curve: exponent 0.25–3 or custom response curve; default linear.
- Hair Trigger: off by default; activation 15%, release 5%; activation 1–100%, release below activation. Thresholds compare against the quantized processed byte. Independent latch per trigger/read loop; reset on tuning changes, unavailable input and virtual transitions. No serialized latch.
- Synchronization: copy either direction or link settings using selected trigger as initial reference. Physical pressure and latch remain independent. Link is temporary and disabled on profile/controller switch. Undo/redo stores tuning pairs.
- Profiles: missing trigger fields retain neutral defaults. Validation rejects invalid thresholds, deadzones, sensitivity and exponent.

## Output and limitations
Native Sony output updates only changed trigger pressure/click fields; Xbox 360 output writes both analog channels and combined axis. Converted output updates changed click masks before encoding. Digital-only target profiles cannot reproduce analog pressure. Generic input without a supported trigger sample bypasses trigger processing. Physical compatibility depends on adapter and driver; synthetic tests do not establish hardware support.

## Validation
Alpha 4.6: user reported 60/60 automated and 24/24 functional checks. Alpha 4.7 adds three synthetic regression tests (63 expected); Windows compilation and physical validation pending. No new timing benchmark performed.
