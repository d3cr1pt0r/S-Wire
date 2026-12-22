# Holo Grid

## Reference and acceptance checks

The reference is [Wiremod 7d8a34522d78a290c43dc7dd3929e67682ecb65c](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua). The relevant files are `wire/stools/{hologrid,holoemitter}.lua`, `entities/gmod_wire_{hologrid,holoemitter}.lua`, `entities/base_wire_entity.lua`, `wire/tool_loader.lua`, `wire/client/cl_modelplug.lua` and `wire/server/wirelib.lua`.

| Original behavior | Acceptance check |
| --- | --- |
| Visuals → Holographic, 20 grids, Siren model, miscellaneous model picker, Use GPS coordinates off. Surface placement, solid physics, weld or leave loose, undo and cleanup. No dedicated sounds, effects or delay. | Check fresh settings, model and limit in the editor. In Play try a floor, wall and moving prop, change model, check collision, silence, undo and removal. Keep Sandbox placement and the named model picker. |
| Setup sets the current coordinate mode. Player Use toggles once per press. UseGPS is numeric. Normal Wire outputs send changes, disconnect sends zero. Overlay shows (GPS) or (Local). | Check held Use and release, unchanged zero, negative and changed nonzero values, disconnect from both levels, reapply local and GPS, copy settings, world tip and live Q and inspector help. |
| Reference accepts an entity. Local coordinates follow its position and orientation or the grid when unset. GPS ignores the reference without forgetting it. Duplication saves mode, reference and wiring. | Rotate and move a marked prop, change modes, remove the reference and check projection. Serialize a toggled grid and its cables. Check a restored emitter and grid together. |
| Right-click an emitter then a target from either tool. Choosing the emitter again or the world unlinks. A grid removes Local and its cable. Other cables survive, unlink restores Local unwired. | Check direct link, same target, replacement, cancellation, self and world unlink, wired fallback, surviving cables and deletion. Check player permissions and remote view in multiplayer. |
| The Grid tool's Reload handler intends to clear Reference but dereferences a cleared variable. | R cancels selection first. When idle on a grid, disconnect only Reference. Preserve UseGPS and outgoing links. Verify a new reference can be connected. |

S&Wire keeps the additional Grid and Out outputs. A direct link overrides a wired grid. See [Holo Emitter](HoloEmitter.md) for point flags, playback and rendering. The original grid has no outputs.

Before the fix, isolated Lua and C# checks reproduced a steady zero undoing Use, disconnect restoring the initial GPS option and a local settings update leaving GPS active. Copying the editable fields also lost the toggled mode.

## Verification on 22 December 2026

- The first [editor run](../Tests/hologrid.csx) failed 13 of 15 checks, including cascading failures after the wrong mode persisted. The editor initially retained an old compiled housing. Recompiling the prefab confirmed the Siren default. Two further checks reproduced saved cables overriding the manual mode when their sources started up. The grid now saves the last input level separately from the active mode.
- The full S&Wire suite passed 66,005 checks in editor 26.12.18. Grid checks include live Q and inspector help, copy, settings validation, wired toggles, negative levels, disconnect, rotated and moving references and scene serialization with remapped cables.
- The [single-player fixture](../Tests/Play/hologrid.csx.in) passed in the existing swire_testing scene. It used the tool’s placement requests, scripted right-click and Reload controls, player Use requests and the world unlink request. It checked the surviving Z and UseGPS wires, retired Local wire, cancellation, reference removal and reconnection, and the projected position after moving and rotating the grid. Camera captures showed the Siren, tool hints, moving beam and both mode labels. A follow-up script reload exposed a stale callback in the initial fixture. The final fixture disposes the callback and passed a fresh run and reload.
- Physical mouse and keyboard interaction, listening for unintended sounds, manual wall and prop welds, undo, the Sandbox duplicator UI, remote clients and Workshop builds remain unverified.
