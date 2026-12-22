# Graphics Screen

Place **Visuals / Screens → Graphics Screen** and **Chips, Gates → Expression 2**. Open **Dial** on the chip. In the Wiring Tool select the chip's `Display` input, then the monitor's `EGP` output. The startup cog gives way to a moving gauge. The chip draws the face once and updates the needle.

- A fresh tool starts with the large framed monitor, flat against the surface and frozen. Turn off **Create flat to surface** to stand it upright. Turn off **Freeze on placement** to leave it loose or let it follow a welded prop. **Weld to props** and **Weld to world** work independently. Saved tool settings can override these defaults.
- **Transparent background** lets the housing show through empty areas. Left-click to update a screen without clearing its objects or cables. Placement orientation, welds and freezing take effect when placing a new screen. Right-click copies the device settings. Shift + R applies the selected housing.
- With the Graphics Screen tool selected, press **R** while aiming at a monitor to rebuild its drawing locally. Use **Reload all Graphics Screen drawings** in Q to refresh all physical monitors in your view. Away from a monitor, R rotates the preview.

| Port | Use |
| --- | --- |
| Clear input | Pulse to erase the startup image or every drawing object. A running chip can draw again. |
| EGP output | Connect a Graphics or Wirelink input on your E2 chip. |
| Wirelink output | Permanent connection for an E2 Wirelink input. |
| User output | Press Use on the monitor to send the player entity for one simulation tick. The output then returns to an empty entity. |

![Single-player Play showing startup, Dial and the transparent response to Use](graphics-screen.png)

## Draw and update an object

This example creates a dial on connection. Change a Value connected to `Degrees` to rotate the needle. The circle is the parent. The triangle's coordinates are relative to its center.

```csharp
[Input] Graphics Display;
[Input] float Degrees;
EgpObject face;

void OnInput(string name)
{
    if (!Display.IsValid()) return;
    if (name == "Display" || !Display.egpHasObject(face))
    {
        Display.egpClear();
        face = Display.egpCircle(1, vec2(256,256), vec2(200,200));
        face.setColor(11,28,44,255);
        EgpObject needle = Display.egpTriangle(2, vec2(0,-150), vec2(42,75), vec2(-42,75));
        needle.setColor(240,88,64,255);
        needle.parentTo(face);
    }
    face.setAngle(-Degrees);
}
```

A handle identifies a screen and slot. Reusing the slot changes what that handle addresses. Keep handles inside the chip. For example, `face.setAngle(-Degrees)` and `Display.egpAngle(1,-Degrees)` update the same object. Look up both forms in the [generated API reference](Expression2-API.md#graphics).

See the [example library](Expression2-Examples.md#graphics-and-hud) for the full scripts and wiring.

| Editor example | What to connect or try |
| --- | --- |
| Dial | Connect Display and watch the needle. Out is the current angle. |
| Rangefinder | Move an object above the chip to change the reading. |
| Treasure radar | Place props nearby and use the chip to select a target. |
| Rally dashboard | Connect Display to EGP HUD.EGP, press Use on the HUD and try two Values for Speed and Heading. |
| Finish line | Connect Board to EGP Emitter.EGP and use the chip to start the countdown. |
| EGP compass | Connect a Value to Heading to rotate a parented pointer. |
| EGP chart | Connect a Signal to replace the demo wave. Freeze holds the last 16 samples. |
| EGP pages | Toggle Page to swap two saved drawings. |
| EGP cursor | Aim at SELECT as the owner. Reload toggles the Selected output. |
| EGP tracker | Connect Target to Entity Marker.Entity. Look through the screen toward the target. |
| EGP monitor | Connect Feed to a Digital Screen's Memory output. Run RGB noise on a second chip. Published counts graphics batches, independent of changes in the source image. |

## Drawing model

- Slots run from 1 to 128. New objects draw in creation order. Use `egpOrder`, `egpOrderAbove` or `egpOrderBelow` to change it. `hide()` preserves the object. `remove()` detaches its children and frees its slot.
- Default coordinates run from (0,0) at top left to (512,512) at bottom right. Positive angles rotate counterclockwise in degrees. `egpResolution` takes opposite corners. `egpScale` takes the X range followed by the Y range. Published positions have half-unit precision within ±8191.
- Boxes and rounded boxes take full dimensions. Circles and wedges take radii. Use numeric size for line width, text height or the omitted wedge angle. Fidelity ranges from 3 to 180. Color and alpha channels range from 0 to 255.
- Triangles are polygons. Polygons, outlines and line strips take up to 10 direct Vector2 arguments or an Array with up to 64 vertices. Use `setVertices` to replace them or `egpAddVertices` to extend the shape. Local vertices rotate about the mean of the original points.
- Use `egpParent` with a slot or two handles. Cycles are rejected. Parent a visible object to a 3D tracker to follow a world target. Physical screens and emitters project trackers separately for each viewer. A physical screen’s `egpParentToCursor` follows the local player’s aim. `egpCursor(player)` returns the specified player’s coordinates or the minimum of each axis minus one on a miss.
- Text is capped at 256 characters. TextLayout uses approximate wrapping and up to 32 lines. Alignment values 0, 1 and 2 mean start, center and end. The renderer accepts Inconsolata, Arial, Verdana, Tahoma, Roboto, Consolas, DejaVu Sans and Times New Roman. Actual glyphs depend on installed fonts.
- Use `egpSaveFrame` and `egpLoadFrame` with a name or number. Up to eight drawings belong to the running chip. Restarting or replacing it discards those snapshots.
- Screen materials sample the latest available bitmap of another same-owner screen. File materials are restricted to `wiremodels/expression_2_exprssn.png` and `wiremodels/bull_gates_standard_gate.png`. Scripts cannot supply SVG markup or arbitrary file paths.

## What differs from Wiremod

The port follows the [screen functions](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/core/egpfunctions.lua) and [object methods](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/core/egpobjects.lua). The [comparison table](Expression2-Wiremod.csv) checks signatures, not rendering equivalence.

The host batches Graphics Screen and EGP HUD drawings at up to 10 Hz. The [EGP Emitter](EGPEmitter.md) publishes edits on the host simulation step. Physical screens and emitters update tracking points independently of the retained drawing. Physical screens and emitters rasterize at 512 × 512. HUDs use viewport pixels by default. Each chip has a 262,144-byte/s command allowance based on estimated costs, up to 16 pending screens and 16 subscriptions. This estimate excludes transport overhead. `egpQueue()` counts pending screens. `egpClearQueue()` can roll back unpublished single-writer edits. Shared batches are preserved. `OnEgpQueue` signals host publication, with no confirmation of remote presentation.

Graphics Screen’s built-in HUD is an owner overlay. The separate [EGP HUD](EGPHud.md) supports Use, E2 viewer controls, linked drivers and a `0 to 512` input for square layouts. **EGP Emitter** places the same canvas in the world with local `Position`, `Angle` and `Scale`. Connect either device’s `EGP` output like a Graphics Screen. `egpScrW`, `egpScrH` and `egpScrSize` report the player’s viewport dimensions. Arbitrary Source materials and per-vertex texture coordinates are unavailable. Image materials use rectangular placement and two filtering modes. Text metrics, outline hit tests and view-dependent projections can differ from Garry's Mod.

## Physical screen review and acceptance checks

Compared S&Wire f0076e3 with [Wiremod 7d8a34522d78a290c43dc7dd3929e67682ecb65c](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua). The reference under `lua/` includes `wire/stools/egp.lua`, `wire/tool_loader.lua`, `wire/client/cl_modelplug.lua`, `wire/server/wirelib.lua`, `wire/gpulib.lua`, `entities/base_wire_entity.lua`, `entities/gmod_wire_expression2/core/egpfunctions.lua`, and the following files in `entities/gmod_wire_egp/` — `init.lua`, `shared.lua`, `cl_init.lua`, `lib/init.lua`, `lib/egplib/{objects,parenting,transmitreceive,usefulfunctions}.lua` and `lib/objects/3dtracker.lua`.

| Original screen behavior | Acceptance check |
| --- | --- |
| Visuals → Screens → EGP v3, type Screen. Large Wire monitor, model picker, flat ghost aligned to the surface, optional 90° upright placement with model-specific offsets. Frozen solid physics, prop and world weld off independently. | Check fresh settings, picker, wall and floor orientation and seating, loose physics, independent welds, undo and removal. Retain the separate S&Wire tools, model names, rotation, label and copy workflow. |
| Screen allow switch and shared five-device limit. Owner assigned at spawn. Duplicate restores model, transform and wiring. Object sends wait briefly on spawn. | Check default limit, family, permission, host placement and owner-only edits. Check copying with right-click and that old settings and cables still work. Check actual duplication separately in Play. |
| No inputs. Permanent Wirelink and User entity outputs. Simple Use sends the player until the next Think. No dedicated sounds or particles. | Connect an E2 Wirelink input, test a real drawing and check the legacy EGP and Clear ports. In Play aim at the face, press Use, count one host step and reject off-axis presses. Check saved optional Wirelinks for duplicate ports. |
| 512 × 512 logical coordinates with centered shapes by default, black backing under the drawing by default, optional transparency, anisotropic filter. Red cog and EGP 3 appear before drawing without occupying slots. Left-click changes transparency. | Sample startup pixels, first clear, retained foreground and background alpha. Change transparency, copy, reload and swap models without losing wires or drawings. Verify the surface in Play. |
| Each viewer projects trackers and cursor parents. Direction filters on the fraction along the eye-to-target ray. Cursor misses outside the face or from behind return the scale minimum minus one. | Round-trip rotated and scaled points. Check front, back, parallel and off-face rays, near and far targets, moving camera and moving targets. Confirm eye motion does not republish objects. |
| Always transmitted. Ordered updates, delayed full state on join, reload menu for current or all targets and objects. Finalize GPU and remove wires on deletion. | Rebuild local textures from the latest complete synchronized frame with R or the Q action. Check retained state and cleanup. Test a remote late join separately. |

## Verification on 22 December 2026

Before the changes, a fresh tool had both weld switches on. The editor probe found a movable body, no startup drawing, no Use adapter and neither original output.

- [Graphics tests](../Tests/graphics.csx) passed 60 checks. The complete editor suite passed 67,149 checks with zero failures. The focused checks cover fresh settings, Q controls and live help, the inspector guide, placement, both welds, output types, real E2 drawings, clear, transparency, housing changes, reload, cursor misses, tracker movement, cleanup and save restoration with both cables remapped. The first save test exposed a temporary material path. The monitor now binds its own texture to a shared material. The restored screen retained both cables and regenerated the startup bitmap.
- [Scripted single-player Play](../Tests/Play/graphics.csx.in) passed in the existing `swire_testing` scene. The test placed three monitors and two chips using tool requests. The center screen received Use through its press handler. Its User output and the receiving E2 each reported exactly one tick. An off-axis request failed as expected. The right monitor displayed WELCOME over the housing via Wirelink. Reload rebuilt the moving Dial. A separate upright placement and undo changed the screen count from three to four and back to three. The image above uses a separate camera. The existing EGP HUD and EGP Emitter Play scripts also passed after the shared code changes.
- S&Wire uses a 512 × 512 texture, an approximate startup cog, and per-renderer filtering. The physical screen starts with anisotropic sampling. Settings 0 and 1 select point sampling, 2 and 3 select filtered sampling. Reload uses the latest replicated frame and recreates the local texture. It sends no object request. The host still resolves E2 position queries from the owner's perspective when no player is specified. The existing per-chip command budget and object limits remain in place. Wiremod defaults to 300 objects, 1024 vertices and 10,000 bytes per second per player.
- Physical keyboard and mouse interaction, manual moving-prop placement, the live duplicator UI, listening for unintended sounds, a second player's permissions and view, remote late joins and Workshop packaging remain unverified.
