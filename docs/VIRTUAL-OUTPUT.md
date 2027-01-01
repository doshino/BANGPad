# BANGPad 0.4.0 Alpha 2.4.5 — Virtual Output

Automatic (Native) retains the adapter's native output profile. Other (Advanced) is a menu, not an output profile.

## Explicit outputs

Main: DualShock 4, Xbox 360, DualSense.

Advanced: DualShock 3, DualSense Edge, Xbox One, Xbox One S, Xbox Series X/S, Xbox Elite Series 2, Nintendo Switch Pro, Google Stadia, Logitech F310.

## Known limitations

- Switch Pro: Steam Input validated; joy.cpl may display spurious inputs.
- Modern Xbox outputs: Steam validated; Windows may display misleading device names. Compatibility outside Steam is not fully verified.
- Stadia and F310: user reported functional tests in Steam or joy.cpl.
- Virtual output tests do not establish physical input support for every listed model.
- Motion, touch, vibration and adaptive triggers are not covered by these tests.
- Two simultaneous virtual outputs tested; three and four not confirmed.
- Normal shutdown restores physical controllers; crash recovery is not guaranteed.

Alpha 2.4.5 preserves the HF1 encoders and existing virtual device lifecycle. Registry tests and compatibility tooltips are added. Windows compilation and regression tests are pending.
