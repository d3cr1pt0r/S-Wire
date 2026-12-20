# Wiremod coverage

This inventory uses [Wiremod revision db3e56d88d30](https://github.com/wiremod/wire/tree/db3e56d88d309770795235613fe36923f8bfc349). It tracks the filenames in the [tool directory](https://github.com/wiremod/wire/tree/db3e56d88d309770795235613fe36923f8bfc349/lua/wire/stools) and the [gate directory](https://github.com/wiremod/wire/tree/db3e56d88d309770795235613fe36923f8bfc349/lua/wire/gates). Each row identifies a tool or family. These mappings describe functionality and do not certify compatibility.

Of 106 upstream tools, **90** have partial S&Wire implementations, **7** use Sandbox entities, **4** programmable tools are deferred and **5** have cosmetic effects only. A partial mapping describes the behavior available here. It does not imply matching ports, models or all original settings. The effect devices do no damage.

The [Wiring Tool](https://github.com/wiremod/wire/blob/db3e56d88d309770795235613fe36923f8bfc349/lua/weapons/gmod_tool/stools/wire_adv.lua) lives outside the upstream tool directory counted here. S&Wire implements input-first linking, multi-selection, port cycling, automatic matching, an aim-based port list, movable bends, cancellation and unlinking through Sandbox tool modes. The 126 placement modes share the [controls in the guide](../README.md#tool-controls). The S&Wire tab groups the gate variants under Gate. The default bindings use middle-click to undo a bend. Cable material selection and adding arbitrary wirelink sockets through the Wiring Tool are missing. Expression 2 exposes a dedicated Wirelink output.

The [Debugging Tool](https://github.com/wiremod/wire/blob/db3e56d88d309770795235613fe36923f8bfc349/lua/weapons/gmod_tool/stools/wire_debugger.lua) supports the Shift + F shortcut, aim inspection, pin, unpin, clear and vertical watches. S&Wire samples accessible devices within 4096 units, limits the watch list to eight and shortens long values. Complex references may show a linked object name. The [upstream model catalog](https://github.com/wiremod/wire/blob/db3e56d88d309770795235613fe36923f8bfc349/lua/wire/client/cl_modelplug.lua) and the supplied archive provide 48 shared chip and gate choices, 18 E2 models and five additional chip models. See the [conversion notes](../ThirdParty/Wiremod-models.md). Dedicated screens and input surfaces keep their functional faces.

S&Wire has no Garry’s Mod dupe importer, WireLib Lua API, original E2 language, Lua extension runtime or full EGP implementation. The scope also excludes separate upstream repositories such as AdvDupe2 and Wire Extras.

## Tools

| Upstream file stem | Status | Available behavior or gap |
| --- | --- | --- |
| `7seg` | Partial | Seven Segment displays a digit or takes separate A through G levels in Manual mode. Clear blanks all seven. |
| `addressbus` | Partial | Address Bus maps four memory banks with per-bank offsets. Overlaps read the first bank and write to all matches. Only endpoints can occupy banks. |
| `adv_emarker` | Partial | Advanced Marker stores up to 128 distinct marked objects, with index, add, remove and clear. |
| `adv_input` | Partial | Advanced Input ramps from the start value between limits using two bindings or Direction. Supports toggle and reset. |
| `balloondeployer` | Partial | Balloon Deployer launches and retracts one tethered balloon. Length, Force and BalloonType control the tether, lift and style. |
| `buoyancy` | Partial | Buoyancy applies a percentage of the force needed to counter gravity while a mounted or marked body is in water. |
| `button` | Partial | 120 imported choices with moving controls, hold and toggle, binary Pressed and configurable Out. Existing Sandbox buttons still provide Pressed. |
| `cam` | Partial | Camera Controller moves a Sandbox Camera and sets lens angles and FOV. The camera feeds a monitor and does not take over a player's view. |
| `cd_disk` | Partial | Optical Disk stores 16 tracks of 64 angular sectors each. |
| `cd_ray` | Partial | Optical Head reads or writes the sector under its ray. Moving or rotating the disk changes the address. |
| `characterlcd` | Partial | Character LCD stores two rows of 16 printable ASCII characters. |
| `clutch` | Partial | Clutch uses an adjustable hinge brake to resist rotation. |
| `colorer` | Partial | Colorer reads RGBA from an aimed surface or tints it from four numeric channels or a vector. |
| `consolescreen` | Partial | Console Screen has up to 120 × 60 characters, adjustable physical character size, legacy registers and a linear page at 2048, foreground and background colors, scrolling, viewport clearing and a blinking cursor. Register-controlled scaling and rotation are omitted. |
| `cpu` | Deferred | CPU interpreter and editor deferred. |
| `damage_detector` | Partial | Damage Detector samples health loss on the mounted or marked prop. It cannot identify an attacker or recover events between samples. |
| `data_satellitedish` | Partial | Satellite Dish forwards line-of-sight transfers to a linked receiver. |
| `data_store` | Partial | Data Store holds eight volatile numeric values, also accessible by addressed ports. |
| `data_transferer` | Partial | Data Transferer reads stores and transfers eight numbers along a trace. Supports range, zero filtering and timeout. |
| `dataplug` | Partial | Data Plug and Data Socket pair by owner, distance and channel. Each end can address a bank connected at the other end. |
| `dataport` | Partial | Data Port maps eight input values and eight output registers to zero-based addresses. |
| `datarate` | Partial | Data Rate passes a signal through and measures changes or memory accesses per second with smoothing. |
| `detonator` | Effects only | Signal Pop can play a particle cue on a marked prop. |
| `dhdd` | Partial | Dupe Drive stores a numeric array snapshot on the device. AllowWrite protects writes and clears. Cross-session paste still needs validation. |
| `digitalscreen` | Partial | Digital Screen has five memory color modes, point-filtered 24-bit RGB rendering, fill, row and column clearing. Tool and memory resolution range from 1 × 1 to 512 × 512 with a 32 × 16 default. The tool supports automatic or fixed aspect ratios and 0.25× to 10× physical scale. Port values use Sandbox floats. |
| `dual_input` | Partial | Dual Input maps two analog or toggle bindings to independent positive, negative and idle values. |
| `dynamic_button` | Partial | Six imported choices with moving controls, hold, toggle, Set and configurable on and off values and colors. Original material overrides are unavailable. |
| `egp` | Partial | [Graphics Screen](GraphicsScreen.md) retains 128 ordered objects with polygons, text, parenting, tracking, restricted materials, snapshots and owner HUD. Emitter, arbitrary materials and multi-user HUD behavior differ. |
| `emarker` | Partial | Entity Marker publishes the mounted prop or a Ranger hit and the corresponding world position. |
| `exit_point` | Partial | Exit Point sets a seat exit at a chip or vector position. Disabling restores the previous exits. |
| `explosive` | Effects only | Timed Pop plays a cancellable countdown and visual cue. |
| `expression2` | Partial | [Expression 2](Expression2.md) uses a validated C# subset compiled to Breen, typed ports, events, a game API and in-game editor. Upstream E2 source and parts of its API are incompatible. |
| `extbus` | Partial | Extended Bus maps eight memory banks through inclusive address registers and reports transfer rate. No recursive topology scan. |
| `eyepod` | Partial | Eye Pod reads driver yaw and pitch as absolute angles or per-step movement. |
| `forcer` | Partial | Forcer applies force, offset force or axial velocity to an aimed prop. |
| `fpga` | Deferred | Programmable gate editor deferred. |
| `freezer` | Partial | Freezer freezes its own body or a marked prop. It releases a freeze it applied when disabled. |
| `friendslist` | Partial | Friends List counts connected friends of the host and names from a comma-separated list. Index selects a player. |
| `fx_emitter` | Partial | FX Emitter plays one of four stock particle effects at an adjustable interval and direction. |
| `gates` | Partial | Configurable devices and presets. See the gate families below. |
| `gimbal` | Partial | Gimbal turns the mounted body toward a position, direction or angle with optional offset. |
| `gps` | Partial | GPS publishes world position, stores 256 points and recalls one at a time. |
| `gpu` | Deferred | Programmable graphics processor deferred. |
| `gpulib_switcher` | Partial | Display Switcher selects one of two Camera feeds for a Camera Monitor. It does not route arbitrary GPU code. |
| `grabber` | Partial | Grabber holds an aimed or marked prop using a joint until Grab falls. |
| `graphics_tablet` | Partial | Graphics Tablet reports normalized X and Y coordinates, hover and Use state. |
| `gyroscope` | Partial | Gyroscope gives signed or unsigned pitch, yaw and roll in degrees. |
| `hdd` | Partial | Flash Drive supports up to 8,192 cells and 32 host file IDs per owner. Unowned drives are volatile. |
| `holoemitter` | Partial | Holo Emitter displays a point with XYZ or Pos, optional grid, color, size, fading, line and ground beams. |
| `hologrid` | Partial | Holo Grid transforms emitter coordinates relative to the grid, a marked prop or world space. |
| `hoverball` | Parent | Wire Hoverball points to the Sandbox prefab and uses its native controls. |
| `hudindicator` | Partial | HUD Indicator shows a number and bar in a slot on the creator’s HUD with adjustable range and label. |
| `hydraulic` | Partial | Hydraulic uses a spring joint between a chip and a marked body, with target length, frequency and damping. |
| `igniter` | Effects only | Spark Light is a visual effect only. |
| `indicator` | Partial | Indicator interpolates between two editable colors and thresholds. |
| `input` | Partial | Key Input reads creator or driver controls with analog and toggle modes. |
| `interactiveprop` | Partial | Interactive Panel provides two switches and a slider. It has a fixed layout. |
| `keyboard` | Partial | Keyboard uses a focused field for live text and the last character code. It does not expose a raw keyboard state buffer. |
| `keypad` | Partial | Keypad accepts up to 16 digits with clear, confirm and separate Valid and Invalid pulses. |
| `lamp` | Parent | Wire Lamp points to the Sandbox prefab and uses its native controls. |
| `las_receiver` | Partial | Pointer Receiver tracks a channel on the Wire Pointer tool and publishes a position and activity flag. |
| `latch` | Partial | Constraint Latch creates a weld while Activate is high. The memory gate named Latch is independent. |
| `lever` | Partial | Lever has an adjustable hinge, a physical grip and a Use drag action. Min, Max and SetValue control the range and position. |
| `light` | Parent | Wire Light points to the Sandbox prefab and uses its native controls. |
| `locator` | Partial | Locator exposes position and the three components of world velocity. |
| `materializer` | Partial | Materializer applies one of four preset surfaces or clears the model’s material override. |
| `motor` | Partial | Motor drives a hinge between the chip and a marked body. Mul controls signed speed. |
| `nailer` | Partial | Fastener creates a weld, hinge or ball joint to a marked or traced prop and can release it again. |
| `numpad` | Partial | Numpad exposes Key0 through Key9. Use the face or drive the matching wires and channel. |
| `oscilloscope` | Partial | Oscilloscope has sweep and XY modes, full scale, sample period, hold and clear. Uses a 32 × 16 grid. |
| `output` | Partial | Numpad Output drives a digit on matching Wire Numpads owned by the creator. |
| `painter` | Partial | Painter stamps colored marks on a surface and clears the marks made by that chip. |
| `pixel` | Partial | RGB Pixel uses three 0–255 inputs to tint a lens. |
| `plug` | Partial | Plug and Socket pair by owner, channel and distance with eight bidirectional lines and Eject. Loose plugs snap into matching sockets and release when dragged away. |
| `pod` | Partial | Pod Controller reads a Sandbox seat, including occupancy, driver, heading, movement and speed. It exposes a subset of bindings. |
| `radio` | Partial | Radio has four numeric channels, one transmitter per group and owner-scoped receivers. |
| `ranger` | Partial | Ranger publishes hit, distance, hit position and normal. Entity Probe can sample the hit object. |
| `relay` | Partial | Relay selects one of four input pairs. Position zero is off. |
| `rom` | Partial | ROM uses an editable list of up to 1,024 numbers. It rejects wire writes. |
| `rt_camera` | Parent | Wire Camera points to the Sandbox prefab and uses its native controls. |
| `rt_screen` | Parent | Wire Camera Monitor points to the Sandbox prefab and uses its native controls. |
| `screen` | Partial | Screen shows one or two labeled numbers and supports Hold. |
| `sensor` | Partial | Beacon Sensor reads position from a vector socket and returns an offset, distance, bearing and elevation. |
| `simple_explosive` | Effects only | Signal Pop plays a particle cue on a pulse. |
| `soundemitter` | Partial | Sound Emitter plays an s&box SoundEvent with play, stop, repeat, pitch and volume controls. |
| `spawner` | Partial | Prop Spawner copies model and tint with a cooldown, live count limit and undo. Constraints and scripts are excluded. |
| `speedometer` | Partial | Speedometer reports local or world velocity, angular velocity, speed, mph and km/h. |
| `spu` | Deferred | Programmable sound processor deferred. |
| `target_finder` | Partial | Target Finder scans a box, cone or sphere for physics props, with Hold, Next, Ignore and filters. It tracks up to 128 matches. |
| `teleporter` | Partial | Teleporter moves a single marked or mounted body to a position and optional angle. It does not transfer a complete assembly. |
| `textentry` | Partial | Text Entry opens a dedicated field. Enter publishes String, pulses Clk and sends to matching Wire receivers. |
| `textreceiver` | Partial | Text Receiver accepts explicit Wire submissions on the same owner and channel with an optional prefix. It does not read general chat. |
| `textscreen` | Partial | Text Screen accepts a text link or message, up to 128 characters, and a Blank input. |
| `thruster` | Parent | Wire Thruster points to the Sandbox prefab and uses its native controls. |
| `trail` | Partial | Trail supports fading, start and end width, lifetime and color. |
| `trigger` | Partial | Trigger samples a world-aligned volume at 10 Hz. It filters by owner or object type and reports count, entry, exit and one indexed entity. |
| `turret` | Effects only | FX Emitter provides cosmetic feedback only. No turret implementation. |
| `twoway_radio` | Partial | Two-way Radio exchanges four numeric lines in both directions. Use one pair per channel and owner. |
| `user` | Partial | User triggers a short press on a Wire control in front of it. Other Sandbox use actions are excluded. |
| `value` | Partial | Value sends a number. Value Bank has eight constants and one text output. Vector is a separate chip. |
| `vehicle` | Partial | Vehicle Controller uses chassis forces for an empty grounded Sandbox buggy and native commands for an NPC driver. A player keeps control of the seat. |
| `vthruster` | Partial | Vector Thruster applies signed, limited force along a vector or XYZ direction to the chip or a marked prop. |
| `watersensor` | Partial | Water Sensor checks the presence of a water body at the module position. |
| `waypoint` | Partial | Waypoint links support independent Beacon Sensor routes with a radius and arrival pulse. No waypoint array. |
| `weight` | Partial | Weight sets mass on its own body or a marked prop. Zero uses the configured default. Disabling restores the earlier override. |
| `wheel` | Parent | Wire Wheel points to the Sandbox prefab and uses its native controls. |

## Gate families

The implementation uses float signals, fixed-size sockets and typed component references. Scripts that depend on the exact Lua value types, gate action names, event ordering, extension functions or dynamic port counts need adaptation.

| Upstream file stem | Coverage |
| --- | --- |
| `angle` | Vector Gate operates on pitch, yaw and roll triples. Rotation, direction axes and wrapping are included. |
| `arithmetic` | Gate operations support scalar arithmetic and reductions. |
| `array` | Array Gate supports one-based read, write, append, clear, count and search on up to 4,096 numbers. |
| `bitwise` | Integer AND, OR, XOR, NOT and shifts on numeric pins. |
| `comparison` | Equality with tolerance, order comparisons and inclusive or exclusive range tests. |
| `entity` | Entity Probe samples a Ranger hit or marked object. Entity Marker and Advanced Marker supply references. |
| `find` | Target Finder searches for nearby physics props in a box, cone or sphere with name and ownership filters. |
| `highspeed` | Read Port and Write Port take Memory links to endpoints, data connectors and buses. |
| `logic` | Binary and multi-input boolean gates plus NOT. |
| `memory` | Edge, transparent, SR, RS and toggle latches, Counter and numeric RAM. |
| `rangerdata` | Ranger and Entity Probe expose a subset as ports. No general ranger data value. |
| `selection` | If, Select on Multi Gate, Router, Relay and Seven Segment. |
| `serverinfo` | Server Info exposes the server name, player count, player limit and scene time. |
| `string` | Text Gate has 20 string and conversion modes with a 256-character cap. |
| `time` | Timer, accumulation, smoothing, derivative, delta, clock waveforms and Delay. |
| `trig` | Gate includes degree and radian operations, atan2 and angle differences. |
| `unitconv` | Unit Converter accepts a subset of length, mass and speed units. |
| `vector` | Vector, Vector Gate and Vector Measure cover construction, arithmetic, calculus, rotation, comparison and latching. |
