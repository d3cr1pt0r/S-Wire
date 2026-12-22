# Multi-segment LCD

Choose **S&Wire → Visuals / Screens → Multi-segment LCD**. Pick a housing, then right-click empty space to open the layout editor. Start with **Elevator** or choose **New** for blank glass. The housing sets the physical size. Changing the drawing leaves the mount alone.

## Try a layout

**Test** starts with local example bytes. Click a shape, type a cell and byte with Enter, step through bits, or use **All on** and **Clear**. **Place** returns to the tool. Left-click a surface to place the working layout with clear memory. See the [Write Port walkthrough](../README.md#multi-segment-lcd) or use the [four E2 programs](Expression2-Examples.md#multi-segment-lcd) with **Screen ← Multi-segment LCD.Memory**.

| Layout | What to write with Low bit first |
| --- | --- |
| Elevator | Write 102 at cell 0 for floor 4. In cell 1 use 1 for up, 2 for down, 3 for both or 0 to clear both. |
| Clock | Each digit uses a cell from 0 to 3, left to right. Try 6, 91, 79, 102 and then 1 at cell 4 for **12:34**. Both dots share the last bit. |
| Battery | Add 16 for the case and 1, 2, 4 and 8 for the four bars. Write 16, 17, 19, 23 or 31 at cell 0 for empty through full. |
| RGB matrix | Each of eight rows takes one byte per color. Red starts at 0, green at 8 and blue at 16. Write 255 at cell 8 for a green top row. Add 1 at cell 0 for red beside the first green element. |

## Draw an instrument

- Scroll up to zoom in at the pointer, scroll down to zoom out, right-drag to pan and left-drag to move. Drag across empty glass to select several shapes. Use **Fit selection** to work on a small detail. Set **Snap step** for a grid in the parent’s coordinates. Drag the four corner handles or enter signed bounds.
- Right-click empty glass and choose a tool under **Create** to draw at the pointer. Press **C** over the canvas to repeat the last Polygon or Matrix tool. Click a polygon edge to insert a point, drag the dot or type its coordinates. Press **X** or Ctrl-click a point to remove it. Select the shape itself to delete it. A polygon needs at least three points and its edges cannot cross.
- **Display order** assigns the addresses from top to bottom. A polygon takes one bit. A matrix takes one bit per rectangle, across each row from the top left. Pitch controls the distance between starts of neighboring rectangles. Select a shape or hover over a matrix to read the cell, bit and decimal mask.
- A **Group** moves, rotates, shears and colors its children together. A **Union** starts all its children at the same bit. Put an arrowhead and stem in a Union to light both with one mask. The following item starts after the longest child. **Align** with 8 starts the next shape on a byte boundary. **Offset** with 8 skips exactly eight bits.
- Drag a **Display order** row to the highlighted line. Drop on a Group or Union to nest the item, or on the root to move it back out. Watch the status line for the destination. Hold near either edge to scroll, or use the wheel while holding the row. The drawing stays in position.
- Right-click a shape or row to copy, paste or delete it. Right-click a Group or Union row to ungroup it. Reordering and ungrouping can change addresses. Check the highlighted shapes before uploading. Ctrl+C and Ctrl+V copy and paste at the cursor. Ctrl+Z and Ctrl+Y undo and redo a gesture.
- Use **Fill glass** to stretch across the housing or **Keep proportions** for centered margins. Enter applies a property. Choose **Classic green** to restore the glass and ink colors. A shape or group can override the inherited ink.

**Save** stores a local layout. Type a path such as `Cockpit/Fuel` and choose **Save as** for a copy. **Save and exit** also closes the editor. A star marks local edits. Click a layout to open it and use **×** on its tab to close it.

Under **My layouts**, right-click a save or click **…**. Choose **Reload saved version** for the active layout, or **Delete layout…** and **Confirm delete** to remove a local save. Open copies stay as unsaved drafts. Placed panels and built-in examples are unaffected. Tabs, view positions and snap settings recover locally. Recovery drops device links and test bytes.

**Right-click a panel you own** to open a linked copy. **Live** shows the last published bytes on an unchanged linked layout. An upward arrow marks changes waiting for **Upload**. Upload keeps the existing memory, wires, mount and housing. If the panel has changed, save your draft and download a fresh tab. Outside the editor, left-click a panel to upload or Shift + left-click to place another panel.

## Mounts and controls

Use **R** for 45° turns. Choose **Upright** to stand a monitor on a desk or **Flat to surface** for a wall panel. Both mounting modes respect the attachment options. Scale ranges from 0.25× to 10×. **Shift + R** applies the selected housing, scale and mounting orientation to an existing panel. Check the warning before confirming a change that drops ports.

The first output is always **Memory**. Plain cases have no other outputs. For interactive cases, press **Use** nearby to open the controls. One player can operate a panel at a time. Buttons send 1 while held. Knobs retain their value between −1 and +1. Closing the controls releases held buttons. Disabling **Use controls** keeps the ports wired.

| Housing | Additional outputs |
| --- | --- |
| Small monitor | Knob1–Knob3 |
| Oscilloscope console | Button1–Button4 and Knob1–Knob6 |
| Receiver or Receiver 2 | Knob1–Knob6 |
| Radio | Knob1–Knob8 |
| Keypad | 1–9 |
| Printer panel | Button1–Button12 |

## Reference and implementation

The [plan and behavior inventory](MultiSegmentLCDPlan.md#source-record) pins Wiremod master `7d8a34522d78a290c43dc7dd3929e67682ecb65c` for shared behavior and [PR 3621](https://github.com/whatsavalue3/wire/tree/3c19825b9c0e38ce258daadbbabe01b402dfbff7) for the tool, entity, GPU library and editor. The LCD is an extension outside the master catalog. The [housing inventory](MultiSegmentLCDModels.csv) and [conversion notes](../ThirdParty/Wiremod-models.md#multi-segment-lcd-housings) distinguish the 24 conversions from ten original housings. Seven optional device faces and direct GMod VON import remain outside this implementation.

- S&Wire supplies original examples, a single tabbed workspace, versioned SWLCD1 files and a small monitor by default. Names label nodes. The compiler preserves signed bounds, full Union transforms, inherited colors and sparse addresses. High bit first uses XOR 7. Custom XOR operates on the whole logical bit index, so 8 swaps adjacent bytes.
- The host keeps 4,096 numeric cells. Addresses floor to integers. Invalid reads return zero and invalid writes fail. Reads see writes immediately. The display uses the low byte after nearest-even rounding. Local LuaJIT bit operations gave 2, 2 and 254 for 1.5, 2.5 and −1.5. Native GMod fractional behavior remains unconfirmed. Placement and duplication start clear. Edits and disconnection retain RAM.
- The host checks [budgets](ServerLimits.md#multi-segment-lcd), ownership and revision before accepting a layout. Design chunks and 64-cell display pages carry revisions. The host publishes changed pages at most once per fixed step, including clears. Clients wait for matching parts before swapping layouts. Each client owns the static clipped mesh, private palette and elapsed-time fade. The reference recurrence runs at an equivalent 60 Hz. Distant panels defer glass creation and skip drawing updates until the camera returns.

## Verification

The Linux editor run on 22 December 2026 passed 63,550 assertions across the addon, including 291 in the LCD fixture. Run `python3 Tools/build_devices.py --check`, `python3 Tools/check.py` and, with Play stopped, `python3 Tools/check.py --editor <sbox>`. The following results cover separate parts of the [acceptance plan](MultiSegmentLCDPlan.md#delivery-order-and-acceptance).

| Check | Observed |
| --- | --- |
| [Mounted LCD fixtures](../Tests/multisegmentlcd.csx) | Ordering, transforms, masks, rejection, save/reopen in a transient library, reparent, undo/redo, numbered parts, stale edits, memory ports, bus, coalescing, clears and retaining cables across case changes. A cloned root kept its bounds and began with clear RAM. Disabling removed both renderers and enabling rebuilt one housing and lens. |
| Vulkan camera readback | Four inside corners and the asymmetric up arrow on all 34 housings. Adjacent 8 × 2 and 40 × 4 modules displayed separate layouts. Off segments were distinguishable from the background. Idle textures stayed untouched and a direction change settled after a time jump. |
| [Limits](../Tests/limits.csx), [models](../Tests/models.csx) and [E2](../Tests/e2examples.csx) | Host budget and disabled duplicate refusal, model dimensions, Elevator up/down, battery value and execution of all four templates. |
| [Scripted single-host Play](../Tests/Play/multisegmentlcd.csx.in) | In a fresh local swire_testing game with one player, load the fixture once as a temporary Assets script. It places two Values, a momentary Button, Write Port and Square LCD, connects the four inputs with the Wiring Tool and operates the button. Observed `LCDPlay failures 0 floor 102 direction 1` through a multi-part edit larger than 16 KiB, scope swap, held button, release, retained knob and disabled Use. Stop Play before removing the temporary script. |
| Further Play observations | Linked download opened the edited tab. Local Test toggling left the live arrow alone. E2 drove 102 and 2. A script reload with the editor closed preserved revision 4, link and displayed bytes. The panel drew again after re-enabling. |
| Assets | Source checks and compiled file checks against local Assets passed. The other Workshop addon shared 91 byte-identical assets and no script paths or type names. Installed S&Wire item 3857630523 predates the new LCD scripts. |

### Stress sample

The [optional benchmark](../Tests/Play/lcd-benchmark.csx.in) runs as a temporary Assets script with Play stopped. After five warm-up ticks it measures 30 scene ticks of 20 ms each, including scripted writes, simulation and local display updates. The changing workload alternates every visible cell between 255 and 0 every tick.

| Layout | Panels | Idle ms/tick | Changing ms/tick |
| --- | ---: | ---: | ---: |
| Elevator | 1 | 0.031 | 0.209 |
| Elevator | 20 | 0.044 | 1.268 |
| RGB matrix | 1 | 0.017 | 1.402 |
| RGB matrix | 20 | 0.042 | 19.775 |

The sampled panel published zero changes during each idle interval and 30 during each changing interval. Serialized designs used 1,367 and 345 bytes respectively. The last header plus one encoded page used 114 ASCII characters before network overhead. Timing varied across runs. Twenty rapidly changing RGB matrices also took about 34 ms per tick in an earlier run. Treat this workload as expensive. These are isolated editor timings. Multiplayer bandwidth, dedicated host cost, GPU memory and client frame time still need measurement.

### Editor interaction checks

[The LCD editor Play fixture](../Tests/Play/lcd-editor.csx.in) uses a transient Elevator layout. It checks that native drag scrolling is disabled and the preview matches the canvas size and pointer offset. It also exercises edge scrolling, the drop marker and address update, shape and vertex gestures, undo counts, zoom, creating a Matrix on empty glass and deleting it from the tree. It calls the gesture handlers directly.

For a pointer check, open Elevator and drag **A Top** after **C Lower right**. Keep the left button held while scrolling both ways and pausing at each edge. Check that the line follows the row under the pointer and that **A Top** reads **0.2** on release. Undo, then drag a segment and one of its dots. Check that the cursor stays visible and ends at the release point. Grab a Matrix and a polygon off-center. Each should keep its size and keep the grabbed point under the pointer throughout the drag. Right-click the shape, copy it and paste on empty glass. Right-drag across the same spot and check that only the view pans.

### Remaining checks

The editor reported retained swire_testing scenes 30 seconds after each of two scripted Play runs that also hot-loaded temporary scripts. The first run exposed a stale test callback. The fixture now disposes its hook and the callback error did not recur. The retention warning still appeared on the second run. An empty Play run without injected fixtures did not reproduce it. The cause remains unresolved. Check scene lifetime with normal tool placement and a second client before drawing conclusions about cleanup.

Use the [Play scenarios](MultiSegmentLCDPlan.md#delivery-order-and-acceptance) for simultaneous users, foreign edits, interrupted transfers, late join, disconnect while pressed, true Sandbox duplication with restored cables, mount contact and undo on moving props, sound, keyboard focus and the full disk recovery workflow. The corner checks sample front views. They leave oblique clipping and translucent overlaps for visual review. Run the package comparison from the [README](../README.md) against an updated installed item and repeat the two-panel check with only the packaged addon mounted.
