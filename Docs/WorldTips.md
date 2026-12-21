# World tips

## Reference and scope

Wiremod [d2535e0](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce) implements this in [base_wire_entity.lua](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/base_wire_entity.lua). The client checks the first entity under the crosshair independently of the active tool. [Sandbox's base_gmodentity](https://github.com/Facepunch/garrysmod/blob/master/garrysmod/gamemodes/sandbox/entities/entities/base_gmodentity.lua) limits the hit distance to 256 units. The tip follows the aim point, stays on screen and avoids the rectangle published by `lua/weapons/gmod_tool/stools/wire_adv.lua`.

The optional body comes from the device. The footer shows the custom Wire name or print name, entity index in brackets and owner in parentheses. The server sends changed data to the viewer, checking every 0.1 seconds. Looking away ends the request. The tip and blue outline default on and have separate switches. Both Button and Dynamic Button check a separate 512-unit outline distance and pulse red when on.

Examples under `lua/entities/` include `gmod_wire_button.lua`, `gmod_wire_dynamic_button.lua`, `gmod_wire_weight.lua`, `gmod_wire_gate.lua`, `gmod_wire_gps.lua`, `gmod_wire_ranger.lua`, `gmod_wire_value.lua`, `gmod_wire_relay.lua`, `gmod_wire_wheel.lua` and `gmod_wire_expression2/{init,cl_init}.lua`. The button's default range comes from `lua/wire/stools/button.lua`. The tip is passive. It has no placement, copy, wiring, physics, sound or save actions.

## Acceptance checks

- In Play, aim at a spawned Button with an unrelated placement tool, Wiring Tool, Debugging Tool and a weapon. Expect the same name, wire entity number and owner. An ordinary prop must occlude the tip. Looking away, exceeding 256 units, hiding the HUD or removing the target clears the tip.
- Press the Button. Expect `(0 - 1) = 0` to change to `(0 - 1) = 1` and the blue outline to pulse red. Check a custom label and nonstandard off and on values. The physical button caption and placement preview must remain unchanged.
- Check a gate, Weight, GPS, a screen and an Expression 2 chip. Changing the signal must update the readout without running the circuit a second time. Check an object with child colliders, a mounted Wheel and an unowned device. Check all addon prefabs for a usable footer.
- While wiring a long port list, check the tip against the input and output columns. Repeat with the debugger, a pinned watch and a long name. The HUD must not consume input or cover the crosshair. Check menu and editor visibility, independent tooltip and outline switches, and re-entry into Play.
- With two players, aim at different devices and swap quickly. Check owner names, changing readings, occlusion, late replies, disconnect and cleanup. No viewer should receive another viewer's readout.

## S&Wire behavior

The local HUD traces from the player's eyes once per frame. It hides while the mouse is visible, the spawn menu is open or the tool HUD is disabled. Choose **Q → Utilities → S&Wire → World Tips** to change the two local preferences. The outline preference applies to both button types.

The footer uses the Label setting, the catalog title or the device name, followed by the same numeric handle used by S&Wire circuits. Ownership comes from Sandbox's Ownable component and falls back to World. This also covers the native Camera and Camera Monitor prefabs. Readouts use compact text and the last available state. For instance, Expression 2 shows the chip's status, and a frozen Weight shows its mass override even if the physics body reports zero dynamic mass. Looking at a device never evaluates its circuit. Devices without a readout still show the footer. The shared HUD does not reproduce every specialized Wiremod graphic or format.

For remote players the host checks the target and distance on each 0.1-second sample and sends changed text only to the requesting player. Each viewer can watch one device. Looking away cancels the subscription, and missing renewals expire after two seconds. Replies must match both the current device and the request number.

## Verification

`Tests/catalog.csx` checks the titles against the 140 addon prefab names and exercises the native camera and monitor. `Tests/worldtips.csx` covers child colliders, labels, button states, a frozen Weight, compact gate inputs, passive reads, keypad privacy, default preferences and placement around port lists.

Single-player checks used scripted actions in an isolated s&box Play session. Screenshots confirmed the Physgun, GPS placement, Wiring Tool, Debugging Tool with a pinned watch, a tall Relay list and a mounted Wheel. Checks also covered occlusion, range, removal, independent switches, Expression 2 editor visibility, an outdated reply and re-entering Play. A scene retention warning after repeated hot reloads did not recur in a clean editor run. Physical input, a separate multiplayer client and exact visual parity for every device remain unverified.
