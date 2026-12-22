# Holo Emitter

## Try it in Play

Place a **Holo Emitter** facing up. Set **Max fade time** to 0. Use **Tools → Wirelink** on the emitter to add its Wirelink output. Open **Holographic atom** in the [Expression 2 Library](Expression2-Examples.md#holographic-atom), place the chip, and wire its **H** input to **Holo Emitter → Wirelink**. Aim at the chip and press **Use**. The gold nucleus and three orbits stay attached to the emitter as it moves.

![A gold nucleus and cyan and violet electron orbits drawn with a Holo Emitter in Play](holo-emitter.png)

To make a trail using ordinary wires, turn on `LineBeam` and connect `Pos` to a Pointer Receiver. Move the pointer across a surface. Each change adds one dot. Turn on **Keep latest dot** for a steady cursor when you stop moving. Set `GroundBeam` to 1 to shine a beam from the emitter to each new dot.

## Reference and acceptance plan

Wiremod [7d8a34522d78a290c43dc7dd3929e67682ecb65c](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua) from the local source archive. Read `wire/stools/{holoemitter,hologrid}.lua`, `entities/gmod_wire_{holoemitter,hologrid}.lua`, `entities/base_wire_entity.lua` and the placement, limits, port adjustment, cleanup and duplication helpers in `wire/tool_loader.lua` and `wire/server/wirelib.lua`. This revisits the earlier [port layout pass](ModePortEvidence.md#29-holo-emitter).

| Upstream behavior | Acceptance check |
| --- | --- |
| Visuals → Holographic, range model, miscellaneous model picker and presets, limit 10. Place on the hit surface with normal alignment, weld or leave loose, undo and clean up. Solid physics, no emitter shadow or effect sounds. | Check fresh tool, build, edit and copy settings. In Play try a wall and a movable prop, undo, check the picker, shadow, silence and removal. |
| Right-click emitter then entity. Same emitter or world unlinks, reload cancels the second step. Copy saves link and cables. Grid removes Local, changing away restores it. | Check direct link, relink, grid deletion, saved pair, surviving bent wires and obsolete Local wire. Test both steps with physical controls in Play. |
| Pos is one vector change. Each changed X, Y or Z draws immediately. Start at zero, no point. World by default, white RGB 255, FadeTime and Size 1, beams and Clear off, Active on. Style changes alone never draw. | Deliver multiple changes before a tick, include duplicates, mix Pos with axes and inspect saved styles. Check Q and inspector help. |
| Memory compatibility output. Floor cell addresses. Write 0 to draw every time, read 0 returns 1. Cells 1–3 stage XYZ, 4 Local, 5–7 RGB, 8 FadeTime, 9 LineBeam, 10 GroundBeam, 11 Size, 12 Clear, 13 Active. Flags accept any nonzero. | Round-trip all registers, reject unsupported writes, issue multiple same-tick strobes and verify independent snapshots. |
| Broadcast batches every 0.3 s, evenly spaced playback, RGB bytes and hundredths of seconds and size clamped to 0–100. Clear held purges. Active hides while collection and aging continue. | Inspect pending and visible samples, order, time spacing, clear before delivery, hidden draws and expiry. Compare host and remote client in multiplayer. |
| Linear alpha over FadeTime, zero disables fade. Separate viewer cutoff at 5 s, slider 0–100 with zero disabling cutoff. Keep latest dot off by default, when on the newest stays bright until replaced. | Test independent cutoffs, zeroes, replacement after expiry and gaps. Move a reference after drawing. Grid reference forces local, GPS releases it. |
| Camera-facing light sprite at Size. Laser from frame origin at Size, outgoing line to next at twice Size. Both use the starting sample’s color and fade. Expiring a middle point breaks the line. | Check geometry and gap handling. In Play inspect dots, beams, depth, camera motion, thin and large sizes, fading, color changes, offscreen emitter and cleanup. The player requested a new holographic treatment. |

## S&Wire differences

- Every position change now records a point. This replaces the earlier **Keep Points** switch and continuous box. For an old moving marker, use **Keep latest dot** and a short fade. XYZ now defaults to world coordinates. Wire Local before changing coordinates for relative drawings.
- The cutoff and keep-latest checkbox belong to each placed device and copy with the tool. Wiremod stores them per viewer. The cutoff removes old dots without accelerating the fade. A zero cutoff does not cancel a nonzero FadeTime.
- The host broadcasts up to 1,024 samples per batch. Zero interval sends on the next simulation step. Each viewer keeps at most 2,048 samples per emitter, including scheduled points. Clear also cancels pending samples. RGB channels clamp to byte range. Late joiners start with new batches.
- Use the named Sandbox model picker, normal placement, weld options, Shift + right-click copy and host access checks. Reload on an idle emitter also clears the direct link. A wired Grid takes over when the direct link is gone. Grid GPS uses world coordinates for ordinary samples. A dot explicitly marked Local through cell 4 still follows the grid in GPS mode.
- S&Wire keeps the additional Grid and Draw inputs, Out active flag and numeric Memory count. Add the separate Wirelink socket for cell access. The new additive material uses a camera-facing core, halo, scan lines and a moving highlight. One local draw handles the projection without colliders, shadows or sound.

## Verification on 22 December 2026

- A pre-change editor probe staging two cell-0 writes in one step found zero stored points at the default settings, Local 1, FadeTime 0 and Size 2.
- [Focused checks](../Tests/holo.csx) passed, including multiple writes per tick, independent snapshots, timing, zero limits, expiry gaps, pinned replacement, inactive capture, history eviction, update and copy, vector and axis wiring, repeated Draw, cleanup and the library project. Camera readback checked beam color, dot transparency, a later point extending the drawing, hide/show and clear. The [mode tests](../Tests/modeports.csx) cover direct and wired grids, GPS, reference changes, obsolete wires and saved pairs.
- Editor 26.12.18 passed 65,972 checks with zero failures. Source generation, local compiled-asset checks against Assets and whitespace checks passed. No Workshop upload was performed.
- In scripted single-player Play, the first model-based implementation showed stale geometry. The final live draw showed the full 49-point spiral from two camera angles and replaced it with a single amber dot and ground beam. The image above shows the atom fixture against a temporary backdrop. A separate Play run placed the emitter with the tool, linked and reselected a grid, unlinked via the world, ran the actual library chip through its Use event, counted 112 points and visibly moved the projection and beam origin with the grid.
- Pending physical checks include Q and inspector interaction, surface placement and weld options, undo, reload cancellation and listening for unintended sounds. Remote clients, visibility over long distances and published builds remain unverified. In multiplayer, compare point order and fade on both views, move the linked prop, hide, clear during a batch and reconnect a viewer.

### Saved tool placement regression

The previous tool stored 600 seconds in Sandbox tool preferences. Restoring that value bypassed the slider and the host rejected the placement. Reproduced with the saved payload before the fix. The tool now maps 600 to the new 5-second default, bounds other finite values to 0–100 and keeps zero. The host still rejects out-of-range packets. Scripted local Play using the restored tool settings placed one networked emitter from an initial count of zero. Physical clicks and remote clients remain unverified.
