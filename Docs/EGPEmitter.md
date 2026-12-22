# EGP Emitter

## Using the emitter

Place **Visuals / Screens → EGP Emitter**. Rotate it with R before placement so the upright sign faces the audience. The red cog shows where the drawing will appear. Use **Finish line** in the E2 examples and wire `Board` to `EGP`. Press Use on the E2 chip to start the countdown. Pressing Use on the emitter base sends the player through `User` for one simulation step.

For a moving sign, turn off **Freeze on placement** and turn on **Weld to props**. **Weld to world** attaches to the map independently. Changing placement options leaves existing physics alone. Right-click a base to copy its settings. Left-click to update the drawing mode without rewiring.

| Input | Effect |
| --- | --- |
| Scale | The initial 128-unit square scales from 5.12 to 256 units. Wire 1 for the original size. Unplugging sends zero and leaves the smallest size. |
| Position | Replaces the initial local offset of (0,0,71). Each axis is limited to ±150. Unplugging resets it to (0,0,0). |
| Angle | Replaces the 90° roll. Supply pitch, yaw and roll in degrees. Older Vector cables still work. Unplugging resets all three angles to zero. |
| Clear | Pulse to erase the startup image or current objects. A running chip can draw again. |

Use the permanent `Wirelink` output for a Wirelink input. `EGP` still connects to Graphics and Wirelink inputs. With **Use render target** checked, the drawing scales around its center. Uncheck it to anchor the top left at Position plus (−64,0,64).

**Draw emitters for me** and **Extra emitter draw distance** apply to your view. The extra margin expands the culling bounds without enlarging the drawing. Aim at a base and press R to rebuild one drawing locally, or use **Reload all emitter drawings** in Q.

## Reference and acceptance checks

Reference [Wiremod 7d8a34522d78a290c43dc7dd3929e67682ecb65c](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua). Read `wire/stools/egp.lua`, `entities/gmod_wire_egp_emitter.lua`, `entities/gmod_wire_egp/{init,cl_init,shared}.lua`, `entities/base_wire_entity.lua`, `wire/gpulib.lua`, `wire/server/wirelib.lua`, `entities/gmod_wire_expression2/core/egpfunctions.lua` and the EGP library's `init.lua`, `egplib/{objects,parenting,usefulfunctions,transmitreceive}.lua` and `objects/3dtracker.lua`.

| Wiremod behavior | Acceptance check |
| --- | --- |
| Visuals → Screens, EGP v3 → Emitter. Five EGPs shared with screens and HUDs. Separate allow switch. Dynamic Button housing, ghost and solid physics. Place along the normal by 0.25 units with an extra 90° pitch. Default frozen, prop and world weld off independently. | Use the separate Sandbox EGP Emitter tool. Check fresh settings, model, rotated support, wall and floor transforms, loose, frozen and welded placements. Check undo, removal and ownership in Play. |
| Transparent 512 square, initially a cog and EGP 3. Default RT centered at local (0,0,71), roll 90°, width 128. Direct mode draws from local offset plus (−64,0,64). Left click an existing emitter to switch modes without losing objects. | Check center, corners, size and visibility on both sides of a mode change. Verify custom transforms, right-click copy, cables, saved settings and clearing an untouched drawing. |
| Scale clamps to 0.04–2. Position replaces the offset and clamps each axis to ±150. Angle replaces the local rotation. Unlink sends a typed zero even when different from the spawn defaults. | Exercise real cables with zero, negative, oversized and fractional inputs. Check rotation, position, disconnect and reconnection. Keep S&Wire's Clear and EGP ports and vector compatibility. |
| Permanent wirelink and User entity. Simple Use emits the player until the next Think. No dedicated sounds or particles. | Enumerate sockets, wire a chip, press Use on the housing, check a single host step and release. Verify rejected distant requests and removal. |
| Per-viewer cursor and 3D tracker projections. A tracker behind the eye is hidden. Direction +1 accepts targets between eye and plane, −1 accepts targets beyond it. | Compare two eye positions and both directions, corner and center rays, cursor parents, moving targets and device rotation. Use the actual display plane for transformed builds, where upstream helpers assume the initial plane. |
| Client draw switch and 0–5000 extra render bounds. Reload can request one or all object lists. Render targets released on disable or removal. | Check personal controls, hide/show, expanded bounds, local redraw of one or all replicated frames and teardown. Check the Finish line example visually in Play. |
| Original object messages are queued per player, delayed after creation and resent on late join. Duplication restores wires. | Retain S&Wire host authority, complete frame replication, existing graphics budgets and E2 syntax. Verify changed and unchanged frames, late joins and duplication separately. |

Before implementation the single-player Finish line example projected flat on an upward-facing emitter. Editor probes measured center (0,0,4), wired (160,−160,15) producing (150,−150,19), and width 128 after Scale disconnect. The original Lua entity with stubbed engine services gave center height 71, roll 90, clamped Z 15 and width 5.12 on zero.

## Implementation and verification on 22 December 2026

- [Editor tests](../Tests/egpemitter.csx) passed 40 focused checks. The complete editor run passed 67,079 checks with zero failures. Coverage includes actual tool and prefab defaults, both help views, settings validation, typed and legacy inputs, permanent Wirelink drawing, projection math, tracker parallax and movement, both weld switches, loose placement and serialization with remapped cables.
- [Single-player Play](../Tests/Play/egpemitter.csx.in) passed in the existing swire_testing scene. The script used placement requests, checked the base trace, exercised Reload, received one User tick, rejected an off-axis request and reached FINISH via the placed chip. The initial fixture left the chip loose and it fell out of reach. The corrected fixture freezes the chip. A separate placement and Sandbox undo returned the scene from three emitters to two and restored the panel count.
- Camera checks showed the startup graphic and direct drawing upright. Switching to cached mode retained FINISH. A separate margin comparison showed drift at large settings, fixed by keeping render scale tied to the drawing width. Test marks at margins 0, 1000 and 5000 then matched in size and alignment. The capture below uses a separate camera and the two bases repositioned on the floor after the countdown.

![Startup graphic and Finish line in single-player Play](egp-emitter.png)

## Adaptations and remaining checks

The cached mode uses one transparent 512 × 512 texture. Direct mode uses up to eight ordered world-panel layers, batching further objects into the last layer. Both use the S&Wire rasterizer and clip to the canvas. The startup cog is an SVG approximation. Reload redraws the latest replicated state locally. It does not request new object messages. Clients calculate visible cursor and tracker projections from their camera. Host E2 queries retain the requested player or owner's perspective.

Shared budgets remain 128 objects, 64 polygon vertices and an estimated 262,144 command bytes per second per chip. Wiremod defaults are 300 objects, 1024 vertices and 10,000 bytes per second per player. Raising them would require a separate review of frame sizes, queue behavior, networking and rendering cost across screens, HUDs and emitters.

Physical keyboard and mouse interaction, listening for unintended sounds, manual wall and moving-prop placement, the Sandbox duplicator UI, remote viewers, late joins, distance culling at the edge of a map and Workshop builds remain unverified.
