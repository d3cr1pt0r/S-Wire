# Locator · Detection / Beacon

## Reference and acceptance checks

Reviewed [Wiremod 7d8a34522d78a290c43dc7dd3929e67682ecb65c](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua). Paths start in `lua`.

- `wire/stools/locator.lua`, `wire/client/cl_modelplug.lua` and `wire/tool_loader.lua` define a limit of 30, the Powerbox default, Range Sensor and Siren choices and Create Flat to Surface on. Check all three named choices, substitute a compact illuminated puck for the Powerbox, and compare the ghost and placed hull on floors and walls with the checkbox on and off.
- The shared tool and `wire/server/wirelib.lua` handle left-click placement, prop welding, freezing on world by default, loose placement, undo and cleanup. The Locator has no Setup function. Check that changing the mounting choice affects new placements only. S&Wire keeps the label, model picker, copy and update workflow, spawn angle and explicit weld switches.
- `entities/gmod_wire_locator.lua` and `entities/base_wire_entity.lua` supply a solid physics entity with standard duplication, no special use interaction, sounds, effects, ports or measurement timer. `entities/gmod_wire_sensor.lua` requests world position and linear velocity. Check a rotated moving target, link, unlink, loss and reacquisition. Keep the eight S&Wire outputs and wired Position to Target connection.
- `entities/gmod_wire_target_finder.lua` checks the exact Locator class. At `cda472c` a Locators-only Finder chose a Waypoint at 40 units over a Locator at 100 and kept the Waypoint after Locator removal. Require Finder and nearest Beacon Sensor to agree, clear on removal and leave Waypoints available to the general Wire device filter and explicit route links.
- In Play inspect the indicator from above and the side, placement on a moving support, link marks and cleanup. Check physical controls, saves, remote motion and late joins separately.

## Implementation and evidence · 23 December 2026

Locators and Waypoints now share measurements through `SWBeaconPoint`. Their concrete types are distinct. A Locators-only Finder and a nearest Beacon Sensor both ignore the closer Waypoint and clear their targets when the Locator is removed. Explicit Waypoint routes and the Finder's broader Wire devices option remain available.

The default 6.4 × 6.4 × 2.6 unit puck replaces the unavailable Powerbox. The bullseye and side ring are static markings. They do not indicate a connection or emit sound. Create Flat to Surface is a placement preference, so copying a label and housing leaves that choice alone. The host seats the selected hull before welding. World placement freezes by default. Weld to World is optional.

- The full editor suite passed 71,150 checks with zero failures (`SWireTestaa2c22bcd6bf`).
- [Editor checks](../Tests/locator.csx) cover the model tiles, named choices, ghost and hull agreement on floors and walls at 45°, placement defaults, labels, copy, update, invalid models, ports and mixed searches.
- [Locator Play](../Tests/Play/locator.csx.in) passed in a fresh single-player host. Checked the two orientations, a moving welded pair, a Beacon Sensor reading the moving Locator's velocity, undo and target loss. Inspected the rendered models in the [Play capture](locator-mounting.png).
- [Beacon Play](../Tests/Play/beacon.csx.in) passed for sensor placement, link marks, movement, repeated selection, reload and tool switching. A separate duplication check produced two Locator pucks 40 units apart with the same model.
- Physical mouse and keyboard interaction, save and reload of a complete contraption, remote velocity and late joins remain unverified.
