# Button Mapping — BANGPad 0.4.0 Alpha 5.7

## Usage
Select a connected controller in Button Mapping. Select a source and use Map Button, Swap Buttons, Disable Button, Restore Selected or Restore All. Apply confirms a mapping; Cancel discards it. Use the global Save Profile command to persist edits. Undo/Redo shares the tuning history.

## Routing
Mappings are simultaneous and non-recursive. Multiple sources targeting a digital button combine by OR; trigger destinations take the maximum pressure. Opposite D-pad directions cancel in the encoded hat. Trigger-to-trigger transfers processed pressure; digital-to-trigger uses full pressure; trigger-to-digital uses the profile threshold (1–100%, default 50%). Home and Touchpad are excluded. Physical input is unchanged.

## Profiles and sessions
Mappings and threshold are stored per profile, with identity defaults for legacy profiles. JSON import/export and duplication preserve settings. Controller sessions maintain independent configuration. Start/Stop controls virtual output, not physical connection. Manual Disconnect suppresses automatic reconnection until Connect or app restart.

## Architecture
ButtonInput reads physical buttons; TriggerTuning processes pressure; ButtonRemapping routes immutable snapshots; native writers or UniversalOutputEncoder produce virtual reports. UI indicators show calculated output, not driver readback. No bind scheduler is included in this version.

## Validation and limitations
Synthetic self-tests do not validate physical hardware or drivers. DS3 native adapter uses Xbox 360 output; explicit DS3 output is converted. Other output models require separate physical/application validation. XInput multi-device identification remains limited. Verify artwork licensing before distribution.
