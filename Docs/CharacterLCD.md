# Character LCD

## Reference and acceptance inventory

Compared with [Wiremod 7d8a345](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua). Paths below are relative to lua. The baseline S&Wire revision was 92f1486. In solo Play it lost both low-clock writes, overwrote a memory edit every tick with Clk held, left 146 blank and blinked every half second with 1019 set to 3.

| Source | Behavior and acceptance check |
|---|---|
| wire/stools/characterlcd.lua, wire/tool_loader.lua | Start at 16 × 2, original green palette, monitor, upright, interactive, limit 20. Check default and saved presets, 1–56 columns, 1–16 rows, both color pickers, flat placement and ghost. Place, update, copy, weld to prop and world, duplicate and delete. Use S&Wire angle, right-click copy and Shift+R model replacement. |
| wire/client/cl_modelplug.lua, wire/wiremonitors.lua | Check face, collision and contact for every S&Wire housing, including the five modules and seven interactive substitutes. The screen list excludes receiver 01a with switches. Model selection leaves the chosen grid alone. |
| entities/gmod_wire_characterlcd/{shared,init}.lua, wire/server/wirelib.lua | Deliver CharAddress 0, Clk 0, Char 65 and 66. Expect AB and cursor 2 in memory. Clk 1 requests display and writes the last Char at CharAddress, giving BB. A subsequent direct Z must survive held Clk. Reset clears even at 0. Check Contrast and address bounds. Preserve S&Wire Memory wirelink, AddrRead and Out. |
| entities/gmod_wire_characterlcd/cl_init.lua, wire/gpulib.lua | Test 0–1002, RGB 1003–1008, grid 1009–1010, type 1011, reserved 1012–1013, direction and scroll 1014–1015, contrast 1016, row and screen clear 1017–1018, cursor 1019–1022, redraw 1023. Verify buffered writes, blink interval, height, overlay, shaded cells, original font, polygons 128–160, Unicode fallback and no bleed between displays. Release client textures on disable. |
| entities/gmod_wire_interactiveprop.lua, entities/base_wire_entity.lua | Use a supported housing, verify exclusive access, names, press/release, knobs −1 to 1, close, distance, disable and disconnect. Disabled interaction retains ports. Changing housing removes obsolete connections and retains matching ones. No LCD-specific sound or particle effect. Check late join and competing users separately. |
| Tests/guide.csx, Tests/e2examples.csx | Run the embedded HI program and Pocket ticker. Refresh after memory writes. Verify model-specific help on tool and inspector. |

Use the original client's wrapped cursor and rightward shift for both host and display. The original host clamps the cursor to 0–1023 and its right-shift loop omits the negative step. Keep valid dimensions within the 1024-pixel texture and 1003 data cells. Register 1023 requests a redraw on a high write. Preserve that request across a short pulse, use the S&Wire host step and replicate the committed page for late joiners. Cursor blinking runs locally.

## Implemented behavior and differences

- The default monitor uses background RGB (148, 178, 15) and foreground RGB (45, 91, 45). Use opens three knobs. Interactive models use the same host-authorized controls as Multi-segment LCD. S&Wire supplies substitute meshes for the external models and keeps its existing screen families.
- Old cables named `Character` and `Clear` bind to `Char` and `Reset`. The timing changes still apply. In particular, changing Reset back to zero clears again. Existing E2 programs that relied on automatic redraw should finish each batch with `Screen[1023] = 1;`. Connect Screen to the LCD's Memory output. Pocket ticker and Parcel scale include this step.
- Tool updates reapply the dimensions and palette. Shift+R changes only the housing. Copies keep the configuration and start with empty character memory. Named presets store the housing, colors, grid, interaction and flat placement locally. The S&Wire label, angle and weld settings stay independent.
- [Character masks](../Assets/swire/lcd/characterfont.csx) use the upstream font and polygons. The point-sampled renderer uses monochrome masks with shaded backgrounds and a cursor overlay. The original Source font blur is omitted. Other Unicode characters depend on the engine's font fallback. Registers 1012 and 1013 store values without a cache action, as in the reference.

## Verification

- Source, generator and editor checks passed with 67,035 assertions across the addon. [Character LCD checks](../Tests/characterlcd.csx) exercise writes, control registers, blink timing, all 33 symbol masks, a rendered cursor over A, scrolling, preset serialization, renamed cables, duplicate isolation and view cleanup. [Model checks](../Tests/models.csx) cover all 34 housings, their placement tool and inspector help, geometry, settings copy and model updates.
- [Scripted solo Play](../Tests/Play/characterlcd.csx.in) in swire_testing reported zero failures. The test placed a monitor and a flat module, read memory through a cable, drove a knob, swapped to a scope housing, held and released a button and returned to the monitor. Camera captures showed dot-matrix text, shaded green cells and geometric symbols. The shared [Multi-segment LCD fixture](../Tests/Play/multisegmentlcd.csx.in) also passed.
- Outstanding checks include physical placement and Use, saving presets from the menu across restarts, actual saved-world reload, multiplayer contention, late join and a Workshop build. The scripted control check calls the host methods directly. It does not exercise a physical click or drag.
