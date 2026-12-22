# S&Wire component review against Wiremod Port

This pass adds **eight devices and the Wirelink tool** missing from the S&Wire comparison with Workshop item `3856907985`. It also adds dedicated RT Camera and RT Screen devices, expands existing controls and displays, and brings the Gate picker from 139 to **192 choices across 15 categories**. Expression 2 is deferred. Its language, editor and APIs are unchanged.

The baseline was S&Wire `96df704` on 2026-12-20. Of 92 Workshop entries, 63 shared a menu name, 20 had a differently named counterpart and nine lacked a standalone equivalent. This guide describes the additions against that baseline. Port names and saved circuits can differ between addons.

## New devices and tool

In **Q → S&Wire**, choose the receiving input first when making a Wire connection.

| Entry | Location | How to use it |
|---|---|---|
| [Signal Bridge](../Assets/swire/bridge.csx) | Input, Output → Data Transfer | Wire `A` drives the native **To Sandbox** output. Native **From Sandbox** drives Wire `Out`. Both directions can operate on one device. Use Sandbox’s signal tool for the native side. |
| [Wirelink](../Assets/swire/bridge.csx) | Tools | Left-click a Wire device to add `Wirelink`. Click again to remove the added socket and its cables. Built-in links remain. |
| [EGP Emitter](../Assets/swire/graphics.csx) | Visuals → Screens | Connect the existing Graphics input to `EGP`. Set local `Position` and `Angle` and drive `Scale`. A scale of 1 gives a 128-unit square. |
| [EGP HUD](../Assets/swire/graphics.csx) | Visuals → Screens | Use EGP or Wirelink. Press Use or link seats. Vehicles adds persistent links. Seat and Seats follow live inputs. See [HUD controls](EGPHud.md). |
| [Detonator](../Assets/swire/ordnance.csx) | Physics | Mark a target for `Entity` or attach the detonator to it. Pulse `Trigger` to damage it and consume the detonator. |
| [Explosive](../Assets/swire/ordnance.csx) | Physics | Set `Detonate` to the trigger value to start a countdown. Configure damage, radius, delay, reload and removal. `Out` is the remaining delay. |
| [Simple Explosive](../Assets/swire/ordnance.csx) | Physics | Trigger an immediate blast. Return `Detonate` to zero to rearm after the cooldown or choose **Remove After**. |
| [Igniter](../Assets/swire/ordnance.csx) | Physics | Pulse `A` to light a permitted body along the aim ray. `Length` sets the duration in seconds. Pulse `Extinguish` to remove the fire. |
| [Turret](../Assets/swire/ordnance.csx) | Physics | Pulse `Shoot` for one shot or hold `Fire`. Wire `Damage`, `Delay`, `Force`, `Spread` and `NumBullets` to override defaults. Read `HitEntity` for the latest target. |

Signal Pop, Timed Pop, Spark Light and FX Emitter remain available for cosmetic effects.

## Existing devices and new options

| Area | How to use it |
|---|---|
| [Text Receiver](../Assets/swire/entry.csx) | Keep the same-owner channel or enable **Listen To Chat** for public player messages. The receiver reports `Player`, `Message` and `Clk`. Enter up to 24 nonblank lines in **Matches**. Each `Match N` is a number. `Matches N` carries comma-separated captures. `PatternError` reports invalid rules. |
| [Text Entry](../Assets/swire/entry.csx) | Use the field or pulse `Prompt` for the owner within 192 units. `Block` prevents editing and closes an open field. Read `InUse` and `User`. |
| [Interactive Panel](../Assets/swire/controls.csx) | Choose 0–16 switches, knobs and momentary buttons each. Use opens the panel. Disable **Open Panel** for the original face controls. |
| [User](../Assets/swire/controls.csx) | Hold `Fire` to keep pressing the original Wire control even if it moves. Return to zero to release. Short pulses still work. |
| [Value Bank](../Assets/swire/constants.csx) | Mix eight labeled numbers with a string, a vector and a pitch/yaw/roll angle. |
| [Camera Controller](../Assets/swire/vehicles.csx) | Enable **Player View** for the owner or link `Seat` or `Seats` for occupants. Set `Activated` high to switch and low to release. Feed steering is still available. |
| [Eye Pod](../Assets/swire/vehicles.csx) | Drive `SetPitch`, `SetYaw` or `SetViewAngle`. Use **Freeze Pitch** and **Freeze Yaw** for axis locks. `UnfreezePitch` and `UnfreezeYaw` release axes independently. |
| [RT Camera and RT Screen](../Assets/swire/views.csx) | Under Visuals, link the screen’s `Camera` to `Video`. Set `Active` and camera `FOV`. On the screen, `Scale X` and `Scale Y` define the visible fraction. `Scroll X` and `Scroll Y` set its origin. Try scale 0.5 and scroll 0.25 on both axes to see the central quarter. |
| [HUD Indicator](../Assets/swire/media.csx) | Select bar, number, gradient, circle or semicircle. Show it to the owner, guests opting in with Use or linked seat occupants. |
| [Holo Emitter](../Assets/swire/effects.csx) | Change position or pulse `Draw` to add a dot. `LineBeam` draws to the next dot and `GroundBeam` draws from the origin. Set both `FadeTime` and **Max fade time** to zero for a persistent drawing. See [Holo Emitter](HoloEmitter.md). |
| [Character LCD](../Assets/swire/displays.csx) | Choose 1–56 columns and 1–16 rows. The default is 16 × 2. Set `CharAddress` and `Char` and pulse `Clk`, or connect a Write Port to `Memory` and finish with a refresh at 1023. |
| [Clutch](../Assets/swire/mechanics.csx) | Link `Pairs` to an Advanced Marker’s `Entities`. Entries 1–2 and 3–4 form two ball joints with common `Friction`. The original single hinge works without a list. |
| [Hydraulic](../Assets/swire/mechanics.csx) | Use the [Hydraulic tool](Guide.md#hydraulic) to pick two surface points and a separate controller. The spring uses mass-based defaults, pull-only Winch and optional Fixed Axis. [Editor checks](../Tests/hydraulic.csx) cover load response, placement, wiring and cleanup. |
| [Teleporter](../Assets/swire/mechanics.csx) | `Jump` moves the joint-connected bodies together by default. Relative offsets, rotation, velocity and spin move with the assembly. A denied body aborts the whole move. Disable **Move Assembly** for the old single-body action. |
| [Prop Spawner](../Assets/swire/worldtools.csx) | Set **Spawn Delay**, **Spawn Frozen** and **Undo Delay**. Link `UndoEnt` to a marked copy and pulse `UndoSelected`. The regular `Undo` removes the newest copy. |
| [Data Plug and Data Socket](../Assets/swire/connectors.csx) | Use A through H in both directions alongside addressed `Memory`. Plain Plug and Socket remain available. |

### Chat example

Enable **Listen To Chat**, **Ignore Case** and **Lua Patterns**, then enter `^go%s+(%d+)$` as the first rule. A public message of `Go 52` gives `Match 1` = 1 and `Matches 1` = `52`. Connect Text Screen’s `Source` to `Matches 1` to display the number. The [matcher](../Assets/swire/chat.csx) supports classes, sets, anchors, quantifiers, captures, backreferences, balanced pairs and frontiers. Patterns are limited to 128 characters and a bounded search. The receiver skips messages marked suppressed or filtered.

### Character LCD addresses

| Address | Purpose |
|---|---|
| 0–1002 | Character storage in row order. The visible address is `row × columns + column`, starting at zero. |
| 1003–1005, 1006–1008 | Background RGB and text RGB, each 0–255 |
| 1009, 1010 | Up to 56 columns, 42 rows and 1,003 cells via memory |
| 1011 | Write at the cursor and advance. In shift mode, shift each row and write at the fixed cursor. |
| 1014, 1015 | Reverse direction and enable shift mode |
| 1016 | Contrast starts at 1. Higher values darken the cells and background |
| 1017, 1018 | Clear the specified zero-based row or clear all visible cells |
| 1019–1022 | Blink, cursor height fraction, wrapped address and cursor enable |
| 1023 | Write 1 to display buffered changes without copying Char to CharAddress |

## Gates

| Group | Changes |
|---|---|
| [Time and Arithmetic](../Assets/swire/advancedgates.csx) | OS Time, OS Date, Time/Date Decoder, Server Time sampled while `Clk` is nonzero, and Quadratic Formula with `Pos` and `Neg` roots. |
| [Memory](../Assets/swire/advancedgates.csx) | Grid RAM has separate read and write XY coordinates from 0 to 63. Write Only Memory accepts four cells at addresses 0–3 and returns zero. |
| [Vector](../Assets/swire/vectors.csx) | Random unit vector, multiplexer, demultiplexer, eight-way selector, vector bounds, angles in radians and string output. Use `Scalar` for the 1–8 routing index. |
| [Angle](../Assets/swire/advancedgates.csx) | 21 typed operations including composition, decomposition, basis vectors, derivatives, arithmetic, wrapping, selection, comparison, shifts, clamps and formatting. Angle outputs can feed vector inputs. |
| [Entity](../Assets/swire/advancedgates.csx) | 18 operations including local velocity, mass center, coordinate transforms, bearing, elevation, name, player and validity tests, comparisons and selection. Wire `Point` for spatial queries. |
| [Text](../Assets/swire/text.csx) | Concatenate or select from A through H. Use `Index` from 1 to 8. The `Replacer` input overrides the configured replacement literal. |

## Verification boundaries

[Editor regression checks](../Tests/workshop.csx) exercise signal delivery, typed cables, gates, displays, chat rules, the native fire effect and turret traces. Explosion tests inspect and cancel the native event before network spawning. [Tool](../Tests/tools.csx), [mechanics](../Tests/mechanics.csx), [vehicle](../Tests/vehicles.csx) and [world](../Tests/world.csx) checks cover placement, interaction and cleanup. Local Play checks covered projection, RT video, the panel, camera activation and release, and local delivery of a chat event. Remote clients and live blast damage still need multiplayer verification.

## Original menu reconciliation

The 20 differently named entries from the baseline review are grouped below. The alternatives explain where to look in S&Wire. A match here indicates a related component, without guaranteeing port compatibility.

| Workshop | S&Wire |
|---|---|
| Debugger, Wire | Debugging Tool, Wiring Tool |
| Expression, Gates | Expression 2, Gate |
| Constant Value | Value or Value Bank |
| Interactive Prop | Interactive Panel |
| Numpad Input | Key Input for a bound key. The clickable Numpad is a separate device. |
| 7 Segment Display, Pixel | Seven Segment, RGB Pixel |
| Cam Controller, EGP Screen | Camera Controller, Graphics Screen |
| Holographic Emitter, Holographic Grid | Holo Emitter, Holo Grid |
| RT Camera, RT Screen | Originally Camera and Camera Monitor. Both RT devices now have their own entries. |
| Gimbal (Facer), Nailer | Gimbal, Fastener |
| Adv. Entity Marker | Advanced Marker |
| Laser Pointer, Laser Pointer Receiver | Pointer, Pointer Receiver. S&Wire pairs them by owner and channel. |

<details>
<summary>63 shared menu names by Workshop group</summary>

| Group | Entries |
|---|---|
| I/O (13) | Advanced Input, Button, Constraint Latch, Dual Input, Dynamic Button, Eye Pod, Graphics Tablet, Keypad, Lever, Pod Controller, Relay, Text Entry, User |
| Display (15) | Character LCD, Colorer, Console Screen, Digital Screen, FX Emitter, HUD Indicator, Indicator, Lamp, Light, Oscilloscope, Painter, Screen, Sound Emitter, Text Screen, Trail |
| Physics (17) | Balloon Deployer, Buoyancy, Clutch, Exit Point, Forcer, Freezer, Grabber, Hoverball, Hydraulic, Motor, Prop Spawner, Teleporter, Thruster, Vector Thruster, Vehicle Controller, Weight, Wheel |
| Detection (12) | Beacon Sensor, Damage Detector, Entity Marker, GPS, Gyroscope, Locator, Ranger, Speedometer, Target Finder, Text Receiver, Trigger, Water Sensor |
| Data (6) | Data Plug, Data Socket, Data Store, Data Transferer, Radio, Two-way Radio |

</details>

### How the inventory was checked

The installed root was `~/drives/ssd1/SteamLibrary/steamapps/workshop/content/590830/3856907985`. I checked `wire/tools/wiretabentries.csx` against the tool class names and `WmParts.Add` registrations. There are 87 entries with a part ID, one Signal Bridge entry for two part IDs, and four tools. Gate definitions come from `wire/gates/gates.*.csx`.

For S&Wire I checked the [menu](../Assets/swire/tab.csx), [device and gate catalog](../Assets/swire/catalog.csx), [placement definitions](../Tools/build_devices.py), [native device ports](../Assets/swire/ports.csx) and the component implementations. The comparison counts the installed package only. The [Garry’s Mod inventory](Coverage.md) has a different scope.
