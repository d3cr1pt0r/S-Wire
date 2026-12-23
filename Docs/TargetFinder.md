# Target Finder

Reference [Wiremod 7d8a345](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua) at lua/wire/stools/target_finder.lua, lua/entities/gmod_wire_target_finder.lua, lua/wire/tool_loader.lua, lua/wire/client/cl_modelplug.lua, lua/wire/server/wirelib.lua and lua/entities/base_wire_entity.lua.

## Acceptance checks

- Place the default housing, weld or place loose, update by left click and copy settings. Check the original finder and power box choices, NPCs and red paint enabled, all other filters off, white exclusion color, empty lists, range 1–1000, one channel and one bogey. Reload samples a class and clears on a miss. No sound or beam.
- Place three locators at 80, 140 and 200. Enable Locators. The first scan fills channel 1 with 80 and consumes the only bogey. Next does nothing until the second one-second scan. Next then selects 140 and locks it even outside range or in Ignore. Raise then lower HoldTarget to release. Global Hold skips scans. Check the acquired and locked overlay.
- Repeat with two channels. Verify distinct nearest selections, stable channel identities, cycling from remaining bogeys and fallback on deletion. Check numeric flags, entity outputs and numbered Beacon Sensor position and velocity. Exercise all ten counts and retire higher wires on shrink. No other Finder ports.
- Check alternate class matching independently of category, ignore array and owner exclusion, player names, both Steam ID formats, color inclusion and exclusion, NPC class and prop model lists, vehicles, rockets, both thruster types and hoverballs. Test buddy controls with no CPPI provider as in upstream CheckTheBuddyList.
- Observe red tint on permitted targets from host and client. Check restoration on change, disable and removal, including an intervening recolor. Verify denied objects remain untouched. Check 20 devices, 10 channels and 30 bogeys as server defaults.

## Implementation and evidence

S&Wire implements the numbered validity and entity outputs, paired NextTarget and HoldTarget inputs, global Hold and Ignore. Ignore accepts both entity lists and E2 arrays. Removed Finder-only vector outputs and controls have no replacement aliases. The scan consumes bogeys when filling slots, advances the selector through the remaining list and automatically holds a cycled slot. Zero bogeys follows the clamp in ENT:Setup, despite the conflicting upstream tooltip.

The focused editor run `SWireTest2d72b0e5f5ed` passed 42,216 assertions across Finder, Locator, Beacon ports, picker controls, operation modes, mechanics, devices, component help, mode saves, models, world tips, guides, beacons, Workshop controls and server limits. Tests/beacons.csx covers the scan boundary, automatic lock and release, cycling order, array exclusion, overlay, player color, absent CPPI, deletion and numeric Beacon connections. Tests/parity.csx checks model filtering and tint restoration. Tests/locator.csx checks an independent class match. Tests/modeports.csx checks all ten channel layouts and cable retirement. Source and generator checks passed.

The full editor suite stopped in E2 editing tests, which also failed before the Finder change. A separate CheckTools run failed in general wiring HUD checks. Tests/Play/finder.csx was updated but requires an isolated running host. Physical Reload, multiplayer, live motion, visual paint and all individual target categories remain unverified.

## Sandbox differences

- Sandbox has no CPPI buddy lists. The two options follow Wiremod's no-CPPI branch and leave player eligibility unchanged.
- Reload uses Sandbox entity categories, Wire device names and prefab identifiers. Native NPC classes and assets differ from Garry's Mod. The prop picker selects one model, while filtering supports lists. The second housing uses the small electrical junction in place of the unavailable power box.
- Sandbox permission checks protect players and restricted objects from paint. The host chooses eligible objects and each peer tints the renderer red, preserving subsequent recolors. This does not change the stored prop model or its saved color.

## Placement regression

A saved minimum range of 0 with a maximum of 512, players enabled and NPCs disabled reached host validation and prevented publication in editor test SWireTest45e91710a9ce. The generated tool now bounds both ranges and counts when assigned. The same PlaceRequest test passed after the change, including network publication, ownership, weld, updating the existing finder and Undo. This exercised the host path in an editor scene. Physical left-click in Play remains unverified.
