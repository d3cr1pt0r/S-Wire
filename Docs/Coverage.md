# Wiremod coverage

The [basic component pass](BasicComponentReview.md) compares 55 of these tools against Wiremod d2535e0 and separates editor checks from remaining in-game comparisons.

This inventory uses [Wiremod revision db3e56d88d30](https://github.com/wiremod/wire/tree/db3e56d88d309770795235613fe36923f8bfc349). It tracks the filenames in the [tool directory](https://github.com/wiremod/wire/tree/db3e56d88d309770795235613fe36923f8bfc349/lua/wire/stools) and the [gate directory](https://github.com/wiremod/wire/tree/db3e56d88d309770795235613fe36923f8bfc349/lua/wire/gates). Each row identifies a tool or family. These mappings describe functionality and do not certify compatibility.

Of 106 upstream tools, **102** have partial S&Wire implementations and **4** programmable tools are deferred. A partial mapping describes the behavior available here. It does not imply matching ports, models or all original settings.

The [Wiring Tool](https://github.com/wiremod/wire/blob/db3e56d88d309770795235613fe36923f8bfc349/lua/weapons/gmod_tool/stools/wire_adv.lua) lives outside the upstream tool directory counted here. S&Wire implements input-first linking, multi-selection, port cycling, automatic matching, an aim-based port list, movable bends, cancellation and unlinking through Sandbox tool modes. The 142 placement modes share the [controls in the guide](../README.md#tool-controls). The S&Wire tab groups the gate variants under Gate. The default bindings use middle-click to undo a bend. The separate Wirelink tool toggles a socket on S&Wire devices. Cable material selection remains unavailable. Expression 2 exposes a dedicated Wirelink output.

The [Debugging Tool](https://github.com/wiremod/wire/blob/db3e56d88d309770795235613fe36923f8bfc349/lua/weapons/gmod_tool/stools/wire_debugger.lua) supports the Shift + F shortcut, aim inspection, pin, unpin, clear and vertical watches. S&Wire samples accessible devices within 4096 units, limits the watch list to eight and shortens long values. Complex references may show a linked object name. The [upstream model catalog](https://github.com/wiremod/wire/blob/db3e56d88d309770795235613fe36923f8bfc349/lua/wire/client/cl_modelplug.lua) and the supplied archive provide 48 shared chip and gate choices, 18 E2 models and five additional chip models. See the [conversion notes](../ThirdParty/Wiremod-models.md). Dedicated screens and input surfaces keep their functional faces.

S&Wire has no Garry’s Mod dupe importer, WireLib Lua API, original E2 language, Lua extension runtime or full EGP implementation. The scope also excludes separate upstream repositories such as AdvDupe2 and Wire Extras.

## Tools

| Upstream file stem | Status | Available behavior or gap |
| --- | --- | --- |
| `7seg` | Partial | Seven beveled bars have separate collision shapes and share one rigid body. Choose on and off colors, wire Digit or drive A through G in Manual mode. Clear blanks all seven. |
| `addressbus` | Partial | Address Bus maps four memory banks with per-bank offsets. Overlaps read the first bank and write to all matches. Only endpoints can occupy banks. |
| `adv_emarker` | Partial | Up to 128 distinct marked objects, an indexed entity, ten numbered outputs, the full list and add, remove and clear controls. |
| `adv_input` | Partial | Advanced Input ramps from the start value between limits using two bindings or Direction. Supports toggle and reset. |
| `balloondeployer` | Partial | One native balloon with adjustable lift and tether length, optional welding, popping control, an entity reference and retraction. |
| `buoyancy` | Partial | Buoyancy applies a percentage of the force needed to counter gravity while a mounted or marked body is in water. |
| `button` | Partial | Moving controls, hold and toggle, configurable levels, Pressed and a User reference. Sandbox buttons still provide Pressed. |
| `cam` | Partial | Camera Controller moves a feed or switches player view for the owner or linked seats. |
| `cd_disk` | Partial | Optical Disk stores 16 tracks of 64 angular sectors each. |
| `cd_ray` | Partial | Optical Head reads or writes the sector under its ray. Moving or rotating the disk changes the address. |
| `characterlcd` | Partial | Configurable 1–56 columns and 1–16 rows. Addressed characters, cursor, colors and horizontal scrolling. |
| `clutch` | Partial | Select object pairs directly, use an Advanced Marker list or brake a single hinge. |
| `colorer` | Partial | Colorer reads RGBA from an aimed surface or tints it from four numeric channels or a vector. |
| `consolescreen` | Partial | Console Screen has up to 120 × 60 characters, adjustable physical character size, legacy registers and a linear page at 2048, foreground and background colors, scrolling, viewport clearing and a blinking cursor. Register-controlled scaling and rotation are omitted. |
| `cpu` | Deferred | CPU interpreter and editor deferred. |
| `damage_detector` | Partial | Single entity and entity list inputs. Reports hit events, latest attacker, victim, position, impulse and tags. Prop health polling covers damage without events and lacks hit details. |
| `data_satellitedish` | Partial | Satellite Dish forwards line-of-sight transfers to a linked receiver. |
| `data_store` | Partial | Data Store holds eight volatile numeric values, also accessible by addressed ports. |
| `data_transferer` | Partial | Data Transferer reads stores and transfers eight numbers along a trace. Supports range, zero filtering and timeout. |
| `dataplug` | Partial | Data Plug and Data Socket pair by owner, distance and channel. Each end can address a remote bank and exchange eight numeric lines. |
| `dataport` | Partial | Data Port maps eight input values and eight output registers to zero-based addresses. |
| `datarate` | Partial | Data Rate passes a signal through and measures changes or memory accesses per second with smoothing. |
| `detonator` | Partial | Trigger damages a linked or mounted target and consumes the detonator. |
| `dhdd` | Partial | Dupe Drive stores a numeric array snapshot on the device. AllowWrite protects writes and clears. Cross-session paste still needs validation. |
| `digitalscreen` | Partial | Digital Screen has five memory color modes, point-filtered 24-bit RGB rendering, fill, row and column clearing. Tool and memory resolution range from 1 × 1 to 512 × 512 with a 32 × 16 default. The tool supports automatic or fixed aspect ratios and 0.25× to 10× physical scale. Port values use Sandbox floats. |
| `dual_input` | Partial | The latest pressed key selects its value. Releasing either key returns to idle in momentary mode. Toggle mode retains its selection. |
| `dynamic_button` | Partial | Six imported choices with moving controls, hold, toggle, Set and configurable on and off values and colors. Original material overrides are unavailable. |
| `egp` | Partial | [Graphics Screen](GraphicsScreen.md), EGP Emitter and EGP HUD share 128 retained objects. HUD supports opt-in and seat viewers. |
| `emarker` | Partial | Entity and position of a linked object, mounted prop or Ranger hit. |
| `exit_point` | Partial | Temporarily overrides a seat’s exit position and facing. Accepts world and seat-local vectors. |
| `explosive` | Partial | Configurable blast damage, radius, countdown, reloading and removal. |
| `expression2` | Partial | [Expression 2](Expression2.md) uses a validated C# subset compiled to Breen, typed ports, events, a game API and in-game editor. Upstream E2 source and parts of its API are incompatible. |
| `extbus` | Partial | Extended Bus maps eight memory banks through inclusive address registers and reports transfer rate. No recursive topology scan. |
| `eyepod` | Partial | Driver yaw and pitch, absolute or per-step, with scale, limits, setting angles, independent locks and reset. |
| `forcer` | Partial | Central force, off-center force and axial velocity. Optional recoil on the mounting body. |
| `fpga` | Deferred | Programmable gate editor deferred. |
| `freezer` | Partial | Freezing and solid collision control operate independently. Releases the motion and shape changes it applied. |
| `friendslist` | Partial | Friends List counts connected friends of the host and names from a comma-separated list. Index selects a player. |
| `fx_emitter` | Partial | FX Emitter uses the Sandbox effect picker with eight additional stock particle prefabs. Supports interval, direction and numeric overrides 0–3. |
| `gates` | Partial | Configurable devices and presets. See the gate families below. |
| `gimbal` | Partial | Gimbal turns the mounted body toward a position, direction or angle with optional offset. |
| `gps` | Partial | GPS publishes world position, stores 256 points and recalls one at a time. |
| `gpu` | Deferred | Programmable graphics processor deferred. |
| `gpulib_switcher` | Partial | Display Switcher selects one of two Camera feeds for a Camera Monitor. It does not route arbitrary GPU code. |
| `grabber` | Partial | Aimed or marked prop, range and strength controls, optional gravity suspension, holding state and grabbed entity. Release Grab to rearm after a break. |
| `graphics_tablet` | Partial | Normalized or centered coordinates, hover and Use state, optional background. |
| `gyroscope` | Partial | Gyroscope gives signed or unsigned pitch, yaw and roll in degrees. |
| `hdd` | Partial | Flash Drive supports up to 8,192 cells and 32 host file IDs per owner. Unowned drives are volatile. |
| `holoemitter` | Partial | Single point and trail or up to 150 separately colored points with fading, line and ground beams. |
| `hologrid` | Partial | Holo Grid transforms emitter coordinates relative to the grid, a marked prop or world space. |
| `hoverball` | Partial | ZVelocity, ZTarget and HoverMode drive altitude. Position, XYZ and Distance give feedback. Up, Down and TargetZ are also supported. |
| `hudindicator` | Partial | Selectable gauges for the owner, linked seats and players opting in with Use. |
| `hydraulic` | Partial | [Three-click placement](../README.md#hydraulic), independent controller, rope material and width, mass-based spring settings, winch, fixed axis, length feedback, rebuild and removal. |
| `igniter` | Partial | Trace to ignite a controllable body for a duration or extinguish the timed fire. |
| `indicator` | Partial | Indicator interpolates between two editable colors and thresholds. |
| `input` | Partial | Creator or driver bindings, analog and toggle modes, scale and idle level. |
| `interactiveprop` | Partial | Configurable switches, knobs and buttons in a panel or physical face controls. |
| `keyboard` | Partial | Keyboard uses a focused field for live text and the last character code. It does not expose a raw keyboard state buffer. |
| `keypad` | Partial | Up to 16 digits with optional masking, clear and confirm. Configurable result time. |
| `lamp` | Partial | Spotlight with RGB vector or channel inputs, switching, brightness, angle and range. |
| `las_receiver` | Partial | The host traces the owner’s aim and reports position, activity, normal, entity and distance on the selected channel. |
| `latch` | Partial | Activate a weld between Ent1 and Ent2 or between the controller and Target. The memory gate named Latch is independent. |
| `lever` | Partial | Lever has an adjustable hinge, a physical grip and a Use drag action. Min, Max and SetValue control the range and position. |
| `light` | Partial | Point light with RGB vector or channel inputs, switching, brightness and range. |
| `locator` | Partial | Locator exposes position and the three components of world velocity. |
| `materializer` | Partial | Materializer applies one of four preset surfaces or clears the model’s material override. |
| `motor` | Partial | Select a rotor, base and controller. Signed Mul scales torque and reverses the drive. Zero releases the drive. Set offset, friction, collision and break force. |
| `nailer` | Partial | Fastener creates a weld, hinge or ball joint to a marked or traced prop and can release it again. |
| `numpad` | Partial | Wiremod number pad with 16 clickable and wired keys, active key outlines, toggle and configurable values. Older keypad-style Numpads switch to the number pad on load. |
| `oscilloscope` | Partial | Sweep and XY modes, full scale, sample period, hold and clear. RGB channels and history length are wire inputs. |
| `output` | Partial | Holds one of 16 keys on same-owner Wire Numpads by channel. Releasing or removing the source releases its key. |
| `painter` | Partial | Painter stamps colored marks on a surface and clears the marks made by that chip. |
| `pixel` | Partial | RGB Pixel uses three 0–255 inputs to tint a lens. |
| `plug` | Partial | Plug and Socket offer eight bidirectional signals, owner and channel matching, eject and an optional breakable joint. Zero Break Force keeps pull-to-release behavior. |
| `pod` | Partial | Linked, mounted, wired or nearest seat. Driver aim, mouse, movement, speed, common keys, vehicle output, disable, ejection and vacant-seat locking. |
| `radio` | Partial | Bidirectional, latest change per line, 1–32 numeric signals. Secure groups are owner-scoped. Optional transmit-only mode. |
| `ranger` | Partial | Direction, aim point, skew, water and static geometry options, ignored entity or list, miss behavior, hit position, normal, entity, angles and velocity. |
| `relay` | Partial | One to eight poles and one to ten positions, normal position, off, Switch and key bindings. Existing A1 and B1 naming stays stable. |
| `rom` | Partial | ROM uses an editable list of up to 1,024 numbers. It rejects wire writes. |
| `rt_camera` | Partial | Active, FOV, resolution, HDR and frame rate. S&Wire screens share an on-demand render target. |
| `rt_screen` | Partial | Direct or wired camera source, adjustable range, starting state, crop and scroll. |
| `screen` | Partial | Screen shows one or two labeled numbers and supports Hold. |
| `sensor` | Partial | Finder channels and other vector sources. Measures offset, distance, bearing, elevation, world position, direction and target velocity with optional normalization. |
| `simple_explosive` | Partial | Immediate blast with return-to-zero rearming or removal. |
| `soundemitter` | Partial | Sandbox sound event with play, stop, toggle, repeat, pitch and volume. Optional relative inputs use 1 for 100 percent. |
| `spawner` | Partial | Model and tint, optional frozen copies, delays, expiry and selected undo. Constraints and scripts are excluded. |
| `speedometer` | Partial | Speedometer reports local or world velocity, angular velocity, speed, mph and km/h. |
| `spu` | Deferred | Programmable sound processor deferred. |
| `target_finder` | Partial | Sphere, box or cone, up to 128 candidates and ten target channels. Optional players, NPCs, vehicles and device classes. Owner, name, model, ID, player color, ignore list and range filters. Per-channel hold, cycle, position, entity and validity. |
| `teleporter` | Partial | Move a single body or joint-connected assembly with relative transforms and velocity. |
| `textentry` | Partial | Use or wired prompt to the owner or a linked driver. Disable Use, block, user and in-use pins, string and submit pulse. |
| `textreceiver` | Partial | Same-owner channels or public chat. Sender, prefix, 24 literal or pattern matches, captures and errors. |
| `textscreen` | Partial | Text Screen accepts a text link or message, up to 128 characters, and a Blank input. |
| `thruster` | Partial | Signed A, minimum activation threshold, maximum forward input and bidirectional option. Named exhaust and sound choices default to fire and silence. Activate, Reverse, Mul and Power remain available. |
| `trail` | Partial | Trail supports fading, start and end width, lifetime and color. |
| `trigger` | Partial | World-aligned volume at 10 Hz. Wired owner and type filters, indexed occupant, entity list, entry and exit references and pulses. |
| `turret` | Partial | All seven guns use the model’s `muzzle` attachment for bullets, tracers, sound and flash. Models without that attachment fall back to the turret origin. As in [Wiremod’s turret](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_turret.lua#L24-L61), shots follow the turret’s forward axis and emit one flash regardless of pellet count, sound or tracer selection. Cooldown suppresses the entire shot. The selected gun supplies the initial sound. Includes Sandbox tracer styles, spread and last-hit reporting. |
| `twoway_radio` | Partial | Four lines with the closest matching radio. Channel zero disables pairing. |
| `user` | Partial | Pulse or hold to operate Wire controls. Other Sandbox use actions are excluded. |
| `value` | Partial | Four independently typed slots alongside eight labeled numbers and string, vector and angle constants. |
| `vehicle` | Partial | Vehicle Controller uses chassis forces for an empty grounded Sandbox buggy and native commands for an NPC driver. A player keeps control of the seat. |
| `vthruster` | Partial | Thrust opposite a vector, XYZ or pitch and yaw direction. Local, world and local XY with world Z, optional magnitude scaling and force limits. Shares the Thruster exhaust and sound menus. The two thrusters use a single exhaust choice across water levels. |
| `watersensor` | Partial | Water presence and depth at the module position. |
| `waypoint` | Partial | Independent Beacon Sensor routes with a radius, arrival pulse and bounded route list. |
| `weight` | Partial | Weight sets mass on its own body or a marked prop. Zero uses the configured default. Disabling restores the earlier override. |
| `wheel` | Partial | Four wheels with a selectable axle, configurable A values, Break, SpeedMod and Use reversal. |

## Gate families

The implementation uses float signals, a mix of fixed and configurable sockets, and typed component references. Scripts that depend on the exact Lua value types, gate action names, event ordering, extension functions or dynamic port counts need adaptation.

| Upstream file stem | Coverage |
| --- | --- |
| `angle` | Angle Gate carries pitch, yaw and roll on typed sockets. Its 21 operations include angle arithmetic, basis vectors, selection, clamping, derivatives and formatting. |
| `arithmetic` | Scalar arithmetic and a two-root Quadratic Formula. Multi-input arithmetic uses connected sockets with a minimum of two values. |
| `array` | Array Gate supports one-based read, write, append, clear, count and search on up to 4,096 numbers. |
| `bitwise` | Integer AND, OR, XOR, NOT and shifts on numeric pins. |
| `comparison` | Equality with tolerance, order comparisons and inclusive or exclusive range tests. |
| `entity` | Entity Gate adds local and world transforms, local velocity, mass center, angles, bearing, elevation, name, tests and eight-way selection to the existing probe and markers. |
| `find` | Target Finder searches for nearby physics props in a box, cone or sphere with name and ownership filters. |
| `highspeed` | Read Port and Write Port take Memory links to endpoints, data connectors and buses. |
| `logic` | AND, OR, XOR, NAND, NOR and XNOR use connected inputs A through H and treat positive numbers as true. NOT has a single input. |
| `memory` | Latches, clocked Counter, linear RAM, 64 × 64 Grid RAM and Write Only Memory with four cells. |
| `rangerdata` | Ranger and Entity Probe expose a subset as ports. No general ranger data value. |
| `selection` | If, Select on Multi Gate, Router, Relay and Seven Segment. |
| `serverinfo` | Server Info exposes the server name, player count, player limit and scene time. |
| `string` | Text Gate has 20 modes including eight-input concatenation and selection, wired replacement text and a 256-character cap. |
| `time` | Timer, monostable, accumulation, smoothing, derivative, delta, clock waveforms, Delay, OS time and date, sampled Server Time and the Time/Date Decoder. |
| `trig` | Gate includes degree and radian operations, atan2 and angle differences. |
| `unitconv` | Unit Converter accepts a subset of length, mass and speed units. |
| `vector` | Construction, arithmetic, calculus, rotation, comparison, latching, random unit vectors, routing, component bounds, radians and text. |
