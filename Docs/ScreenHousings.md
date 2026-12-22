# Screen housing checks

Reference [Wiremod 7d8a345](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua). The six tools use WireScreenModels from `wire/client/cl_modelplug.lua`. The client uses `wire/wiremonitors.lua` and `wire/gpulib.lua` to locate the face and map its coordinates. S&Wire uses the [converted models and measured openings](MultiSegmentLCDModels.csv) for the four requested families. The selected model, mount and active display are independent of the wire state.

| Tool under lua/wire/stools | Entity under lua/entities | Acceptance |
|---|---|---|
| consolescreen.lua | gmod_wire_consolescreen/ | Check rotated lens, memory page, register 2022 and constant physical glyph size while growing the grid on one model. |
| digitalscreen.lua | gmod_wire_digitalscreen/ | Keep pixel memory on housing changes. Check aspect overrides, square pixels, scale and opposite corners. |
| egp.lua | gmod_wire_egp/ | Map the full logical canvas to the selected face. World and cursor coordinates must agree. Keep HUD and emitter separate. |
| textscreen.lua | gmod_wire_textscreen.lua | Center wrapped messages on glass. Change housing without changing the message. |
| oscilloscope.lua | gmod_wire_oscilloscope.lua | Fit the trace to the glass. Check sweep, hold and XY mode without changing the sampling code. |
| characterlcd.lua | gmod_wire_characterlcd/ | Fit character rows and cursor, preserve foreground, background and memory. |

For each tool check every offered model (four designs for resizable surfaces and 22 sizes for fixed screens, plus 12 additional models for Character LCD and Oscilloscope), the tool preview, model-only replacement, right-click copy and a duplicate. Compare the body bounds, contact plane, collider and opening on the smallest PCB2, portrait panel, largest board and both recessed monitors. Look along the face for clipping. Connect a live wire, swap with Shift+R, verify continued output and check the same device from another client. The four common families have no controls, sounds or additional ports. Character LCD and Oscilloscope add five modules and seven interactive housings.

## S&Wire sizing and verification

Console and Digital default to **Flat panel**. Each design scales to the same active area. Extra Console cells grow the corresponding axis, and character size scales both axes. Digital scale enlarges both axes without changing the pixel data. The mount stays on the back of the model.

Text and Graphics default to the large framed monitor. [Oscilloscope](Oscilloscope.md) starts on the upright small monitor with three knobs. [Character LCD](CharacterLCD.md) starts on the upright small monitor and draws 18 × 24 cells on a dedicated texture. Text Screen uses rendered font metrics. The graphics canvas and oscilloscope use the entire opening. Their X and Y scales can differ on rectangular screens.

- Editor coverage includes picking, applying and copying every housing on each tool, collider and surface bounds, scaled grid dimensions, text metrics, EGP origin, pixel retention and rendered edge samples. See `Tests/models.csx`, `Tests/console.csx` and `Tests/digital.csx`.
- Scripted single-player checks in `swire_testing` showed a Console row on PCB, Digital colors on PCB2, an EGP circle on a recessed monitor, wrapped text on a portrait panel, a landscape sweep and two full LCD rows on a 1 × 1 PCB2. Projecting an EGP point back onto its logical canvas differed by less than 0.001 units. The sweep exposed texture wrapping at the border, covered by the new scope corner test.
- Physical tool input, duplication, live multiplayer and visual inspection of every combination remain manual checks.

## Additional surfaces

At the same Wiremod revision, `wire/stools/{screen,rt_screen,graphics_tablet}.lua` use WireScreenModels. Check the matching `entities/gmod_wire_*.lua` paths for the numeric rows, camera material and normalized pointer respectively. Interactive Prop uses its own model-specific controls upstream. S&Wire keeps the configurable Interactive Panel and fits its readout and physical control zones to the selected glass. The Counting Board is a local example with one rigid body and four readouts.

Check that each resizable tool has a single page with four distinct designs, and that changing designs preserves the writable grid or the tablet's requested outer size. Check pointer coordinates at opposite corners, numeric rows, RT material and feed, panel ports, and the counting circuit after a model change.

In scripted Play the framed board showed a running total, the portrait numeric display showed both rows, and the landscape panel displayed its control counts. A PCB tablet and a two-color PCB2 Digital Screen were placed alongside them. A wired RT Camera feed filled the small framed RT Screen.
