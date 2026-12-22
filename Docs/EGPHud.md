# EGP HUD

## Put a dashboard on screen

1. Place **Visuals / Screens → EGP HUD**. A fresh tool starts frozen with both weld switches off. For a dashboard that moves with a vehicle, turn off Freeze and enable Weld to props.
2. Place an Expression 2 chip and open **Rally dashboard**. Connect its `Display` input to the HUD’s `EGP` output. Try Values of 80 for Speed and 270 for Heading. Leave `0 to 512` unwired.
3. Press **Use** on the HUD base to connect. Press again to leave. The example centers the dashboard near the bottom of the chip owner’s viewport. Its `Viewers` output counts connected players.
4. To connect a driver automatically, right-click the HUD and then a chair. Hold Shift while selecting chairs to add several. Aim at the HUD to see yellow links. Right-click the HUD, then press R on a chair to remove that link or R on the HUD to clear all direct links.

Press R on an unselected HUD to redraw its latest frame. Shift + right-click copies its settings. Left-click updates settings while keeping wires and drawings. The Q tool also lets you redraw all HUDs, leave all EGP HUDs and mute connection notices. Those controls affect your own view. Saved tool settings may override the fresh defaults.

| Port | Use |
| --- | --- |
| 0 to 512 | Zero uses pixels. Any other value stretches a 512 × 512 layout across the viewport. Use this for older drawings designed for the square canvas. Disconnecting restores pixels. |
| Vehicles | Adds recognized seats from an Advanced Marker’s Entities output or an E2 array of entities. Links persist when the list is emptied or disconnected. |
| Seat, Seats | S&Wire’s live seat inputs. Drivers leave when the seat reference disappears unless another link still supplies it. |
| Clear | A pulse erases the drawing. A running chip can draw again. |
| Wirelink, EGP | Wirelink is permanent. EGP accepts both Graphics and Wirelink inputs. |

Use `egpScrSize(player)` to read a viewer’s viewport. Without a player argument it reads the chip owner’s viewport. One drawing is shared by all viewers. For a group with different resolutions, design for the 512 mode or provide separate drawings. The [Rally dashboard source](Expression2-Examples.md#rally-dashboard) shows how to filter `OnEgpHudConnect` by screen.

![Rally dashboard and a moving tracker on two HUDs in single-player Play](egp-hud.png)

## Reference and acceptance criteria

Compared S&Wire c452b16 with [Wiremod 7d8a34522d78a290c43dc7dd3929e67682ecb65c](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua). The reference files are `wire/stools/egp.lua`, `wire/tool_loader.lua`, `wire/wireshared.lua`, `wire/server/wirelib.lua`, `entities/base_wire_entity.lua`, all four files under `entities/gmod_wire_egp_hud/`, `entities/gmod_wire_expression2/core/egpfunctions.lua` and `entities/gmod_wire_egp/lib/{init,egplib/usefulfunctions,egplib/transmitreceive,egplib/parenting,objects/3dtracker}.lua`.

| Original behavior | Test or in-game check |
| --- | --- |
| Visuals → Screens, EGP v3 → HUD. Shared maximum five, separate allow switch. Solid Dynamic Button, ghost, normal offset 0.25, extra 90° pitch, frozen with prop and world welding off. No dedicated sounds or particles. | Check fresh S&Wire tool and prefab, preview and wall orientation, separate weld controls, loose placement, permission and undo. Check copying and editing S&Wire settings without disturbing existing links. |
| Empty transparent HUD. No initial viewers. Use toggles one player. On connection send existing objects, notify that player, allow disabling notices and disconnecting all. | Check Use twice, off-axis rejection, owner opt-in and guest policy, local redraw of retained content, disconnect all, disable and removal. Repeat with a remote player and late join. |
| Screen pixels by default. Nonzero `0 to 512` maps both axes to the screen. Per-player size queries update after resize and return −1 when unknown. Each client projects 3D trackers from its own camera. | Check both modes, disconnect to zero, change viewport and inspect five markers plus Rally dashboard. Check centered, behind-camera and moving tracked children from two views. |
| Permanent wirelink. Use, driver changes and E2 share a viewer list. HUD enable and toggle act on the chip owner, deferred and throttled per player at 0.1 s. The connection event carries screen, player and 1 or 0. | Wire both Graphics and Wirelink inputs. Compare actual panels, connected users, event arguments, rapid calls, disconnect and invalid requests. Check chip restart, removal and extension gating. |
| Right-click selects HUD then vehicle, Shift continues linking, duplicates rejected. Resolve nearby constrained vehicle, show link marks. Vehicles adds persistent links from valid array members. Driver entry connects, exit disconnects. Duplication remaps vehicles and wires. | Exercise direct, array and legacy Seat and Seats paths, repeated links, empty lists, destroyed chairs, re-entry and duplication. Check Reload requests objects without breaking links. |
| Full object state on connection, client HUD paint each frame, host-managed users and cleanup on leave. | Preserve S&Wire complete host frames, budgets, E2 syntax and local reload. Check no lost edits during reconnect, stale panels or retained viewer references. |

Before implementation, scripted Play showed a default Control Chip with a world weld, a visible owner panel reporting zero users and an invisible panel reporting one after E2 enable. A 1737 × 898 view reported 512 × 512. A forward tracker returned (−8191,−8191). Only three of five markers were visible. Fitting the image to the panel in Play restored all five and the dashboard. The existing 67,079 editor checks passed despite these failures.

## Implementation and verification on 22 December 2026

- [HUD editor checks](../Tests/egphud.csx) passed 27 checks. The complete editor run passed 67,115 checks with zero failures, including the 40 emitter checks. Coverage includes tool defaults, Q help, placement physics, port compatibility, typed E2 arrays, persistent links, a constrained chair, settings validation, projection, event arguments, extension gating and serialized chair and cable restoration.
- [Scripted single-player Play](../Tests/Play/egphud.csx.in) passed in the existing swire_testing scene. The script checked 11 connection changes against the panel count, E2 viewer count and event state. It exercised the Use adapter, enable, toggle, throttling, duplicate linking, Reload, disconnect while seated, re-entry, exit, unlink and the dashboard viewer output. The viewport was 1737 × 898. The existing editor profile had retained Show owner and both weld options from the old tool. The test supplies fresh settings without changing that profile.
- Camera captures showed the Rally dashboard at 80 km/h and 270 degrees. In a separate check all five markers were visible with the 512 input enabled. Two simultaneous HUDs showed the dashboard and a tracker. Moving the target shifted the label from x 868 to x 1115 in viewport pixels. An off-axis Use request left membership unchanged. Undo reduced the HUD panel count from two to one and disconnecting the last viewer reduced it to zero.
- The editor logged a destroyed-scene retention warning, also present in logs before this work. Its cause is unresolved. Panel removal alone does not establish that the engine released the scene.

## Adaptations and remaining checks

S&Wire retains the separate tool, named model picker, settings copy and update, host ownership checks, original extra sockets and optional owner and guest settings. Use requests must come from the player looking at the base within 192 units. E2 controls require write permission and only affect the chip owner. Event delivery runs on the listening chip’s budget with up to 32 changes queued per chip. Empty or invalid player size queries return −1 when no owner or report is available. Remote reports are bounded to 16,384 pixels per axis.

Seat and vehicle providers are sampled every 0.1 seconds. Very short seat transitions between samples can be missed. Direct links are limited to 128 and the constrained search visits up to 64 bodies and examines up to 256 joint entries. Yellow marks use local world lines. S&Wire adds explicit unlink controls while a HUD is selected. Reload redraws the latest replicated frame locally. Connection notices and disconnect all are in Q.

The default layout uses viewport coordinates. To bound texture memory, the rasterizer scales down the backing image above 2048 pixels on its longest side while retaining the same coordinate system. The optional 512 mode fits the whole square image, including text. S&Wire retains its existing object, vertex and command budgets. The ordinary Graphics Screen owner overlay remains separate.

Physical input, sound, manual wall and moving-prop placement, the live duplicator UI, remote guest permissions, simultaneous clients with different viewport sizes, live resizing, late joins and packaged Workshop behavior remain unverified.
