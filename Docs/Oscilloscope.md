# Oscilloscope

Reference [Wiremod 7d8a345](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua).
Read entities/gmod_wire_oscilloscope.lua and wire/stools/oscilloscope.lua with
entities/{base_wire_entity,gmod_wire_interactiveprop}.lua and
wire/{tool_loader,server/wirelib,client/cl_modelplug,gpulib,wiremonitors}.lua.

## Behavior and acceptance checks

* In Visuals/Screens, place the default small monitor upright and a flat copy. Check ghost, body, collider, lens, update, copy and undo. Use standard physical screen placement, weld options, duplication and limit of 20. No component sounds.
* Try each housing. With Interactive enabled, Use opens available controls for one nearby player. Check Knob1–3 on the monitor (−1 to 1), momentary buttons on button panels, release on close, and cable retirement when changing models. Check that disabling interaction preserves wiring.
* Sample X right and Y up every 0.08 seconds, clipping to ±1. Check 50 samples by default, Length zero resets, minimum one, default server ceiling 100. Update Frequency is seconds, nonpositive resets. Pause of either sign freezes history.
* Render opposite corners and a diagonal jump. Check the 1024-unit dark green field, quarter grid, brighter central axes over the fading beam, no wrapping or lines across jumps of one unit or more. Check clamped byte R/G/B and green (0,200,0) for black. Release client resources on disable.
* Read and write Memory cells 0 through 6 for X, Y, R, G, B, Length and interval. Reject invalid writes. Follow the documented map for reads too (upstream accidentally reads interval at 3 and leaves 6 unset).
* Keep S&Wire Full Scale, Ink, Hold, Clear and optional time Sweep. Check the Oscillator example with Sweep on. Use host history with exact capacity and synchronized snapshots for late joins in place of upstream per-node broadcasts. Check a second client sees the same trace and cannot take over an occupied panel.

## Verification

![Sweep, XY figure eight and RGB fallback in Play](Oscilloscope.png)

The editor suite passed 68,419 assertions across the addon. Scope checks include all 34 housings, help and copy settings, cable retirement, the register map, sampling controls, an E2 program and GPU readback of grid lines, corners, discontinuities and fading.

Scripted single-player Play in `swire_testing` exercised tool placement, the control session and three knob channels. The capture shows Oscillator on a flat panel, [Figure eight](Expression2-Examples.md#figure-eight) on the upright small monitor and an XY ellipse with R, G and B wired to zero. The shader draws from a small point texture, using screen-space smoothing and glow. Sweep keeps large transitions connected.

Physical input, duplication and undo, multiplayer contention and late joining still need live checks. The editor reported a retained test scene after stopping Play. The warning did not identify a component.
