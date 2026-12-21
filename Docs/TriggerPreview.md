# Trigger detection zones

## Reference and scope

Wiremod revision `d2535e0ae77755695079c32d7b75c7dba528f3ce`

- [Trigger tool](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/stools/trigger.lua) draws a yellow world-aligned wireframe around the aimed trigger and a line back to its housing. **Show all triggers** defaults off and can show every box outside the tool. The [shared tool](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/tool_loader.lua) handles ghost placement and left-click creation or update.
- [Controller](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_trigger.lua) starts at 64 × 64 × 64, zero local offset, everything, owner restriction off. Setup creates or resets a hidden child and links their removal. Size, Offset, Filter and Owneronly can change by wire. Configuration and [base wiring](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/base_wire_entity.lua) can be duplicated.
- [Child volume](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_trigger_entity.lua) ignores its controller and filters touch events by type and ownership. It reports EntCount, Entities and the last Entered and Exited entities. No special sound or force accompanies detection.

S&Wire keeps its sampled physics query, player checks, size limits, additional indexed entity and pulse outputs, placement and right-click copy. Previewing must add no detector, collisions, sounds or wire events. Multi-zone views last only while using the Trigger tool. Explicit debugger pins can outlive that tool selection. Only the placer can see a placed zone, even when prop protection is off. This intentionally omits the upstream global view. The placement ghost and debugger are independent of port connections.

## Acceptance checks

| Workflow | Expected result |
|---|---|
| Place, rotate, copy and update | Contextual starts with a cyan 64-unit cube. A local offset follows rotation while the edges stay parallel to world axes. Aiming at a placed device shows its live zone. Copy leaves the preview mode alone. |
| Change mode and switch tools | Off hides tool zones. My Triggers includes only owned devices within 4096 units. Aiming at another player’s Trigger never shows its box. Unpinned zones disappear on tool switch. |
| Wire Size, Offset, Filter and Owneronly | Box and caption track the detector's sampled dimensions, offset and filters. Check negative, zero and oversized dimensions and disconnect fallback. |
| Move a matching object in and out | Yellow at zero, green when occupied. Caption count follows EntCount. Entry and exit pulses still fire once per crossing. |
| Aim with Debugging Tool, pin, switch, unpin and clear | Show detection zones operates independently of Show ports while aiming. A pin keeps the box across tools. Right-click, R, removal and loss of watch access remove pinned overlays. An aimed preview can remain while still aiming. |
| Inspect in Play with two players | Verify readable dimensions, light fill, offset line, owner filtering and range. Try aiming and pinning as a non-owner. Only the placer should see a box, including when the trigger has wired overrides. |

## Verification

- [Sensor checks](../Tests/beacons.csx) cover the five original S&Wire inputs and eight outputs, existing cable identities, effective bounds, filters, disconnect fallback, occupancy and pulses.
- [Tool checks](../Tests/tools.csx) cover simulated placement, copy, pinning, switching, unpinning, losing ownership and clearing watches.
- In isolated single-player Play on editor 26.12.18, camera captures showed the cyan placement box, yellow empty box, offset line and dimensions. A wired box with a Locator inside turned green and remained visible after switching to the Wiring Tool. An unowned Trigger stayed hidden in My Triggers and removing ownership hid the previously visible box. Nearby HUD panels can cover part of a label.
- Two connected clients and remote wired updates remain unverified. For a remote placer, the preview uses existing settings locally and requests sampled overrides only while displaying a wired zone. The host checks the placer before replying to that connection.
