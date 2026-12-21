# Beacon Sensor · Phase 3 row 24

## Inventory before implementation

Checked [Wiremod d2535e0ae77755695079c32d7b75c7dba528f3ce](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua) at that exact HEAD. No tracked changes. Only plan.txt and review.py were untracked. Paths below start in lua.

- `wire/stools/sensor.lua`, `wire/tool_loader.lua` and `wire/server/wirelib.lua` (MakeWireEnt, Weld). Detection/Beacon, eight checkboxes, no sensor preset or copy command. Limit 20. Surface ghost, left-click to place the solid hula doll or update the same class. Weld to props with collision disabled, freeze on world by default, walk for loose placement. Supports undo and cleanup. Right-click sensor then beacon for a single link, reload to clear. Marks draw a yellow line, notifications report success or failure.
- `entities/gmod_wire_sensor.lua` and `entities/base_wire_entity.lua`. Server Setup replaces transient Out. Numeric Target uses the source entity, independent of signal level. Invalid links clear tracking. Active Think samples every 0.04 s. Setup initializes selected numbers to zero. Unlinked Think stops updating. Client uses the base model, outline, wires and hover overlay with selected groups at three decimals. No sensor beam, custom audio, forces or use key. BuildDupeInfo and ApplyDupeInfo preserve settings, wires, route and target ID.
- `entities/gmod_wire_locator.lua`, `entities/gmod_wire_waypoint.lua`, `entities/gmod_wire_target_finder.lua` (GetBeaconPos and GetBeaconVelocity). Locator supplies position and velocity. A waypoint inside its radius relinks the sensor and returns the current point. Finder defaults to channel 1 or reads Target's numbered source, using the sensor's own position and velocity for a missing target.
- `wire/server/wirelib.lua` (AdjustSpecialOutputs, DisconnectOutput, Wire_Unlink, Link_Clear and duplication). A matching output retains connections. Retire every receiver of a removed or retyped output, clear the path and deliver the input default. Optional extensions follow regular ports.

| Order and option | Numeric outputs in order | Expected measurement |
|---|---|---|
| 1 outdist, on by default and fallback for no groups | Distance | Length of target minus sensor |
| 2 xyz_mode | X, Y, Z | Relative right, forward and up |
| 3 outbrng | Bearing, Elevation | Local angles in degrees, positive right and up |
| 4 gpscord | World_X, World_Y, World_Z | Absolute position |
| 5 direction_vector | Direction_X, Direction_Y, Direction_Z | World displacement, unit length with direction_normalized |
| 6 target_velocity | Velocity_X, Velocity_Y, Velocity_Z | World units per second, unit length with velocity_normalized |

All other flags start off. Zero vectors stay zero. Neither normalization flag selects a group.

## S&Wire contract and checks defined before coding

Preserve Target (Vector or numbered Finder channel) then Restart (number), followed on the output side by the chosen groups above, then permanent Magnitude (number), Offset (vector reference), Found and Arrived (numbers), then optional Wirelink. Retain the local housing picker, fixed-step sampling, wired target priority, direct links, nearest locator search every 0.2 s, range 0 for unlimited, zero on target loss, immediate waypoint advance, Arrived pulse and Restart. Preserve the choice of local or world axes for relative measurements. Use local axes for new tool placements. Keep old world-aligned offsets on previously saved devices.

At base `4d8a474cd61d5860aa88d7a86536d2daca4f95fd` an isolated editor probe found all 19 outputs and no group settings. Exposing Wirelink replaced World_X with a different object, leaving one subscriber on the old object and zero on the new one. The serialized prefab saved only overrides. An absent group flag alone cannot distinguish an old circuit from a fresh default. Use legacy cable metadata to restore required groups on load. Never infer a new connection during enumeration.

- CheckBeaconPorts and CheckBeaconHelp will compare all 64 choices, ordered types, zero defaults, fallback, examples, tip, both guides and optional Wirelink. Test identical layouts with different normalization, placement, copy and rejected edits. Verify a compound edit retains Distance when the final selection falls back to it.
- Drive a moving target, verify angles, world axes, both normalization flags and zero. Retire each group with two receivers, preserve high, wired zero, bend, width, colour, references, feedback and Finder helper. Check both ends, stale requests, rapid edits, rewire, loss, deletion and reload. Rerun CheckBeacons, CheckFinder, Clock, Gate and Timer.
- CheckTools and isolated Play will exercise fixed aim, both HUD columns, output lock, multi-select, bends and delayed requests. Place and link a Locator, wire two receivers, update via Q and inspector with help open, compare readings and lines, restore and rewire, then undo. Compare late join and remote edits. Record scripted, physical and multiplayer evidence separately.

## Implementation and results · 21 December 2026

The six checkboxes store the requested state. With all six off, the effective layout still includes Distance. Its dedicated output can disconnect without touching Magnitude. The nine world, direction and velocity outputs now retain their identities across port enumeration and Wirelink changes. A repeat of the original editor probe kept the same World_X object and its one subscriber. Removing the group released the subscriber and receiver and advanced the output revision to 1.

Only Beacon Sensor opts into the shared output path. The host validates the whole placement payload before applying it, defers reconciliation while editing a placed sensor and compares the previous and final pins. Inspector switches commit individually. The Wiring Tool captures per-name revisions at source selection and checks them on the host. A surviving output can move rows without losing the choice or pending bend. A removed choice cancels the batch, even across a quick removal and restoration. Tool previews and copying do not commit an edit.

`SWCable.ReconcileOutputs` snapshots receiver-owned cables on edits, including typed references, and refreshes each affected network object. A separate probe found that an inactive receiver was missing from the active scene index and reattached on enable. Including disabled objects in the edit-time traversal changed the result from one revived cable to zero. No per-tick cable scan is needed.

### Saves and differences

- A pre-change prefab instance can have no sensor property overrides at all. The new placement tool selects local axes. The underlying prefab retains the old world-aligned default so a missing LocalAxes override keeps old offsets. The generated tool and inspector both offer the axis choice.
- Newly connected Beacon Sensor cables save `SelectedMeasurements = true`. A pre-change cable lacks that marker. Once the endpoints are active the host restores the group implied by its exact output name and marks the cable. Distance remains available on old default sensors. Unused groups from old layouts are not inferred. A missing output on a marked cable cannot re-enable a group.
- S&Wire uses a range sensor housing, standard attachment and undo, a hover readout, normal wiring lines and tool link controls. The original doll, yellow tool marks and Garry’s Mod notification sounds were not added. The original sensor has no measurement sound. S&Wire samples on the host physics step and retains the local adaptations listed above, including the zero-on-loss behavior. Screens and Indicators replicate readings. Raw wire calculations remain on the host.

### Automated checks

With Play stopped the final isolated Linux editor run passed **27,959 checks, 0 failures** (`SWireTestc2c1b56c741a`, 143 placement tools and 1,690 E2 signatures). Ran `python3 Tools/build_devices.py --check`, `python3 Tools/check.py`, `python3 Tools/check.py --editor "$HOME/drives/ssd1/SteamLibrary/steamapps/common/sbox"` and `git diff --check`. The suite includes Clock, Gate and Timer.

- [CheckBeaconPorts and CheckBeaconRestore](../Tests/beaconports.csx) cover defaults, Sandbox preset capture and apply, copying, malformed updates, fallback, fan-out for all six groups, disabled receiver, retained bent high and wired zero, feedback, moving and stationary samples, direct and wired targets, optional Wirelink, E2 discovery, deletion and in-memory serialization including simulated old fields.
- [CheckBeaconHelp](../Tests/guide.csx) compares independent ordered lists and both open guides for all 64 choices. It checks examples, normalization, range, collapse and Wirelink. [CheckTools](../Tests/tools.csx) covers aimed input and output HUD, bends, stale multi-selection, delayed requests and fresh wiring. [CheckBeacons and CheckFinder](../Tests/beacons.csx) exercise waypoint advance, numbered channel selection, channel helper identity during edits, target loss and cleanup.

### Scripted Play

Ran the isolated `swire_testing` scene on s&box 26.12.18. Scripts used the player toolgun, placement and link requests, Wiring Tool, menu actions and inspector switch controls. Verified the camera images and both process logs. Temporary menu probes required fresh callbacks after hot reload. The full 64-choice menu sweeps preceded the final disabled-receiver and selection fixes. Repeated placement, Q preview, inspector edits, wiring, movement, late join, remote edits and Undo on the final sources.

| Check | Observation |
|---|---|
| Q | With Setup open, all 64 previews and the return transition matched the selected guide without changing the placed sensor. [Q preview](beacon-q.png) shows normalized direction. At 100 units along +X the two Direction_X receivers initially read 100. Applying normalization changed both to 1 and left Distance at 100. |
| Inspector and Wiring Tool | Cycled Target and Restart. Wired Locator Position to Target. At displacement (30, −40, 0), Direction_X read 0.6 on Screen A and Indicator A. Bent Distance drove Screen B at 50. [Direction_X selected](beacon-inspector.png) shows the HUD and Outputs guide. [Removing Direction](beacon-removed.png) cleared both receivers and the pending preview. The Target wire and bent Distance remained. Switching back restored no cable. All 64 inspector combinations and the return transition matched the mounted outputs. |
| Late join and remote edits | The second local process joined with two lines, one bend and revision 2 for Direction_X. Its placement update restored Direction unwired. Reconnecting both receivers gave four lines and both peers displayed 0.6 and 60. With the Locator moving at 20 units/s, the host measured velocity (20, 0, 0). A remote removal advanced the revision to 3. Both peers kept two lines, one bend and Distance 76.52527. Screen A and Indicator read 0. |
| Undo | After wiring Velocity_X and Distance, host Undo left zero sensors, cables and lines and zero Screen and Indicator values on both peers. |

### Physical Play still open

No physical keyboard and mouse session was available. In Q, keep How it works open and change Distance, Direction and normalization. Place a sensor and Locator, use right-click to link and follow the example. Cycle both HUD columns. Wire Direction_X to Screen A and Indicator A and give Distance a bend to Screen B. Move the Locator. With Outputs open, remove Direction in the inspector, check both lines vanish and the bent reading continues, switch back and explicitly reconnect. Repeat the removal by tool update, copy the settings and undo. Record physical observations in the [Phase 3 handoff](ComponentPorts-Phase3.md#handoff) when available. Listening, a saved world across an application restart and multiplayer on separate machines remain unverified.
