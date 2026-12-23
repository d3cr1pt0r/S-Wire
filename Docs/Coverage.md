# Wiremod coverage

The [component review](ComponentParity.md) compares 92 in-scope tools with Wiremod d2535e0 and records the current menu, verified behavior and open gaps. The [basic component pass](BasicComponentReview.md) compares 55 of these tools against Wiremod d2535e0 and separates editor checks from remaining in-game comparisons.

The original catalog counts were based on [Wiremod revision db3e56d88d30](https://github.com/wiremod/wire/tree/db3e56d88d309770795235613fe36923f8bfc349). It tracks the filenames in the [tool directory](https://github.com/wiremod/wire/tree/db3e56d88d309770795235613fe36923f8bfc349/lua/wire/stools) and the [gate directory](https://github.com/wiremod/wire/tree/db3e56d88d309770795235613fe36923f8bfc349/lua/wire/gates). Each row identifies a tool or family. These mappings describe functionality and do not certify compatibility.

Of 106 upstream tools, **102** have partial S&Wire implementations and **4** programmable tools are deferred. A partial mapping describes the behavior available here. It does not imply matching ports, models or all original settings.

[Multi-segment LCD](MultiSegmentLCD.md) follows [Wiremod PR 3621](https://github.com/wiremod/wire/pull/3621) outside the 106-tool inventory. It adds editable polygon and matrix layouts, shared bits, a memory endpoint and optional case controls. See the [verification record](MultiSegmentLCD.md#verification) for the tested scope.

[Servo](Servo.md) adds the Wire Extras Servo 2 controls outside the main Wiremod inventory. It uses Motor’s three-click controller placement, the placed pose as zero, a mass-compensated hinge and an optional angular stop. [Play checks](../Tests/Play/Servo.md) cover physical accuracy and multiplayer.

The [Wiring Tool](https://github.com/wiremod/wire/blob/db3e56d88d309770795235613fe36923f8bfc349/lua/weapons/gmod_tool/stools/wire_adv.lua) lives outside the upstream tool directory counted here. S&Wire implements input-first linking, multi-selection, port cycling, automatic matching, an aim-based port list, movable bends, cancellation and unlinking through Sandbox tool modes. The 140 placement modes cover 111 spawn entries, Gate variants and two hidden modes for older Switch and Value chips. They share the [controls in the guide](Guide.md#tool-controls). The S&Wire tab groups the gate variants under Gate. The default bindings use middle-click to undo a bend. The separate Wirelink tool toggles a socket on S&Wire devices. Cable material selection remains unavailable. Expression 2 exposes a dedicated Wirelink output.

The [upstream HUD](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/weapons/gmod_tool/stools/wire_adv.lua#L1050-L1091) marks occupied inputs red. Its [cable renderer](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/client/cl_wirelib.lua#L76-L82) blinks the selected input's cable. S&Wire also marks existing source outputs and gives them priority over [name and type matching](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/weapons/gmod_tool/stools/wire_adv.lua#L587-L613). For multiple inputs, each connected output on the aimed device is marked and the first match in selection order gets the cursor. Alt automatic matching is unchanged.

The [Debugging Tool](https://github.com/wiremod/wire/blob/db3e56d88d309770795235613fe36923f8bfc349/lua/weapons/gmod_tool/stools/wire_debugger.lua) supports the Shift + F shortcut, aim inspection, pin, unpin, clear and vertical watches. S&Wire samples accessible devices within 4096 units, limits the watch list to eight and shortens long values. Complex references may show a linked object name. The [upstream model catalog](https://github.com/wiremod/wire/blob/db3e56d88d309770795235613fe36923f8bfc349/lua/wire/client/cl_modelplug.lua) and the supplied archive provide 48 shared chip and gate choices, 18 E2 models and five additional chip models. See the [conversion notes](../ThirdParty/Wiremod-models.md). Dedicated screens and input surfaces keep their functional faces.

[World tips](WorldTips.md) show a component's name, entity number, owner and optional live readout with any tool or weapon. Device summaries use S&Wire values and compact text. Some devices show just the shared identification details.

S&Wire has no Garry’s Mod dupe importer, WireLib Lua API, original E2 language, Lua extension runtime or full EGP implementation. The scope also excludes separate upstream repositories such as AdvDupe2 and Wire Extras.

## Tools

| Upstream file stem | Status | Available behavior or gap |
| --- | --- | --- |
| `7seg` | Partial | Seven beveled bars have separate collision shapes and share one rigid body. Choose on and off colors, wire Digit or drive A through G in Manual mode. Clear blanks all seven. |
| `addressbus` | Partial | Address Bus maps four memory banks with per-bank offsets. Overlaps read the first bank and write to all matches. Only endpoints can occupy banks. |
| `adv_emarker` | Partial | Up to 128 distinct marked objects, an indexed entity, ten numbered outputs, the full list and add, remove and clear controls. Nr reports the count. |
| `adv_input` | Partial | Advanced Input ramps from the start value between limits using two bindings or Direction. Supports toggle and reset. |
| `balloondeployer` | Partial | One native balloon with adjustable lift and tether length, optional welding, popping control, an entity reference and retraction. |
| `buoyancy` | Partial | Applies a ratio from −10 to 10 to linked or mounted bodies in water. At 1, Sandbox supplies its normal buoyancy and drag. |
| `button` | Partial | Moving hold and toggle controls, configurable levels, Pressed, Entity and EntID. Sandbox buttons still provide Pressed. |
| `cam` | Partial | [Camera Controller](CameraController.md) supports owner and driver views, mouse orbit, zoom, auto unclip, draw controls and 22 Wirelink registers. FLIR is approximate. Remote handoff remains unverified. |
| `cd_disk` | Partial | [Variable tracks and stacks](OpticalDisk.md), 512 numeric slots per sector, four ring models and nine finishes. [Lock seating and release](OpticalDiskLock.md) tested in Play. Current package client visuals remain open. |
| `cd_ray` | Partial | [Optical Head](OpticalDiskHead.md) places locks and transfers 512-slot blocks via wires, Memory and E2. Position, waits, ownership and moving sectors tested. See the report for client asset and manual checks. |
| `characterlcd` | Partial | [Character LCD](CharacterLCD.md) has clocked redraw, cursor writes, scrolling, contrast, original glyphs and 34 housings. Seven offer controls. Remote interaction remains unverified. |
| `clutch` | Partial | Select object pairs directly, use an Advanced Marker list or brake a single hinge. |
| `colorer` | Partial | Colorer reads RGBA from an aimed surface or tints it from four numeric channels or a vector. |
| `consolescreen` | Partial | Console Screen has up to 120 × 60 characters, adjustable physical character size, legacy registers and a linear page at 2048, foreground and background colors, scrolling, viewport clearing and a blinking cursor. Register-controlled scaling and rotation are omitted. |
| `cpu` | Deferred | CPU interpreter and editor deferred. |
| `damage_detector` | Partial | Single entity and entity list inputs. Reports hit events, latest attacker, victim, position, impulse and tags. Prop health polling covers damage without events and lacks hit details. |
| `data_satellitedish` | Partial | Satellite Dish forwards line-of-sight transfers to a linked receiver. |
| `data_store` | Partial | Data Store holds eight volatile numeric values, also accessible by addressed ports. |
| `data_transferer` | Partial | Reads stores and transfers A through H along a trace. Range starts at 25,000. The receiver can ignore zeros or clear stale output. |
| `dataplug` | Partial | Data Plug and Data Socket pair by owner, distance and channel. Each end can address a remote bank and exchange eight numeric lines. |
| `dataport` | Partial | Port0 through Port7 provide independent input and output banks for addresses 0 through 7. |
| `datarate` | Partial | Pass-through, change and memory access rates with wired interval and smoothing. |
| `detonator` | Partial | Trigger applies damage to a linked or mounted target and consumes the detonator. Damage starts at 1. |
| `dhdd` | Partial | Dupe Drive stores a numeric array snapshot on the device. AllowWrite protects writes and clears. Cross-session paste still needs validation. |
| `digitalscreen` | Partial | Digital Screen has five memory color modes, point-filtered 24-bit RGB rendering, fill, row and column clearing. Tool and memory resolution range from 1 × 1 to 512 × 512 with a 32 × 16 default. The tool supports automatic or fixed aspect ratios and 0.25× to 10× physical scale. Port values use Sandbox floats. |
| `dual_input` | Partial | The latest pressed key selects its value. Releasing either key returns to idle in momentary mode. Toggle mode retains its selection. |
| `dynamic_button` | Partial | Six imported choices with moving controls, hold, toggle, Set and configurable on and off values and colors. Original material overrides are unavailable. |
| `egp` | Partial | [Graphics Screen](GraphicsScreen.md), [EGP Emitter](EGPEmitter.md) and [EGP HUD](EGPHud.md) each support 128 retained objects. HUD supports native and 512 layouts, Use, linked drivers and E2 connection events. Remote viewers remain unverified. |
| `emarker` | Partial | Entity and position of a linked object, mounted prop or Ranger hit. |
| `exit_point` | Partial | Temporarily overrides a seat’s exit position and facing. Accepts world and seat-local vectors. |
| `explosive` | Partial | Blast, countdown effects, damage, Health, ResetHealth, reloading and removal. Native prop health provides damage detection. |
| `expression2` | Partial | [Expression 2](Expression2.md) uses a validated C# subset compiled to Breen, typed ports, events, a game API and in-game editor. Upstream E2 source and parts of its API are incompatible. |
| `extbus` | Partial | Extended Bus maps eight memory banks through inclusive address registers and reports transfer rate. No recursive topology scan. |
| `eyepod` | Partial | Driver yaw and pitch, absolute or per-step, with scale, limits, setting angles, independent locks and reset. |
| `forcer` | Partial | Central force, off-center force and axial velocity. Optional recoil on the mounting body. |
| `fpga` | Deferred | Programmable gate editor deferred. |
| `freezer` | Partial | Freezing and solid collision control operate independently. Releases the motion and shape changes it applied. |
| `friendslist` | Partial | Counts configured names and online matches. Tests player, SteamID64, numeric entity ID and Any or All lists. No automatic Steam friends lookup. |
| `fx_emitter` | Partial | FX Emitter uses the Sandbox effect picker with eight additional stock particle prefabs. Supports interval, direction and numeric overrides 0–3. |
| `gates` | Partial | Configurable devices and presets. See the gate families below. |
| `gimbal` | Partial | Gimbal turns the mounted body toward a position, direction or angle with optional offset. |
| `gps` | Partial | World position, vector, 256 saved points, current memory number and recall vector and components. |
| `gpu` | Deferred | Programmable graphics processor deferred. |
| `gpulib_switcher` | [GPULib Switcher](GPULibSwitcher.md) | Redirect a linked screen onto a target entity. |
| `grabber` | Partial | Aimed or marked prop, range and strength controls, optional gravity suspension, holding state and grabbed entity. Release Grab to rearm after a break. |
| `graphics_tablet` | Partial | Normalized or centered coordinates, hover and Use state, optional background. |
| `gyroscope` | Partial | Gyroscope gives signed or unsigned pitch, yaw and roll in degrees. |
| `hdd` | Partial | Flash Drive supports up to 8,192 cells and 32 host file IDs per owner. Unowned drives are volatile. |
| `holoemitter` | Partial | [Per-point colors, outgoing lines, ground beams, fading, frames and Wirelink](HoloEmitter.md). Lifetime controls apply per emitter. History holds 2,048 points. |
| `hologrid` | Partial | [Holo Grid](HoloGrid.md) links emitters to a grid or entity. Use toggles between local and GPS coordinates. Grid and Out are extra outputs. |
| `hoverball` | Partial | ZVelocity, ZTarget and HoverMode drive altitude. Position, XYZ and Distance give feedback. Up, Down and TargetZ are also supported. |
| `hudindicator` | Partial | [Five stacked gauges, guest registration, HideHUD preferences and linked seats](HudIndicator.md). Multiplayer verification remains open. |
| `hydraulic` | Partial | [Three-click placement](Guide.md#hydraulic), independent controller, rope material and width, mass-based spring settings, winch, fixed axis, length feedback, rebuild and removal. |
| `igniter` | Partial | Trace to ignite a controllable body for a duration or extinguish the timed fire. |
| `indicator` | Partial | [Indicator](Indicator.md) blends two RGBA endpoints, with three materials and a marked color scale. |
| `input` | Partial | Creator or driver bindings, analog and toggle modes, scale and idle level. |
| `interactiveprop` | Partial | Configurable switches, knobs and buttons in a panel or physical face controls. |
| `keyboard` | Partial | Focused text field, live output, character code, limited held keys, reset and kick. No global keyboard capture. |
| `keypad` | Partial | Up to 16 digits with optional masking, clear and confirm. Configurable result time. |
| `lamp` | Partial | Spotlight with RGB vector or channel inputs, switching, brightness, angle, range and a projected texture picker. |
| `las_receiver` | Partial | The host traces the owner’s aim and reports position, activity, normal, entity and distance on the selected channel. |
| `latch` | Partial | Activate a weld between Ent1 and Ent2 or between the controller and Target. The memory gate named Latch is independent. |
| `lever` | Partial | Lever has an adjustable hinge, a physical grip and a Use drag action. Min, Max and SetValue control the range and position. |
| `light` | Partial | Point light with RGB, switching, brightness and range. Placement starts black and off. |
| `locator` | Partial | Locator exposes position and the three components of world velocity. |
| `materializer` | Partial | Materializer applies one of four preset surfaces or clears the model’s material override. |
| `motor` | Partial | Select a rotor, base and controller. Signed Mul scales torque by default. A torque-limited brake supplies hinge friction. [Constant Speed](Motor.md) targets RPM relative to the base. |
| `nailer` | Partial | Fastener creates a weld, hinge or ball joint to a marked or traced prop and can release it again. |
| `numpad` | Partial | Wiremod number pad with 16 clickable and wired keys, active key outlines, toggle and configurable values. Older keypad-style Numpads switch to the number pad on load. |
| `oscilloscope` | Partial | Sweep and XY modes, full scale, sample period, hold and clear. RGB channels and history length are wire inputs. |
| `output` | Partial | Holds one of 16 keys on same-owner Wire Numpads by channel. Releasing or removing the source releases its key. |
| `painter` | Partial | Painter stamps colored marks on a surface and clears the marks made by that chip. |
| `pixel` | Partial | RGB channels, decimal RGB and packed 24-bit colour. |
| `plug` | Partial | Eight bidirectional signals and an array each way. Same owner and channel. Five-unit default capture distance. Break Force starts at 5000 and zero allows pull-to-release. |
| `pod` | Partial | Linked, mounted, wired or nearest seat. Driver aim, mouse, movement, speed, common keys, vehicle output, disable, ejection and vacant-seat locking. |
| `radio` | Partial | Bidirectional, 1–32 numbered signals, zero-based memory, channel state and owner-scoped Secure option. Starts on public channel 1. |
| `ranger` | Partial | Direction, aim point, skew, water, static and ignore filters, hit position, surface normal, motion, colour, identity, numeric output selection and a typed trace. |
| `relay` | Partial | One to eight poles and one to ten positions, normal position, off, Switch and key bindings. Position precedes pole in 1A, 1B and so on. |
| `rom` | Partial | Tool prefill of up to 1,024 numbers. Accepts array data, writes at addresses 0–4095 and Clear. AllowWrite protects the contents. |
| `rt_camera` | Partial | [RT Camera](RTCameraScreen.md#rt-camera) supports nonzero Active, 10–120° FOV and personal resolution, HDR, filtering and adaptive frame scheduling. S&Wire screens share an on-demand render target. |
| `rt_screen` | Partial | [RT Screen](RTCameraScreen.md#rt-screen) supports direct or wired video, personal range, signed framing and aspect correction. Eleven effects approximate the original materials. |
| `screen` | Partial | Screen shows one or two labeled numbers and supports Hold. |
| `sensor` | Partial | Direct beacon links, numbered finder channels and vector sources. Measures offset, distance, bearing, elevation, world position, direction and target velocity with optional normalization. |
| `simple_explosive` | Partial | Immediate blast with return-to-zero rearming or removal. |
| `soundemitter` | Partial | Sound picker, four tones, sample selection, play, stop, toggle, repeat, pitch, volume, level, properties and addressed controls. |
| `spawner` | Partial | Model and tint, freezing, delayed spawn, expiry and spawn effects. Props lists newest first. Undo removes the oldest. Scripts and constraints are excluded. |
| `speedometer` | Partial | Speedometer reports local or world velocity, angular velocity, speed, mph and km/h. |
| `spu` | Deferred | Programmable sound processor deferred. |
| `target_finder` | Partial | Sphere, box or cone, up to 128 candidates and ten target channels. Optional players, NPCs, vehicles and device classes. Owner, name, model, ID, player color, ignore list and range filters. Per-channel hold, cycle, position, entity and validity. |
| `teleporter` | Partial | Move one body or a connected assembly with TargetPos, TargetAngle, velocity, departure and arrival effects. |
| `textentry` | Partial | Use is initially disabled. Prompt opens for a nearby owner or a linked driver. Block Input, User, In Use, Text and Entered. Text holds for one second by default. |
| `textreceiver` | Partial | Same-owner channels or public chat. Sender, prefix, 24 literal or pattern matches, captures and errors. |
| `textscreen` | Partial | Text Screen accepts a text link or message, up to 128 characters, and a Blank input. |
| `thruster` | Partial | Signed A, threshold, upper input cap, bidirectional and fallback controls. Flush weld, reversing exhaust and independent water settings. [Scale and audiovisual adaptations](Thruster.md). |
| `trail` | Partial | Trail supports fading, start and end width, lifetime and color. |
| `trigger` | Partial | World-aligned volume at 10 Hz. Wired owner and type filters, indexed occupant, entity list, entry and exit references and pulses. |
| `turret` | Partial | All seven guns use the model’s `muzzle` attachment for bullets, tracers, sound and flash. Models without that attachment fall back to the turret origin. As in [Wiremod’s turret](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_turret.lua#L24-L61), shots follow the turret’s forward axis and emit one flash regardless of pellet count, sound or tracer selection. Cooldown suppresses the entire shot. The selected gun supplies the initial sound. Includes Sandbox tracer styles, spread and last-hit reporting. |
| `twoway_radio` | Partial | Four lines with the closest matching radio. Channel zero disables pairing. |
| `user` | Partial | Pulse or hold to operate Wire controls. Other Sandbox use actions are excluded. |
| `value` | Partial | Constant Value has 20 independently typed slots alongside eight labeled numbers and string, vector and angle constants. |
| `vehicle` | Partial | Vehicle Controller uses chassis forces for an empty grounded Sandbox buggy and native commands for an NPC driver. A player keeps control of the seat. |
| `vthruster` | Partial | Thrust opposite a vector, XYZ or pitch and yaw direction. Local, world and local XY with world Z, optional magnitude scaling and force limits. Optional two-click rotation, upper force point, held pause and water overrides. [Torque changes and checks](Thruster.md). |
| `watersensor` | Partial | Water presence and depth at the module position. |
| `waypoint` | Partial | [Waypoint](Waypoint.md) has a shared Waypoints array, directed links, automatic linking, range 150 and an aimed beam. Remote clients remain unverified. |
| `weight` | Partial | Weight sets mass on its own body or a marked prop. Nonpositive inputs leave mass unchanged. Disabling restores the earlier override. |
| `wheel` | Partial | [Sandbox Wheel tool](Wheel.md) with the native picker, suspension, steering and bindings. Wiremod selectors, torque, axle settings and Use reversal. Percentage braking uses the native joint. |

## Gate families

The implementation uses float signals, a mix of fixed and configurable sockets, and typed component references. Scripts that depend on the exact Lua value types, gate action names, event ordering, extension functions or dynamic port counts need adaptation.

| Upstream file stem | Coverage |
| --- | --- |
| `angle` | Angle Gate carries pitch, yaw and roll on typed sockets. Its 21 operations include angle arithmetic, basis vectors, selection, clamping, derivatives and formatting. |
| `arithmetic` | Scalar arithmetic and a two-root Quadratic Formula. Multi-input arithmetic uses connected sockets with a minimum of two values. |
| `array` | Array Gate supports one-based read, write, append, clear, count and search on up to 4,096 numbers. |
| `bitwise` | Integer AND, OR, XOR, NOT and shifts on numeric pins. |
| `comparison` | Equality with tolerance, order comparisons and inclusive or exclusive range tests. |
| `entity` | Entity Gate adds local and world transforms, local velocity, mass center, frozen state, scale, angles, bearing, elevation, name, tests and eight-way selection to the existing probe and markers. |
| `find` | Target Finder scans a sphere once per second with category, entity class, player, model and ownership filters. |
| `highspeed` | Highspeed Read and Highspeed Write take Memory links to endpoints, data connectors and buses. |
| `logic` | AND, OR, XOR, NAND, NOR and XNOR use connected inputs A through H and treat positive numbers as true. NOT has a single input. |
| `memory` | Latches, clocked Counter, linear RAM, 64 × 64 Grid RAM and Write Only Memory with four cells. |
| `rangerdata` | Ranger, Pointer Receiver, Camera Controller and Turret publish typed traces for Entity Marker and Entity Probe. Only part of the upstream trace is available. |
| `selection` | If, Select on Multi Gate, Router, Relay and Seven Segment. |
| `serverinfo` | Gate → Server offers individual readings and a combined Server Info gate that exposes the server name, player count, player limit and scene time. |
| `string` | Text Gate has 20 modes including eight-input concatenation and selection, wired replacement text and a 256-character cap. |
| `time` | Timer, monostable, accumulation, smoothing, derivative, delta, clock waveforms, Delay, OS time and date, sampled Server Time and the Time/Date Decoder. |
| `trig` | Gate includes degree and radian operations, atan2 and angle differences. |
| `unitconv` | Unit Converter accepts a subset of length, mass and speed units. |
| `vector` | Construction, arithmetic, calculus, rotation, comparison, latching, random unit vectors, routing, component bounds, radians and text. |
