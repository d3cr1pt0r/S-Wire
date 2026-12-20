# Wire Wheel

## Reference and scope

[Wiremod d2535e0](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce) defines the tool in `lua/wire/stools/wheel.lua` and the controller in `lua/entities/gmod_wire_wheel.lua`. The requested physics and placement reference is the installed Sandbox game (26.12.18), under `addons/sandbox/Code/Weapons/ToolGun`. See `Modes/Wheel/{WheelTool,WheelEntity,WheelOverlay,WheelDefinition}.cs`, `EntityPlacementTool.cs`, `ToolMode.Configuration.cs`, the selection and grid helpers, and `Game/ControlSystem/ControlSystem.cs` under Code.

| Behavior | Acceptance check |
| --- | --- |
| Sandbox placement | Choose Basic by default. Check all shipped wheel definitions, the prefab scale, half-width offset along the surface normal, both suspension orientations and the native body and joint. Compare against Sandbox on a floor, wall and rotated prop. Check grid snapping, preview and direction arrows in Play. |
| Editing | Left click updates a wheel in place. Shift places another. Right click changes the suspension axis or copies both sets of settings from a wheel. Reload flips direction. Check connections survive edits and a stock wheel can receive Wire settings. |
| Sandbox controls | Speed and power start at 0.5. Direction starts normal. Test native drive, brake, left and right bindings with no wires and with independent wired controls. Check the stock motor and steering targets, motion and release. |
| Wiremod controls | A selects forward, reverse and stop at 1, −1 and 0. Reject repeated selectors and hold the last command on unmatched values. Test custom selectors and owner Use reversal. Check B from 0 to 100 percent and signed C including −100 percent. Preserve the S&Wire drive output. |
| Axle | Torque 3000, friction 1, no collision with support, force limit 0. Test all four settings on the native joint. Keep native motor and suspension behavior at defaults. Use the Sandbox brake for percentage braking in place of GMod's horizontal velocity edit. |
| Lifetime | Check undo, base deletion, duplication and access as owner and non-owner. Sandbox owns spawn limits and tool effects. Neither reference adds a custom wheel motor sound. |

## Implementation and verification on 2026-12-20

The original S&Wire prefab failed the native body and joint check. The Entities entry now references Sandbox’s Basic prefab. Use **S&Wire → Physics / Force → Wheel** to mount a wheel or add Wire controls to a mounted Sandbox wheel.

Sandbox seals `WheelTool` and keeps its placement calculation private. S&Wire mirrors the selection filters, transform and preview. It calls `WheelTool.SpawnWheel` for creation and updates, then attaches the Wire controller to the object returned by the tool action. Sandbox supplies the selected prefab, colliders, mass, suspension, steering, ownership, limits and undo. The direction overlay uses Sandbox’s arrow material and the placed wheel’s own drawing method. The tool uses Sandbox’s limits in place of Wiremod’s 30-wheel cap.

The controller uses the native drive, brake and steering signals. The wired torque multiplier is `Torque / 3000 × (1 + SpeedMod / 100)`. A negative result reverses the drive. The brake scales the joint’s native brake torque. Coasting uses the zero-speed motor with its torque limited by the friction setting. These are s&box adaptations of the Source motor constraint and horizontal velocity brake. The native Speed and Torque wires set speed and power on a 0–1 scale. The S&Wire Out port reports the signed wire command.

- [Wheel checks](../Tests/wheel.csx) passed 256 assertions in isolated editor scenes. These cover all 33 installed definitions on a rotated support, both preview orientations, floor placement, settings, creator and driver binding transfer, cable retention, stock wheel upgrades, direct input, steering, motion, braking, support deletion and component cloning. The scoped editor run passed 5,606 assertions covering 109 devices.
- In isolated host Play, every definition reached both −1,000 and +1,000 degrees per second within 0.001 of the target under gravity and stopped at full brake. Basic responded to the owner’s Use request. A half-strength turning signal produced 15 degrees of steering. Placing another wheel on the first and running Sandbox undo removed only the second.
- A stock Basic wheel and a Wire Basic wheel mounted 90 units apart on the same rotated prop had equal spin and torque. Measured center and joint positions agreed to within 0.0001 game units after subtracting their spacing.
- The Play checks used script calls on the active tool and live components. Remote clients, actual keyboard or seat driving, the duplicator paste workflow, a forced joint break under load, community wheel packages and visual inspection of the grid and arrows remain unverified.
