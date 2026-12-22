# Wire Motor

## Reference and scope

Wiremod revision `d2535e0ae77755695079c32d7b75c7dba528f3ce`

- [Motor tool](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/stools/motor.lua) selects a driven physics body and previews it. Click two rejects the same object, opposes the clicked normals, aligns the offset contact with the pivot, wakes the rotor and creates an undoable constraint. Click three places its controller through the [shared tool](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/tool_loader.lua). Reload resets a selection or removes constraints. Updating replaces the constraint at its existing pivot.
- [Controller](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_motor.lua) starts at Mul zero. [Garry’s Mod](https://github.com/Facepunch/garrysmod/blob/master/garrysmod/lua/includes/modules/constraint.lua#L1069-L1123) creates an axis and applies signed torque to the driven body. Zero removes drive but retains hinge friction. Torque defaults to 500, friction to 1, force limit to 0, offset to 2 and no-collide to on. There are no outputs or special motor sounds. The overlay reports current and configured torque, force limit and friction. Controller and constraint IDs are associated on duplication and removing the controller removes its motor.
- S&Wire keeps the controller model picker, right-click copy, legacy marker drive and extra ports. The native hinge supplies the physical axle. The drive applies signed torque using the existing S&Wire scale of 200 Sandbox units per torque unit. Both tools register undo at the second click. Holstering preserves the axle in S&Wire. Explicitly cancelling with **R** removes it, while Wiremod resets the selection and leaves the axle for undo. S&Wire shows a line between the selected points in place of Wiremod’s wheel ghost.

## Acceptance checks

- Select a wheel through its hub with gravity enabled. With a fixed base, check that click two alone holds it, both faces oppose and the gap equals the selected offset. Release, grab, freeze and release again. Compare the two pivot positions and test a stationary map surface too.
- Place the controller elsewhere. Verify the same hinge survives placement, a zero signal, drive in both directions and release. A broken or disconnected hinge must not report a live motor.
- Reject same-body selections, check cancellation before and after mounting, and verify removal and undo leave the props intact. Controller update keeps the wire and pivot. Check rejection by spawn rules and cleanup on endpoint deletion.
- Manual Play checks include actual physics-gun handling, remote-client placement, copied assemblies, and force-limit breakage. The exact grab-and-release drop reported on a stationary prop was not reproduced in the initial isolated motion-toggle check.

## Verification

- Before the change, the tested wheel face pointed the same way as the base face. With a two-unit offset its center ended up about 3.59 units inside the base. Toggling motion in isolation did not reproduce the reported fall, so the precise cause of that drop remains unconfirmed.
- The focused editor run passed 300 checks across [placement and actuators](../Tests/actuators.csx) and [mechanics](../Tests/mechanics.csx). These include a wheel under gravity, a static collider, cancellation, controller placement retry, loss of a pivot, a disabled joint, direction reversal and release at zero drive.
- In local Sandbox Play, scripted input selected the center of `wheel01` and a frozen prop. With force limit zero, the physics gun grabbed and released the wheel before controller placement. Returning to Motor resumed step three. After placing the controller and refreezing the wheel, a second grab and release also held. In both cases the wheel mass changed to 45,678 while held, returned to 23, and the pivot separation settled below 0.01 game units. Undo removed the controller and both pivots and kept the two props.
- Remote multiplayer, duplicated assemblies, break thresholds under load and exact torque equivalence across engines remain unverified.

## Drive modes and acceptance criteria

Rechecked Wiremod [tool](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/stools/motor.lua), [controller](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/entities/gmod_wire_motor.lua) and shared placement in `lua/wire/tool_loader.lua` at `7d8a345`. The placement and signed torque inventory above still applies. Constant Speed is an S&Wire extension based on Sandbox 26.12.18, `addons/sandbox/Code/Weapons/ToolGun/Modes/Motor/MotorEntity.cs`. Keep one host-controlled hinge, the existing three clicks, copy, model selection, cleanup, outputs and tool effects. Neither mode adds running audio or effects.

- **Torque** stays the default for old and new motors. Apply signed Torque × Mul to the rotor. Use the same unit conversion for friction as for torque, 200 native torque units per point. Apply a zero-speed drive limited by Friction (0–10,000, default 1) even while powered. At zero friction disable this drive. Check that the same free rotor slows faster as friction rises, reverses under power, and coasts when both drive and friction are zero. Previously a plain native hinge at friction 0 through 1000 remained at 4 rad/s for two seconds in editor physics.
- **Constant Speed** uses RPM × Mul relative to the base, limited to ±120 RPM, matching Sandbox’s 720 degrees per second. Start at 60 RPM with Mul zero. Torque caps drive and braking. Check positive, fractional and negative Mul, zero-speed braking, zero torque release, acceleration under a low torque cap, response to an opposing load and both mounting directions. Measure rotor velocity, including after switching modes and disabling the controller.
- Check settings, update, right-click copy, saved mode and live Q and inspector help. RPM replaces Friction in the input list. Switching disconnects only the disappearing input. Check old cables stay removed on return and common wires retain their values. Check invalid edits leave cables intact and the world tip follows wired overrides.
- In Play check a mounted rotor changes speed and direction, brakes and coasts. Check remote ownership, reconnect, physical tool input and duplication separately.

### Drive mode verification

- The focused editor run passed 626 checks across mechanics, placement, mode saves and world tips. [Motor tests](../Tests/mechanics.csx) measure signed body velocity on both mounting styles, a 60 RPM target under opposing torque, reversal, braking, low and zero torque, release, mode changes, live help and cable removal. [Placement](../Tests/actuators.csx) covers updates and copy. [Save tests](../Tests/modeports.csx) round-trip the RPM connection and its retirement. The first full run stopped in E2 shortcut checks. The full rerun after Play passed 65,824 checks.
- With no gravity, the test rotor started at 4 rad/s and remained there at friction 0. At friction 1 it slowed to 0.21 rad/s after two seconds. At 10 it stopped within half a second. This calibration uses Sandbox torque units. Exact GMod resistance remains unverified.
- [Scripted single-player Play](../Tests/Play/motor.csx.in) used a wheel01 model collider on a fixed support. Measured speeds were 60, −30, 0 and 60 RPM. Switching to Torque with no power or friction left it coasting at 60.005 RPM. Friction 100 then stopped it. A camera capture confirmed the wheel orientation. The fixture uses a direct mount and scripted signals. Physical input, audio, multiplayer and duplication of a complete moving assembly remain unverified.

### Mode menu checks

Sandbox's UI sheet renders two choices as buttons. Before the UI change the Motor showed both settings in both modes. Compare with Timer’s native dropdown in the Q menu and on a selected controller. Open help, choose Constant Speed, then switch back. Check the visible settings, help example, input list and existing cables after each change. Torque shows Friction and Constant Speed shows RPM. Both use Torque, which limits power in Constant Speed. Verify the hidden values survive switching and a sheet rebuild. The output list stays Out and Angle. On a mounted controller omit the unused laser and reach settings. Position Offset only applies when placing the axle.

The Motor uses the same native dropdown as Timer in both menus. The script sets the dropdown threshold on the Drive mode control and finds the relevant rows by their displayed titles because Sandbox keeps the underlying row properties private. If these titles change, update the row lookup and the [menu checks](../Tests/mechanics.csx) together.

- The focused run passed 640 checks. The full editor run passed 65,838. The menu tests exercised both directions, rebuilt both sheets, preserved non-default RPM and Friction values, and checked that Out and Angle kept delivering values through the original cables.
- In scripted single-player Play the Q menu and the mounted controller inspector each went from Torque to Constant Speed and back with help open. The visible settings and setup example followed the selection. The axle stayed connected and Mul stayed wired. The script invoked the dropdown's selection callback. Physical mouse interaction and remote client editing remain unverified.

### Extended friction range

Wiremod’s [Motor slider](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/stools/motor.lua#L205-L223) uses 0–100 with a default of 1. S&Wire extends the upper bound to 10,000 for heavy rotors. Keep the existing units, default and fractional input. Before the change, an unpowered wheel01 prop with an automatic mass of 491.06 kg took about 33.2 seconds to coast from 60 RPM to below 0.1 RPM at all three requested values of 100, 1,000 and 10,000.

Check both numeric entries and sliders, the pending axle before controller placement, controller edits and copying. Reject invalid settings before changing wires. Clamp wired values to 0–10,000. Repeat the wheel test and verify that increasing friction tenfold reduces stopping time by roughly a factor of ten. Check that Constant Speed still ignores saved friction.

- The focused editor run passed 649 checks and the full suite passed 65,847. Both menus exposed numeric entry with a step of 0.001, a maximum of 10,000 and the previous default of 1. The pending axle and controller accepted 10,000. The wired input capped 10,001 at 10,000, preserved 0.25 and released the brake for a negative input.
- The same gravity-free wheel01 prop on a fixed support stopped in 33.16 seconds at 100, 3.30 seconds at 1,000 and 0.34 seconds at 10,000. Measurements used a 0.02 second editor step. Other wheels can have very different stopping times.
- The updated [single-player Play test](../Tests/Play/motor.csx.in) used a 100 kg wheel. With friction saved at 10,000, Constant Speed reached 60, −30, 0 and 60 RPM. In Torque mode with zero drive and zero friction the wheel coasted at 60.004 RPM. With friction set to 10,000 the wheel had stopped by the next sample 0.75 seconds later. These checks used scripted changes. Physical slider interaction and remote client editing remain unverified.
