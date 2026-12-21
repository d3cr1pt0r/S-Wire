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
