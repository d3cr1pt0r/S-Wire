# Graphics Screen

Place **Visuals / Screens → Graphics Screen** and **Chips, Gates → Expression 2**. In the Wiring Tool select the chip's `Display` input, then the screen's `EGP` output. Open **Dial** for a moving gauge. The screen retains the drawing, so a chip can make the face once and change just the needle.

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
- Use `egpParent` with a slot or two handles. Cycles are rejected. Parent a visible object to a 3D tracker to follow a world target. Physical screens use the owner's eye for trackers and `egpParentToCursor`. Emitters project them separately for each viewer.
- Text is capped at 256 characters. TextLayout uses approximate wrapping and up to 32 lines. Alignment values 0, 1 and 2 mean start, center and end. The renderer accepts Inconsolata, Arial, Verdana, Tahoma, Roboto, Consolas, DejaVu Sans and Times New Roman. Actual glyphs depend on installed fonts.
- Use `egpSaveFrame` and `egpLoadFrame` with a name or number. Up to eight drawings belong to the running chip. Restarting or replacing it discards those snapshots.
- Screen materials sample the latest available bitmap of another same-owner screen. File materials are restricted to `wiremodels/expression_2_exprssn.png` and `wiremodels/bull_gates_standard_gate.png`. Scripts cannot supply SVG markup or arbitrary file paths.

## What differs from Wiremod

The port follows the [screen functions](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/core/egpfunctions.lua) and [object methods](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/core/egpobjects.lua). The [comparison table](Expression2-Wiremod.csv) checks signatures, not rendering equivalence.

The host batches Graphics Screen and EGP HUD drawings at up to 10 Hz. The [EGP Emitter](EGPEmitter.md) publishes edits on the host simulation step and updates tracking points independently. Physical screens and emitters rasterize at 512 × 512. HUDs use viewport pixels by default. Each chip has a 262,144-byte/s command allowance based on estimated costs, up to 16 pending screens and 16 subscriptions. This estimate excludes transport overhead. `egpQueue()` counts pending screens. `egpClearQueue()` can roll back unpublished single-writer edits. Shared batches are preserved. `OnEgpQueue` signals host publication, with no confirmation of remote presentation.

Graphics Screen’s built-in HUD is an owner overlay. The separate [EGP HUD](EGPHud.md) supports Use, E2 viewer controls, linked drivers and a `0 to 512` input for square layouts. **EGP Emitter** places the same canvas in the world with local `Position`, `Angle` and `Scale`. Connect either device’s `EGP` output like a Graphics Screen. `egpScrW`, `egpScrH` and `egpScrSize` report the player’s viewport dimensions. Arbitrary Source materials and per-vertex texture coordinates are unavailable. Image materials use rectangular placement and two filtering modes. Text metrics, outline hit tests and view-dependent projections can differ from Garry's Mod.
