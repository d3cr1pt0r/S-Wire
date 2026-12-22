# Servo implementation plan

## 22 December 2026 · Heavy arm revision

The original inventory below still applies to placement, wiring, route selection, output sampling, lock defaults, sound, ownership and cleanup. This revision supersedes its drive settings and stop rules. Wire Extras 5cb91c2 passes the Torque setting through the [tool](https://github.com/wiremod/wire-extras/blob/5cb91c2b66750e8e7f195fcad3204f3aa9a2d13f/lua/weapons/gmod_tool/stools/wire_servo.lua#L49-L106) to [constraint.Motor](https://github.com/Facepunch/garrysmod/blob/master/garrysmod/lua/includes/modules/constraint.lua#L1069-L1123). Source [phys_torque](https://github.com/ValveSoftware/source-sdk-2013/blob/master/src/game/server/phys_controller.cpp#L405-L430) specifies angular acceleration on the wheel. Servo 2 scales that drive on A and stops or welds at a crossing. S&Wire 86a9f76 used a fixed torque ceiling, so increasing mass reduced acceleration and a horizontal axle could stall under gravity.

Acceptance checks for the requested S&Wire changes

- Lift identical 10 kg and 1000 kg offset arms from hanging to horizontal, lock within 0.25°, hold under gravity and return. Compare their travel during the lift. Repeat with a changed mass. Keep one physical hinge, base reaction, breakage and obstruction recovery.
- Acceleration defaults to 3000°/s². Max Speed defaults to 360°/s. Check the preset, copy, host validation, edit and save. Preserve existing Torque values as acceleration. Check a lower acceleration and a speed cap independently.
- C scales the next speed limit. Measure cruise at −50, 0, +100 and −150, test coast at −100, and preserve the inverted route. Verify a locked arrival can catch a moving arm within tolerance. Free arrivals still brake and release. Friction applies when idle.
- Run the local editor checks and scripted Play with a heavy arm. Record evidence and retain remote, physical input and audio limitations.

## 22 December 2026 · Controller placement revision

After verifying the drive, replace new two-click placements with [Motor’s three-click workflow](Motor.md). At Wiremod 7d8a345, lua/wire/stools/motor.lua mounts an undoable axle on click two. lua/wire/tool_loader.lua places the controller on click three. lua/entities/gmod_wire_motor.lua associates it with the constraint and removes the constraint on deletion. This intentionally departs from the one-click Wire Extras wheel. Keep the existing Servo zero preview, one-unit gap, settings, lock behavior and ports.

- Exercise both cancellations, same-body rejection, host validation and holstering. Click two must hold the arm before a controller exists. A denied third click must permit retry. Count the published controller once under max_servo.
- Click a separate plate, verify its placement weld and the original hinge. Aim at the controller to wire, edit and copy. Reject invalid settings without altering the assembly. Verify the controller, rotor and support are discoverable together by the duplicator.
- Check undo, R removal and endpoint deletion preserve the props. Check a full and incomplete paste. Existing mounted two-click saves must still resolve their rotor wires, read their original zero and clean up their own hinge.

## Original design

21 December 2026 · S&Wire base `d0cb48d` · Proposal for review

Add **Servo** immediately after **Motor** in **S&Wire → Physics / Force**. Use Wire Extras’ **Servo 2** for the physical joint and controls. Keep Motor, Wheel and Gimbal unchanged. Simple Servo’s direct yaw adjustment is outside this scope.

## What the player builds

**Attachment follows [Motor](Motor.md).** Click the point on an existing prop that should rotate, then click the mounting point on the base. For a lever, click its pivot end first. Align the two selected faces and hinge the lever around the base surface normal. Show the axle, zero mark and increasing angle direction in the preview.

This two-click attachment is an S&Wire adaptation. [Wire Extras’ Servo tool](https://github.com/wiremod/wire-extras/blob/5cb91c2b66750e8e7f195fcad3204f3aa9a2d13f/lua/weapons/gmod_tool/stools/wire_servo.lua#L38-L108) creates a new wheel from the selected model when the player clicks the base. Both approaches use a motorized axle.

Wire a switch that sends 0 or 90 to **A: Angle** and wire **Angle** to a display. The lever should swing through a quarter turn and return. Turn on **Lock at target** for a lever that must stay put under load.

The proposed wiring stays on the rotating prop. Motor’s third click to place a separate controller is outside the attachment workflow. A new servo starts locked. Its first move releases that lock. By default it brakes once on arrival and can then be pushed out of position. Locking at the target is a separate option.

## Source and scope

The main Wiremod tree has no Servo. Its Wheel and Motor establish the mounting and drive conventions. The community extension supplies the Servo behavior.

| Reference | Upstream behavior |
|---|---|
| Wire Extras `5cb91c2b66750e8e7f195fcad3204f3aa9a2d13f` · [Servo tool](https://github.com/wiremod/wire-extras/blob/5cb91c2b66750e8e7f195fcad3204f3aa9a2d13f/lua/weapons/gmod_tool/stools/wire_servo.lua) | Wheel model and orientation, preview, one-click placement on the selected physics body, surface-normal axis, one unit of clearance, owner-only torque edit on right click, settings, per-player count, undo and cleanup. |
| [Server](https://github.com/wiremod/wire-extras/blob/5cb91c2b66750e8e7f195fcad3204f3aa9a2d13f/lua/entities/gmod_wire_servo/init.lua), [shared](https://github.com/wiremod/wire-extras/blob/5cb91c2b66750e8e7f195fcad3204f3aa9a2d13f/lua/entities/gmod_wire_servo/shared.lua) and [client](https://github.com/wiremod/wire-extras/blob/5cb91c2b66750e8e7f195fcad3204f3aa9a2d13f/lua/entities/gmod_wire_servo/cl_init.lua) | Base-relative angle, signed drive, stopping on target crossing, initial and arrival welds, angle feedback and overlay. Ordinary physics damage. No custom Use action, motor sound or running effect. |
| Wiremod `7d8a34522d78a290c43dc7dd3929e67682ecb65c` · [Wheel tool](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/stools/wheel.lua), [Motor](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/entities/gmod_wire_motor.lua), [base entity](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/entities/base_wire_entity.lua#L459-L509) and [WireLib](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/server/wirelib.lua#L747-L784) | Mounting, signed torque, duplicated wires and numeric zero on ordinary disconnect. [Garry’s Mod motor helper](https://github.com/Facepunch/garrysmod/blob/master/garrysmod/lua/includes/modules/constraint.lua#L1069-L1123) creates an axis and applies torque to the driven body. |

### Wire contract

All four ports are numbers. Preserve the prefixes and order in the Wiring Tool. The output reports the measured position even when the rotor is stalled or moved by hand.

| Port | Behavior |
|---|---|
| Input **A: Angle** | Target in degrees relative to the base. Wrap into [0, 360). A new command replaces the current move from the actual position. A wired zero is a valid command. |
| Input **B: Direction** | Zero chooses the shortest path. Negative forces increasing angles, positive forces decreasing angles. A 180° tie takes the increasing path. |
| Input **C: SpeedMod** | Signed percentage applied to drive as `1 + C / 100`. Zero gives normal drive, −50 halves it, −100 cuts it, +100 doubles it. This scales torque, so actual speed depends on load. |
| Output **Angle** | Publish the first valid measurement immediately, then sample every 0.3 seconds. Measure for control on every host physics step. |

Wire Extras stores B and C until the next A command. Preserve that timing. Collect changes in the same fixed step before starting the move so cable order cannot change its direction. Ignore repeated steady levels. Ordinary disconnect delivers zero to the affected input. Disconnecting A therefore commands a return to zero. A new servo with A unwired receives no move command.

### Settings and proposed s&box controls

| Tool setting | Initial value | Range or effect |
|---|---|---|
| Rotating object | Selected in the world | Use the existing prop, its model and its collider. |
| Torque | 3000 | 10–10000 |
| Friction | 1 | 0–100 |
| Force limit | 0 | 0–50000. Zero disables breakage from this limit. |
| No collision with base | On | Only affects the mounted pair. |
| Start locked | On | Hold the starting pose until a move requires rotation. |
| Lock at target | Off | Hold the reached pose until another move. |

Wire Extras’ **Default** preset sets friction to **0**, although the fresh tool starts at **1**. Preserve this distinction with a named **Wire Extras default** preset that resets torque, friction, force limit and collision only. Leave both lock settings untouched. Show the difference in the preset description.

Use S&Wire’s left click to update settings on an existing servo, Shift + left click to place another and right click to copy. This replaces the upstream right-click torque edit. Preserve the pivot, zero reference, current angle, physical model and cables on settings edits. Apply Start locked only at attachment. Press R to cancel the first selection.

### Deliberate physics adaptations

Wire Extras derives zero from the base's right or up vector and the model's orientation. Use the placed pose as zero so a player can line up a lever before wiring it. Preserve this reference through saves and copies. Wire Extras checks for target crossing and stops there, which can overshoot by a physics step. Slow the rotor near the target and use crossing as a fallback. These choices need Play verification.

## Acceptance checks to write first

| Area | Expected result and evidence |
|---|---|
| Discovery and setup | Check generated catalog, tool, entity and help. In Play select Servo next to Motor, inspect every initial setting, apply the preset, copy, update and place again. Verify the three inputs and single output through the actual Wiring Tool. |
| Commands | Automated cases for −10 → 350, 720 → 0, 350 → 10 and 10 → 350 by short and forced long routes, both 180° ties, equal targets, mid-move reversal, simultaneous A/B/C, repeated A, disconnect and reconnect. Verify output timing independently of motion. |
| Mount and measurement | Compare Motor and Servo with the same wheel hub and an off-center lever pivot. Check first-click cancellation, same-body rejection, opposing faces and axle alignment on fixed and moving bases. Verify the second click uses the original prop and its collider. Rotate the whole assembly without changing the reported angle. Test both collision settings, gravity and a physics-gun grab in Play. |
| Motion and stops | Run the switch-and-lever example with all four lock combinations. Log target, measured angle, signed travel, overshoot and residual relative speed. Proposed unloaded target is within 2° after stopping, with no extra revolution. Push the stopped arm to distinguish free and locked behavior. Test obstruction, release, torque changes, friction and C at −150, −100, −50, 0 and +100. |
| Lifetime and permissions | Check rejected spawns, zero and full limits, owner and denied edits, undo, deletion of either body, force-limit break while free and locked, disable and re-enable, save/load, duplication at a rotated pose, missing base and duplicate removal. No stale locks, cables or links to the original. |
| Multiplayer | In host and remote Play verify placement, wiring, motion, stop, late join, duplication and removal. Compare both clients’ tips and physical pose. Inspect preview and motion visually and listen for unintended repeated tool sounds. Restore test settings before changing tools and on cleanup. |

## Implementation order

1. **Register and test the device.** In [the generator](../Tools/build_devices.py) add `servo` in Mechanics and `Physics/Force` after Motor. Generate `SWPlaceServo`, the catalog, prefab and entity from a dedicated tool template. Add `Tests/servo.csx`, register it in [the harness](../Tools/check.py) and add a focused Play procedure. Use `SWServo : SWDevice` to keep Motor’s extra ports and targeting laser out of Servo.
2. **Attach the selected prop.** Follow [Motor’s two-point mounting calculation](../Tools/templates/motortool.csx.in#L145-L176). Keep both hits in local coordinates, align the selected faces in opposition and use the base normal as the axle. Validate both bodies, reach, permissions and settings on the host. Register `max_servo` at 30 under [Player limits](../Assets/swire/limits.csx). Count only the new Servo attachment. Preserve ownership of both props and restore the original pose if mounting fails.
3. **Drive the hinge.** The rotor owns one native hinge and at most one temporary lock. Follow [Motor’s local hinge frames](../Assets/swire/mechanics.csx#L193-L227) and [torque conversion](../Assets/swire/mechanics.csx#L309-L330) without its separate controller or paired endpoint ownership. Measure signed rotation between the two saved frames around the axle. Keep model corrections separate. Verify the sign on each face. Use the host [fixed step](../Assets/swire/core.csx) for drive and output. Clients render the networked assembly.
4. **Stop reliably.** Track signed travel across wraparound and detect crossing between samples. Brake near the endpoint to meet the accuracy check without teleporting the rotor. At arrival cut drive, cancel relative spin about the axle once and optionally lock the reached pose. Release the lock before driving. For C below −100, reverse the physical route and update crossing detection accordingly. This explicitly handles a case where upstream scales the motor without changing its crossing test. Validate torque scaling under load before claiming equivalent motion.
5. **Own cleanup and duplication.** Save the support reference, local frames, settings and lock state. On paste remap to the copied base, rebuild exactly one joint set, restore wires and read fresh commands. Never attach a partial copy to the original. Stop drive on disable or loss of authority. Remove the owned lock with a broken hinge. Undo removes only the Servo, its joints and its wires. Preserve both selected props. Deleting either prop must leave the other intact. Verify a lock cannot bypass the force limit.
6. **Finish the player workflow.** Update the [guide device table](Guide.md#devices), [component help](../Assets/swire/guide.csx), [world tips](../Assets/swire/tiptext.csx), coverage and server-limit documentation. Show measured and target degrees, lock state, torque, signed drive and speed modifier. Run `python3 Tools/build_devices.py --check` and `python3 Tools/check.py`, followed by editor physics, Motor and Wheel regressions, and the Play checks above. Report measured results, adaptations and any unverified behavior separately.

This plan is based on source inspection. Attachment, joint behavior, the proposed accuracy target and multiplayer behavior remain unverified.
