# Waypoint acceptance

Compare against [Wiremod 7d8a345](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua). Paths start in lua.

- In wire/stools/waypoint.lua, wire/client/cl_modelplug.lua and wire/tool_loader.lua check Detection/Beacon, 30 per player, Powerbox, Range Sensor and Siren, range 150 (1–2000), Auto-link previous off and Create Flat to Surface on. Place with either button, test flat and edge alignment, weld to props, freeze on world, undo, update only range on left-click. Check auto-link across an update and after enabling it between placements. No special use action, copy gesture, sound or placement effect.
- In entities/gmod_wire_waypoint.lua right-click a source then click either button on its destination. Check repeated selection, self-links, invalid target ending selection, Reload ignored during selection and clearing the aimed link otherwise. Aim with any tool inside 4096 units for a scrolling white beam of width 8. Check loss of aim, range and deletion.
- Check zero inputs and only Waypoints [ARRAY]. Start with self, then connect A to B to C and read the same ordered entities at every point. Test a branch, cycle, replacement, split, deletion and a wired array consumer. Check standard base_wire_entity.lua cleanup and duplication of the range through wire/server/wirelib.lua. No custom route duplication is registered.
- In entities/gmod_wire_sensor.lua check two independent sensors, strict distance below range, current position on arrival, next provider velocity, next position on the following 40 ms sample, and terminal unlink. Verify overlapping points, moving props and remote observers. The upstream velocity call after terminal unlink can dereference nil. Use zero velocity when no next provider exists.

## Implementation and evidence · 23 December 2026

The host maintains one ordered array per connected group and publishes a new snapshot on a merge or split. The Waypoints cable carries entity values. Each sensor advances independently and samples at the first physics tick at or after 40 ms. The last sample remains when a route ends with automatic locator search off. The Waypoint tool exposes the model picker, Range, Auto-link previous and Create Flat to Surface. Walk skips welding. Removed Next, waypoint vector and velocity ports, and the sensor's Restart and Arrived. There is no conversion for old wiring.

The Powerbox is a locally authored replacement for the unavailable Source prop. Range sensor and Siren use the mounted models. The beam uses the s&box Physgun material. A self-link has no visible span. The sensor returns zero velocity on terminal unlink. Other Beacon Sensor modes are outside this Waypoint pass.

- The full editor suite passed 70,142 checks with zero failures (SWireTestad0a2ea463e8). [Route checks](../Tests/beaconports.csx) cover shared arrays through a cable, cycles, branches, self-links, unlink, replacement and deletion. [Sensor checks](../Tests/beacons.csx) cover defaults, range-only updates, the strict boundary, independent followers and the position and velocity transition.
- [Scripted single-player Play](../Tests/Play/waypoint.csx.in) passed in swire_testing on editor 26.12.18. Verified flat and edge placement, freeze on world, auto-link, Reload, manual selection, beam visibility after switching tools, undo, and Walk plus right-click on a prop. Inspected camera captures of the Powerbox and outgoing beam.
- Physical input, remote clients, saves and duplication were not exercised. No Waypoint-specific audio is defined upstream.

## Settings panel regression

In Play the Q menu showed a Powerbox picker followed by an empty settings sheet. Breen could not read SerializedProperty.Name during filtering. The earlier Play fixture supplied Auto-link directly to the placement request and missed this failure. The [menu regression check](../Tests/beacons.csx) now opens the S&Wire tab in an editor test scene, checks the three settings after the sheet ticks and switches Auto-link previous on and off through its native control. Both values reached the tool.
