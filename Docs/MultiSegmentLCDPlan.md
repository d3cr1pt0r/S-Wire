# Multi-segment LCD for S&Wire

22 December 2026 · Proposal for review · S&Wire base `1f0e14d655aca31c8b139295bfea439ad134c2fa`

Add **Multi-segment LCD** beside Character LCD in **S&Wire → Visuals / Screens**. A player designs the shapes on the glass once. A circuit then turns each shape on or off. A battery symbol, a curved tachometer, watch digits and an elevator arrow can all use the same device. The shape stays faintly visible while off and darkens with a short delay when energized.

Keep Character LCD for text, Seven Segment for separate physical bars, Digital Screen for pixels and Graphics Screen for EGP drawings. Each new LCD is one physical device with one memory link, regardless of how many shapes it contains. The reference models the visible behavior of segmented glass. It has no voltage, common-electrode scanning, AC drive, backlight electronics or controller command protocol.

## First circuit to build

Use the author's [elevator example](https://github.com/user-attachments/assets/d139b7ad-2887-48d9-9ac4-f0d0e1360773) as the first visual target. Ship an original editable **Elevator** layout. The following address map is proposed for S&Wire. The author's saved layout is absent from the branch.

1. Pick **Elevator** and **Flat panel → Square**. Preview the floor number and direction with **Test**. Left-click a wall to place the panel. Its live memory starts at zero.
2. Place a **Write Port**. With the Wiring Tool, select its `Memory` input, then the LCD's `Memory` output. Feed `Address` from a Value set to 0, `Data` from a Value set to 102 and `Clk` from a momentary Button. Press and release. A **4** stays on.
3. Set `Address` to 1 and `Data` to 1. Press again. The up arrow appears beside the 4. Write 2 for down or 0 to clear both arrows. The digit stays put.
4. Right-click the panel with the LCD tool. Select the arrow, reshape it, test both directions and upload. The wiring and current floor survive. Save a local copy for another build.

| Cell | Bits in order from bit 0 | Example values |
|---|---|---|
| 0 | A top, B upper right, C lower right, D bottom, E lower left, F upper left, G middle, then one alignment bit | 63 shows 0, 6 shows 1, 102 shows 4, 127 shows 8 |
| 1 | Up, Down. Each arrow uses a Union of several polygons so one bit drives every piece of that arrow. | 0 clears, 1 up, 2 down, 3 both |

For an E2 smoke test, wire **Screen ← Multi-segment LCD.Memory** and **Direction ← Value.Out**. This proposed example assumes the Elevator layout and default bit order. Add it to the example tests with the preset.

```csharp
[Input] Wirelink Screen;
[Input] float Direction;

void OnInput(string name)
{
    if (!Screen.IsValid()) return;
    Screen[0] = 102;
    Screen[1] = Direction > 0 ? 1 : (Direction < 0 ? 2 : 0);
}
```

## Source record

[Wiremod master at 7d8a345](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua) has a [Character LCD](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/stools/characterlcd.lua) and no Multi-segment LCD. [PR 3621](https://github.com/wiremod/wire/pull/3621) was open when checked. Use [whatsavalue3/wire at 3c19825](https://github.com/whatsavalue3/wire/tree/3c19825b9c0e38ce258daadbbabe01b402dfbff7) for this extension and master for shared Wiremod behavior. The PR changes nine Lua files and adds no models, textures or example files.

| Evidence | What it establishes |
|---|---|
| Fork [tool](https://github.com/whatsavalue3/wire/blob/3c19825b9c0e38ce258daadbbabe01b402dfbff7/lua/wire/stools/multisegmentlcd.lua), [shared definitions](https://github.com/whatsavalue3/wire/blob/3c19825b9c0e38ce258daadbbabe01b402dfbff7/lua/entities/gmod_wire_multisegmentlcd/shared.lua) and [server entity](https://github.com/whatsavalue3/wire/blob/3c19825b9c0e38ce258daadbbabe01b402dfbff7/lua/entities/gmod_wire_multisegmentlcd/init.lua) | Defaults, create/update, upload, Memory, use, duplication and retransmission |
| Fork [client entity](https://github.com/whatsavalue3/wire/blob/3c19825b9c0e38ce258daadbbabe01b402dfbff7/lua/entities/gmod_wire_multisegmentlcd/cl_init.lua) and [GPULib](https://github.com/whatsavalue3/wire/blob/3c19825b9c0e38ce258daadbbabe01b402dfbff7/lua/wire/gpulib.lua) | Bit allocation, polygon geometry, two layers, color lookup, fade, batching and cleanup |
| Fork [canvas and help](https://github.com/whatsavalue3/wire/blob/3c19825b9c0e38ce258daadbbabe01b402dfbff7/lua/wire/client/segment_editor/mslcdeditor.lua), [editor frame](https://github.com/whatsavalue3/wire/blob/3c19825b9c0e38ce258daadbbabe01b402dfbff7/lua/wire/client/segment_editor/wire_mslcd_editor.lua) and [author's editor image](https://github.com/user-attachments/assets/b2fc2c47-1785-4b1f-8d21-9c5fdfdb561a) | Tools, hierarchy, file browser, tabs, snapping, properties, colored matrices and bounds |
| Master [tool loader](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/tool_loader.lua#L28-L277), [base entity](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/entities/base_wire_entity.lua#L459-L509), [WireLib](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/server/wirelib.lua#L946-L1120) and [net registration](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/wireshared.lua#L521-L565) | Surface placement, physics, welding, undo, wire restoration and joining clients |
| Master [screen catalog](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/client/cl_modelplug.lua#L38-L153), [monitor definitions](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/wiremonitors.lua) and [interactive props](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/entities/gmod_wire_interactiveprop.lua) | Which models have a screen, where its face sits and which controls provide outputs |

## Tool and editor

| Setting | Reference | Proposed S&Wire behavior |
|---|---|---|
| Housing | Small TV, `monitor01b.mdl` | Native **Small monitor** with three knobs by default. Separate thumbnail picker for modules, flat panels, monitors and control panels. |
| Layout | Empty Group, bounds −256 to +256 on both axes, zoom 5, Polygon selected | Offer **Elevator** on first use with a one-click **Blank** option. New blank documents use the reference bounds. Fit to the available canvas on first open. |
| Mounting | Create flat off, surface ghost, weld unless walking, world weld preference, solid physics | **Upright** or **Flat to surface**. Default upright for a monitor, flush for flat modules. Keep S&Wire Attach to surface and Attach to world. Preview the actual contact plane and orientation. |
| Face and segment colors | Background RGBA (148, 178, 15, 255), foreground (45, 91, 45, 255) | Two color pickers with alpha, reset to **Classic green**. A group can override the foreground. |
| Interactive | On where supported | Enable **Use controls** only for a housing with widgets. List its exact ports before placement. |
| Bit order | XOR mask 0, range 0–255 | **Low bit first**, **High bit first** (7) and **Custom XOR**. Show the resulting addresses. |
| Snap | 0, adjustable through 128 | Off initially. Grid, decimal step entry and common increments. Snap in the selected parent's coordinate system. |
| Limit | 20 per player | Add `max_multisegmentlcd` to Utilities → S&Wire → Player Limits. Apply the existing host exemption and duplicate batch rules. |

**Tool actions.** Right-click empty space or choose **Open layout editor** to resume. Right-click an accessible device to download a new tab containing its design, bounds and appearance. Left-click places the active design or updates the targeted LCD. Shift + left-click forces a new copy. R rotates the ghost in 45° steps. Use Shift + R for a deliberate housing change. A normal upload preserves the body, mount, ownership and wires. Show which controls will disappear before a housing change. Keep geometry, colors, bit order and housing independently editable.

**Editor layout.** Use the [E2 workspace](../Assets/swire/e2/documents.csx) as a pattern for a separate, resizable, tabbed editor. Keep the saved layouts independent of E2 programs. A single workspace with new tabs replaces the fork's multiple editor windows.

```text
  New   Open   Save   Save As   Undo   Redo      Design | Test      Upload
  Library        Elevator  ×     Watch  ×                  Display order
  ───────────    ┌─────────────────────────────────────┐   ▾ Floor     0.0–0.6
  My layouts     │       ─────                         │     Align     1 byte
  Examples       │     │       │            ▲          │   ▾ Up        1.0
    Elevator     │       ─────             ███         │   ▾ Down      1.1
    Clock        │     │       │            ▼          │   ─────────────────
    Battery      │       ─────                         │   Up  ·  Union
    RGB matrix   └─────────────────────────────────────┘   Position   Color
                 Cell 0 [102]   Cell 1 [1]    Clear        Bit 0  ·  Mask 1
```

- **Canvas** supports wheel zoom, right-drag pan, left-drag move or marquee, C to create the selected shape at the cursor, edge click to add a vertex, drag to move a vertex, X or Ctrl-click to delete and Ctrl+C/V to copy and paste at the cursor. Give each action a visible tool or context menu. Drag the bounds or type min/max coordinates. Allow fit to selection and fit to glass.
- **Tree** supports select, insert, rename, copy, paste, remove, reorder, reparent and ungroup. Highlight the same items on the canvas. Preserve their visual positions when reparenting. Detect cycles. Warn about changed addresses, especially when ungrouping a Union. Allow undo and redo for whole gestures.
- **Properties** show name, position, vertex coordinates, matrix counts, spacing, cell dimensions, rotation, shear, color override, bit padding and alignment where applicable. Show the selected shape's effective cell, bit and decimal mask. For matrices show the hovered cell. For shared addresses highlight every driven shape.
- **Test** lets players click a segment, enter a byte, step through bits, turn all on or clear. Offer a read-only live view for a linked panel. Test data stays local and never reaches a contraption. Save, Save and Exit, Upload and Place have distinct effects. Keep unsaved and unuploaded indicators separate.
- **Library** supports folders, search, new/open, reload, Save As, tab restore and per-tab recovery. Save a versioned S&Wire document with tree, bounds, palette and bit order. Keep view position, zoom, snap and workspace preferences local. Discard target bindings on recovery. Import from a placed device into a copy. Direct import of GMod VON files is a separate compatibility task requiring real sample files.
- **Focus** follows [E2 tool handling](../Assets/swire/e2/tool.csx). Suppress movement, firing, spawn menu shortcuts and competing overlays while editing. Restore controls on close, tool change, death and respawn. Provide explicit Upload while open. Use normal S&Wire feedback for saves and tool actions. The fork plays a UI sound on save. The LCD itself has no custom sound, particle or mechanical effect.

## Layout and memory contract

Build one deterministic compiler for editor, placement preview, host validation and client rendering. Walk the ordered tree depth first with an absolute bit cursor initially zero. Keep stable editor IDs separate from address order. Compile transformed shapes, colors, draw order, physical addresses and a reverse map from each driven bit to every affected shape.

| Node | Behavior |
|---|---|
| Polygon | One bit for one filled simple polygon, including concave outlines. Start with a triangle. Accept either winding. Reject self-intersection and zero area. |
| Matrix | One bit per rectangle, left to right then top to bottom. Start at 4 × 4 with 7 × 7 rectangles on an 8 × 8 pitch. Cell dimensions and pitch are independent. |
| Group | Consume children sequentially. Compose translation, rotation in degrees and X/Y shear. Inherit color until overridden. Restore the parent transform and color after the group. |
| Union | Each child starts at the same bit. Continue after the greatest child end. Two polygons can share one bit. Two rows of eight in separate child matrices can share eight bits. Retain each shape's color. |
| Align | Advance to the next multiple of the requested bit count, staying put if already aligned. Default 8. Require a positive integer. |
| Offset | Skip a fixed number of bits without drawing. Default 8. Zero is a no-op. |

For logical bit `i`, use `physical = i XOR mask`, `cell = physical >> 3`, `bit = physical & 7`. Test the value with `1 << bit`. The mask applies to the **whole index**. Mask 8 exchanges neighboring bytes. Mask 7 sends the first shape to bit 7 even in a one-shape layout. Allocate from the highest remapped address, including holes. Never reorder shapes by position or optimize away padding. The fork exposes eight visible bits per cell. Configurable packing is on the PR wish list.

**Ports.** Derive `SWMultiSegmentLcd` from [SWMemoryEndpoint](../Assets/swire/memory.csx). Override `DefinePorts` to declare `p.Reference( "Memory" )` first and only the applicable numeric widget outputs after it. Skip the inherited declarations that would add `AddrRead` and `Out`. Override host `Step` and output release for this device. The ordinary panel has **zero inputs and one output**. Keep the optional S&Wire Wirelink tool behavior separate. Use existing [Write Port](../Assets/swire/data.csx), Read Port, address buses and [E2 indexed access and WriteCell](../Assets/swire/e2/links.csx). No new E2 extension or segment-specific pins are required.

**Storage.** The fork floors addresses, rejects negatives, keeps the numeric value and tests its low eight bits for display. Preserve raw finite values for reads, including 256, which displays all off. Empty reads become zero in S&Wire. Specify deterministic rounding for fractional data against a GMod reference probe before freezing those tests. Use a proposed fixed 4,096-cell host store, independent of the current layout. Reject nonfinite or out-of-range addresses and nonfinite writes. A successful write is immediately readable. Blank, disconnected and edited displays keep stored cells until overwritten or removed. New spawns and duplicates start clear.

**Reference discrepancies to resolve deliberately.** The working shape in the canvas is `POLY = 2`. Shared constants also name 2 as text, yet no text renderer or text tool exists. Treat names as labels. The editor transforms both Groups and Unions, while the client's `DrawUnion` translates only and restores red from `oCrq`. Some masked bits also fall outside the client's update loop. Use the editor's transform intent, per-shape colors and complete remapped addresses. The fork saves bounds but its file loader skips restoring them. Round-trip all four signed bounds. Cover these choices with fixtures.

## Physical models and controls

The [model inventory](MultiSegmentLCDModels.csv) covers the union of both screen lists. Master has 85 distinct paths including six conditional entries. The fork has 84 and omits the GPS. Of the 85, 32 have MDLs in Wiremod. I ran the mesh and texture readers from [the S&Wire converter](../Tools/import_wire_models.py) in memory with file writes disabled. **31 decoded**, including the five LCDs, both Kobilica monitors, 17 Cheeze PCBs and seven device faces. The Blacknecro plasma calls for a CS Office material outside the archive. The other 53 models are external. The CSV records source-space LOD 0 spans before reorientation, triangle counts, monitor definition lines, widget names and proposed treatment. Decoding only establishes source availability.

### Housings to ship

Start with the five [Fasteroid/Bull LCDs](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/models/fasteroid/bull). Preserve the casing, pins and logo. The size names identify the original module shape. They impose no character grid or resolution limit.

| Picker name | Source | Body spans X × Y × Z | Glass width × height from [monitor bounds](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/wiremonitors.lua#L219-L223) |
|---|---|---|---|
| LCD 8 × 2 | lcd1 | 8.992 × 3.151 × 1.125 | 6.22 × 2.04 |
| LCD 16 × 2 | lcd2 | 15.221 × 3.151 × 1.125 | 12.43 × 2.04 |
| LCD 16 × 4 | lcd3 | 15.221 × 5.252 × 1.125 | 12.43 × 4.13 |
| LCD 20 × 4 | lcd5 | 18.336 × 5.252 × 1.125 | 15.56 × 4.13 |
| LCD 40 × 4 | lcd4 | 33.909 × 5.252 × 1.125 | 31.13 × 4.13 |

- Add **Framed monitor** in small and large, the two PCB families grouped by size, and a thin **Flat panel** in square, landscape and portrait formats. Use S&Wire screen scaling with a proposed default of 1× and range 0.25–10× within Sandbox placement bounds. Scale the mount, collider, lens and preview together. Keep the seven small device faces optional after the main families work.
- Give every housing a stable key, picker name, thumbnail, body resource, mount origin, collider bounds, local face center, right/up axes, width, height, surface offset and control profile. Transform the face through the same axis changes and recentering as the mesh. The LCD glass is offset to leave room for the logo. Calibrate with labeled corners and an asymmetric arrow. Keep one Rigidbody and a simple body collider. Segments carry no collision or network objects.
- Use the selected screen rectangle to map the design to the glass. Default **Fill glass** matches the fork's independent X/Y scaling. Offer **Keep proportions** with centered margins. Clip at the active rectangle and preview the result on the chosen housing. Never let a layout edit change the physical footprint.
- Convert from the pinned Wiremod assets into a dedicated model directory with editable OBJ, ModelDoc, VMAT, texture and metadata files. Reuse identical materials. Keep existing [model IDs](../Assets/swire/models.csx) intact. Extend [asset checks](../Tools/check.py) and [conversion notes](../ThirdParty/Wiremod-models.md) with sources, authors, license record, changes and missing dependencies. Use native designs for external equivalents. The CSV explicitly lists omitted props. Exact visual coverage of all external GMod models is outside this proposal.

### Interactive housings

The upstream screen list intersects the widget registry in seven models. The default monitor actually has three knob outputs. **Use** opens its control panel. A shape drawn on the LCD cannot be pressed to generate a wire event.

| Native housing profile | Numeric outputs after Memory |
|---|---|
| Small monitor | Knob1–Knob3 |
| Oscilloscope console | Button1–Button4, then Knob1–Knob6 |
| Receiver and Receiver 2 | Knob1–Knob6 |
| Radio | Knob1–Knob8 |
| Keypad | 1 through 9 |
| Printer panel | Button1–Button12 |

Build these as original s&box panel variants with matching controls. Knobs start at zero and span −1 to +1 with four decimal places. Buttons send 1 while held and 0 on release. The fork creates ports from the model before applying its Interactive checkbox. Keep ports stable when disabled, block Use and release held buttons. Keep existing knob values. On model change, close the panel and use [S&Wire output reconciliation](../Assets/swire/core.csx) to retire only vanished controls. Preserve Memory.

Use a direct Component press adapter following [adapters.csx](../Assets/swire/adapters.csx) and the [Interactive Panel](../Assets/swire/controls.csx) pattern. Its first knob is called `Knob` and uses 0–1, so supply this LCD's own names and ranges. Grant one nearby user at a time, show who is using it and throttle opening to once per 0.1 s. The host checks caller, distance, current session, widget and range. Release on close, range loss, death, disconnect, disable or removal. Keep use permission separate from design editing.

## Rendering and networking

**First technical check.** In mounted Breen, put two different layouts on adjacent panels. Verify per-panel dynamic textures, alpha, point sampling and front-face orientation in Play and in a compiled package. Test a static segment mesh with indexed state lookup if the scripting surface permits it. Otherwise use a fixed lens mesh and a cached shape mask with an LCD shader. Decide from an actual mounted test before building the full editor. For overlapping translucent shapes, preserve ordered compositing with cached coverage spans if a single ID texture loses lower layers.

- Compile geometry on layout change. Triangulate concave polygons once, expand matrices within budget and separate a shape's color from its control bit. Keep high-contrast edges, a faint rear impression and a slight front-layer separation like the fork. Use a dedicated LCD material with proper depth occlusion and independent alpha. [SWDisplayTexture](../Assets/swire/displays.csx) demonstrates material ownership. The [Digital Screen shader](../Assets/shaders/swire_digital.shader) only samples RGB.
- The reference updates within 512 units, once per draw. Its intensity recurrence is `0.92 × previous + 0.01 + (on ? 0.07 : 0)`. The steady states are 0.125 and 1.0. Use elapsed time with `target + (previous - target) × 0.92^(60 × seconds)` for a 60 Hz reference. Preserve the source alpha blend separately. Advance only changing bits until settled. Skip hidden work and catch up on re-entry. No frozen distant state, per-frame layout parsing, continuous texture uploads on idle or full-screen replication.
- The host owns the accepted design, revision, raw memory and widget values. Clients own editor drafts, preview bytes, fades and graphics resources. Keep existing write access, E2 quota and distance checks. Coalesce visible byte changes once per host fixed step, comparing against the last published value. The fork asks to flush every 10 ms. Reads observe writes immediately even between flushes.
- Send validated layout and appearance on creation/change and initial sync. Replicate versioned sparse byte blocks, including transitions to zero. A late join or re-entry needs a matching snapshot plus newer deltas. Stage by revision and swap atomically. Never apply old bytes to a new layout. No network traffic from editor gestures or fade animation.
- Follow [placement](../Assets/swire/placement.csx), [spawn checks](../Assets/swire/spawn.csx) and E2's targeted edit requests. Generic placement settings cap at 16,384 characters. Keep those settings small. Use bounded, numbered chunks for larger designs with timeout, cancellation and a single pending transaction per player. Validate on the host before publish or replacement. Recheck tool owner, target edit rights, range, attachment, limits and expected revision at commit. A rejected or stale edit leaves the previous screen intact and the draft recoverable.
- **Initial budgets to measure** are 512 nodes, nesting depth 16, 128 vertices per polygon, 8,192 expanded shapes, 32,768 addressable bits, 32,768 triangles per front layer and 64 KiB of serialized design. Limit total covered work for overlapping shapes. The fork's transport caps are 60,000 compressed bytes and 1 MiB decompressed. Its editor permits matrix axes up to 1,024. Check products, coordinates, transforms, positive bounds and bit arithmetic before allocation. Reject invalid content with the offending node highlighted. Tune figures from multiplayer measurements. Put adjustable budgets under Utilities → S&Wire → Screen Limits.
- Store validated design and settings on the duplicable root. Include the layout in saves and restore it before cables reconnect. Keep live RAM, use locks, test state, pending uploads and client resources transient. Revalidate pasted data and count the complete batch. On replacement, disable, undo, removal and scene teardown, dispose of obsolete meshes, bitmaps, textures and material copies, close panels and clear pending transfers. Rebuild on re-enable and check hot reload.

## Delivery order and acceptance

Write fixtures and expected results first. Keep each milestone playable. Record automated results, native Play observations, two-client results and package checks separately.

| Milestone | Work and evidence required to advance |
|---|---|
| 1. Reference fixtures and rendering probe | Capture a fork baseline for the elevator, RGB matrices, shared shapes, fractional writes and fade. Run the two-panel rendering check. Verify the smallest and widest module faces before committing to a render path. |
| 2. Working elevator | Add `multisegmentlcd` to [build_devices.py](../Tools/build_devices.py), generated Outputs prefab, spawn entry and catalog. Use a custom placement mode like E2. Add the layout compiler, memory endpoint, limit and initial panel. Run both first-circuit recipes. Inspect actual Wiring Tool ports and debugger. |
| 3. Editor and persistence | Implement all six node kinds, undo, hierarchy, properties, local library, Test and revision-checked upload. Design a concave battery from Blank, save, reopen, place, download, modify and re-upload. Verify non-centered bounds and no input leakage after closing. |
| 4. Housings and controls | Convert and calibrate the full chosen set. Check the preview against every placed model, upright and flush on wall, floor and moving prop. Verify each profile's output list, knob extremes, button release, disabled use, housing swap, rotation, attach, undo and cleanup. |
| 5. Multiplayer and performance | Two players test simultaneous Use, unauthorized update, stale tabs, interrupted upload, late join, out-of-range return, disconnect while pressed, duplication, quota refusal and deletion. Measure host step time, upload bytes, client frame time, graphics memory and cleanup with 1 and 20 idle, blinking and matrix-heavy displays. Require zero steady-state LCD updates when idle and bounded recovery after bursts. |
| 6. Player help and package | Add Elevator, Clock, Battery and RGB matrix layouts with wiring recipes and E2 examples. Use [guide.csx](../Assets/swire/guide.csx)'s `Link` helper, a per-layout address inspector, [world tips](../Assets/swire/tiptext.csx) and debugger labels. Update README totals, coverage, server settings and attribution. Verify mounted editor and Workshop contents, compiled shader, materials, model references, examples and inline UI styles. |

**Automated regression set** in `Tests/multisegmentlcd.csx`, registered in [Tools/check.py](../Tools/check.py), plus the existing guide, limits, E2 example and model suites.

| Fixture | Expected result |
|---|---|
| Polygon, 2 × 2 matrix, Align 8, Offset 3, polygon | Bits 0, 1–4 in row order, then 11. Final mask 8 in cell 1. |
| Union of 1-bit and 3-bit children starting at bit 5, followed by a polygon | Both children start at 5. Final polygon uses bit 8. Shared shapes keep separate colors and nested transforms. |
| One polygon, masks 0, 7, 8 and 255 | Respectively cell.bit 0.0, 0.7, 1.0 and 31.7. Test partial bytes, padding and clearing. |
| Raw memory and interfaces | Address 1.9 writes cell 1. Negative and over-limit writes fail. −1 lights all eight bits, 256 lights none and reads back 256. Same results through Write Port, Read Port, bus and E2. |
| Design integrity | Reject malformed trees, singular transforms, zero alignment, invalid polygons, oversized matrix expansion and stale revisions without changing the last good layout. Save/reopen, copy, duplicate and hot reload preserve order and bounds. |
| Rendering and regressions | Same fade at equal elapsed time at 30, 60 and 144 Hz. Check alpha, inactive shapes, clipping, overlap and cross-panel isolation visually. Re-run Character LCD, Seven Segment, Digital, Console, Graphics and Interactive Panel checks. |

Run `python3 Tools/build_devices.py --check` and `python3 Tools/check.py`. With Play stopped, run `python3 Tools/check.py --editor <sbox>`. Follow with the Play scenarios above and `python3 Tools/check.py --workshop <installed-item> --against <other-item>` on a packaged build. Check the published file list for developer documents, test artifacts and local drafts.

**Evidence so far.** Source inspection, two author images and read-only model decoding. The feature, GMod behavior probes, s&box rendering, multiplayer and packaging remain untested. Refresh both revisions before implementation if the open PR changes.
