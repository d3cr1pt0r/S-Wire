# Workshop tool audit

## Implementation follow-up

Use [Garry’s Mod Wiremod](https://github.com/wiremod/wire) as the behavioral reference. The Workshop item is a secondary comparison. The comparison below records S&Wire `3115c56` on 2026-12-20 against the installed Workshop item `3856907985/wire`. Its findings, counts and source line numbers describe the **pre-change build**. Expression 2 is excluded. See the [placement guide](../README.md#tool-controls) and [Wheel, Motor and Turret instructions](../README.md#wheel-motor-and-turret) for the updated controls.

| Area | Implementation and checks |
|---|---|
| Turret | The Gun picker selects a model and its Sandbox firing sound. The [Wiremod tracer choices](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/stools/turret.lua#L60-L74) use Sandbox tracer effects. The [actuator tests](../Tests/actuators.csx) select every tile, place an attached prefab, verify the model and muzzle, shoot a target, reject a pulse on cooldown and check hit retention. |
| Wheel | Four wheel models, an axle on the selected prop or map and configurable drive values. The tests measure rotation, reversal, brake response and control on all three axes. Existing native wheels retain their old attachments. |
| Motor | The player selects a driven prop, a base or the map, then the controller. Tests cover alignment, offset, torque scaling, release at zero, reconfiguration, cancellation and deletion. The marker-driven path remains available to existing circuits. |
| Presets and mounting | [Model choices](../Assets/swire/models.csx) include the previously missing presets. [Catalog checks](../Tests/catalog.csx) validate the IDs against tool settings. The two Workshop segment models use S&Wire’s segment mesh at two sizes when Wiremod Port is absent. Tools use preset tiles. The Lever uses its two valve handles. Map placement holds chips in place by default, matching the [WireLib.Weld fallback](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/server/wirelib.lua#L946-L961). |
| Linking | [Placement](../Assets/swire/placement.csx) supports direct prop, camera, vehicle and seat selection. The pointer can select a receiver directly. Tests cover actual marker tool input, clutch pairs, multi-prop freezing, RT links and [seat and driver behaviour](../Tests/vehicles.csx). Pod `Entity` is the driver. Use `AimEntity` for the object in the crosshair. |
| Devices | [Controls and display checks](../Tests/parity.csx) exercise typed constants, pixel and light colours, camera resolution and HDR target creation, radio arbitration, nearest partner changes, thrust directions, hover feedback and the Data Socket weld. [Mechanics checks](../Tests/mechanics.csx) exercise two-target latches and suspended gravity. See [coverage](Coverage.md) for individual entries. |

The editor tests use local scenes and a local player. Remote clients, audible sound, the appearance of rendered camera frames and every combination of options still need in-game comparison. Workshop behaviour is derived from the installed source.

## Original findings

**66 of 91 menu entries have at least one documented difference.** Of those, 47 have a specific control, port or behaviour difference, eight more have a linking workflow difference, and 11 more have a model difference alone in this review. A missing skin and a wheel that cannot turn have very different consequences. The remaining 25 entries have no finding in these checks and still need full behaviour tests.

| Check | Entries | What was counted |
|---|---:|---|
| Model selection | 27 | 8 lack every named model from the corresponding Workshop tool. 19 lack part of the list. |
| Linking and placement | 19 | 18 lack the direct right-click linking or selection workflow, including Clutch and Laser Pointer. Motor lacks the three-step placement workflow. |
| Controls and behaviour | 47 | At least one specific setting, wire input, output or behaviour differs. |

These three counts overlap. A row is counted once in the total. The 63 entries beyond Turret, Wheel and Motor include 44 with specific control or behaviour differences.

## Wheel can be driven while physically locked

[Wheel tool](../Assets/swire/physics/tools.csx) · [Placement](../Assets/swire/placement.csx) · [Native port adapter](../Assets/swire/ports.csx)

In an isolated s&box editor scene I used the actual placement tool’s `Build` method with its default attachment, a frozen rigidbody support and a wired `Forward = 1`. I disabled gravity on the wheel and advanced 100 ticks of 0.02 seconds each. I repeated the test with the generic attachment off and `WheelJoint.Body` assigned to the same support.

| Test | Fixed to base | Axle connected | Command (°/s) | Measured angular velocity (rad/s) |
|---|---|---|---:|---|
| Default S&Wire | Yes | No | −1000 | (0, 0, 0) |
| Axle-only control | No | Yes | −1000 | (0, −17.4533, 0) |

The default path added a `FixedJoint` to the support. The native `entities/wheel/basic.prefab` has an unassigned `WheelJoint.Body`. Sandbox’s own `Weapons/ToolGun/Modes/Wheel/WheelTool.cs` assigns that body on placement. S&Wire omits this step. Simply turning off attachment leaves the axle unconnected.

Workshop uses a hinge when attaching, with selectable local X, Y or Z axis (Y by default). It offers car tyre, bicycle, tractor and smooth wheel models. `A` selects configurable forward, reverse and stop values (1, −1 and 0). `Break` is spelled that way in the source and reduces angular velocity by a percentage. `SpeedMod` scales drive torque by `1 + SpeedMod / 100`. Use reverses direction. Default torque is 3000 with a scale of 100 before clamping. S&Wire exposes the native wheel’s forward, reverse, brake, steering, speed and power controls through a single prefab.

Workshop evidence is in `tools/parttools.physics.csx` lines 2610–2616 and 2855, `core/wireplacement.csx` line 185 and `parts/parts.physics.csx` lines 797–871.

## Motor changes what Mul means

[Motor tool](../Assets/swire/mechanics/tools.csx) · [Joint creation](../Assets/swire/mechanics.csx) · [Drive code](../Assets/swire/mechanics.csx)

Workshop selects a driven prop, a base prop or map point, then a separate controller position. It aligns the contact points to the base normal with a configurable offset (default 2). Updating the controller rebuilds the same hinge. Reload cancels or removes the motor. S&Wire makes the controller itself one end of the joint and acquires the other through a marker or trace. It offers strength and collision inputs, but lacks that placement, offset and rebuild workflow.

I placed and froze the S&Wire Motor controller, wired a marker on the rotor to `Target`, and ran each `Mul` value for 30 ticks at 0.02 seconds. The Workshop columns below are calculated from its source defaults. Targets are hinge commands, independent of how fast a loaded body can actually spin.

| Mul | S&Wire target (°/s) | S&Wire torque cap | Workshop target (°/s) | Workshop torque cap |
|---:|---:|---:|---:|---:|
| 1 | 120 | 10,000 | 3,600 | 100,000 |
| 0.5 | 60 | 10,000 | 3,600 | 50,000 |
| −1 | −120 | 10,000 | −3,600 | 100,000 |
| 0 | 0, drive enabled | 10,000 | Drive disabled | — |

Workshop uses `abs(500 × Mul) × 200` for the default torque cap. The default effective hinge friction is 10, compared with 0 in S&Wire. At zero the linked S&Wire controller actively brakes. With only a trace and no linked target, zero drops the joint. Workshop keeps the hinge and disables the drive.

Workshop evidence is in `tools/motortool.csx` lines 4–38 and 289–376 and `parts/parts.constraint.csx` lines 156–170 and 568–679. The [existing test](../Tests/mechanics.csx) explicitly expects −120 at −1, so it enforces the current discrepancy.

## Turret has no gun selection

[Device generator](../Tools/build_devices.py#L288) · [Turret tool](../Assets/swire/effects/tools.csx) · [Firing code](../Assets/swire/ordnance.csx) · [Existing test](../Tests/workshop.csx)

Workshop offers MP5 (default), M4A1, USP, 1911, Magnum, shotgun and M700. The model determines the appearance and the muzzle position. Damage, bullet count, force, delay and spread are separate controls shared by all seven. All seven guns and all four Wheel models loaded successfully with `Model.Load` in the installed game.

S&Wire assigns housing 302 (Beam caster) and the shared model picker. Its test constructs a bare `SWTurret` and checks hits, cooldown and held fire. It never places a selected gun. I built the real settings sheet and placed the default Turret with identity rotation. With targets 100 units along local forward and up, it hit only the upper target.

| Behaviour | Workshop | S&Wire |
|---|---|---|
| Ray | Forward from one unit beyond the selected model’s front bound, with fallback | Up from the object origin |
| Delay | Default 0.05 s, minimum 0.01 s | Default 0.1 s, minimum 0.04 s |
| Shoot during cooldown | Discarded | Queued. A second pulse during cooldown produced a second shot after expiry in the editor test. |
| Spread of 0.5 | 30° after conversion | 0.5° |
| Effects | Sound and tracer text settings and inputs, tracer interval and per-bullet endpoints | Single fixed tracer, no Sound or Tracer inputs |
| HitEntity | Last valid hit, retained on a miss | First valid hit, cleared on a miss |

Workshop evidence is in `tools/wiretab.csx` lines 376–409, `tools/parttools.ordnance.csx` lines 649–680 and `parts/parts.ordnance.csx` lines 433–557.

## Reading the inventory

I matched the 86 part kinds and five other tools in `tools/wiretabentries.csx` to S&Wire. I inspected the Workshop registrations and tool settings, checked [picker ranges](../Assets/swire/modelpicker.csx), [model mappings](../Assets/swire/models.csx), fixed prefabs and imported model equivalents, and enumerated the S&Wire prefab ports in the editor. The three tests above used isolated editor scenes. Workshop behaviour comes from source. I did not test multiplayer or exhaustively test menus and circuits.

For the 70 parts with named Workshop presets, 43 cover the listed models. Across all 70, 62 of 362 per-tool choices are missing, including repeated uses of the same model. A matching fixed model counts as available. An alternative button library does not count as the two specific industrial buttons. These counts exclude the shared custom model path and box option. Workshop also separates weld-to-world from weld-to-prop. These shared differences are excluded from the per-tool totals.

The first column opens the S&Wire tool source. Workshop locations use paths relative to `wire/`. Model names are file stems. A dash means no finding in that column. The workflow column describes a Workshop action that S&Wire lacks. Some builds can achieve the same result with wires, marker lists, channels or automatic targeting.

### Control

| Tool | Missing model presets | Workshop workflow | Control or behaviour difference | Workshop source |
|---|---|---|---|---|
| [Gates](../Assets/swire/gates/tools.csx) | — | — | — | `tools/gatetools.csx L19`<br>`parts/parts.csx L51` |

### I/O

| Tool | Missing model presets | Workshop workflow | Control or behaviour difference | Workshop source |
|---|---|---|---|---|
| [Advanced Input](../Assets/swire/inputs/tools.csx) | `computer_keyboard` | — | — | `tools/parttools.io.csx L576`<br>`parts/parts.io.csx L138` |
| [Button](../Assets/swire/inputs/tools.csx) | **All** · `big_button`, `big_button_2` | — | — | `tools/parttools.csx L50`<br>`parts/parts.csx L137` |
| [Constant Value](../Assets/swire/controls/tools.csx) | — | — | Workshop accepts four independently typed values. Value Bank fixes the output types, so it cannot expose two vector slots. | `tools/parttools.csx L326`<br>`parts/parts.csx L189` |
| [Constraint Latch](../Assets/swire/mechanics/tools.csx) | — | — | Workshop welds Ent1 to Ent2. The S&Wire latch welds its own body to one target. | `tools/parttools.io.csx L1433`<br>`parts/parts.io.csx L370` |
| [Dual Input](../Assets/swire/controls/tools.csx) | `computer_keyboard` | — | — | `tools/parttools.io.csx L293`<br>`parts/parts.io.csx L98` |
| [Dynamic Button](../Assets/swire/controls/tools.csx) | **All** · `big_button`, `big_button_2` | — | — | `tools/parttools.io.csx L1700`<br>`parts/parts.io.csx L447` |
| [Eye Pod](../Assets/swire/vehicles/tools.csx) | — | Link a seat | S&Wire uses symmetric limits, without independent minima and maxima for each axis. | `tools/parttools.vehicle.csx L16`<br>`parts/parts.vehicle.csx L152` |
| [Graphics Tablet](../Assets/swire/controls/tools.csx) | No named list | — | No centred output or draw-background options. | `tools/parttools.interact.csx L16`<br>`parts/parts.interact.csx L458` |
| [Interactive Prop](../Assets/swire/controls/tools.csx) | No named list | — | — | `tools/parttools.interact.csx L926`<br>`parts/parts.interact.csx L1059` |
| [Keypad](../Assets/swire/controls/tools.csx) | No named list | — | Result time is fixed at two seconds. | `tools/parttools.interact.csx L287`<br>`parts/parts.interact.csx L644` |
| [Lever](../Assets/swire/controls/tools.csx) | `m_pipe_valve_leversmall` | — | — | `tools/parttools.io.csx L862`<br>`parts/parts.io.csx L201` |
| [Numpad Input](../Assets/swire/inputs/tools.csx) | `computer_keyboard` | — | — | `tools/parttools.io.csx L16`<br>`parts/parts.io.csx L62` |
| [Pod Controller](../Assets/swire/vehicles/tools.csx) | — | Link a seat | No Disable input, MouseX, MouseY or Vehicle outputs, or nearest-seat search within a configurable range. | `tools/parttools.pod.csx L16`<br>`parts/parts.pod.csx L33` |
| [Relay](../Assets/swire/data/tools.csx) | — | — | No separate No key switching toggle to ignore keys while retaining bindings. | `tools/parttools.io.csx L1135`<br>`parts/parts.io.csx L282` |
| [Text Entry](../Assets/swire/controls/tools.csx) | `computer_keyboard` | Link a seat for driver prompts | Prompt addresses a nearby owner. Workshop can prompt a linked driver and disable manual Use. | `tools/parttools.interact.csx L561`<br>`parts/parts.interact.csx L844` |
| [User](../Assets/swire/controls/tools.csx) | — | — | — | `tools/parttools.io.csx L1982`<br>`parts/parts.io.csx L513` |

### Display

| Tool | Missing model presets | Workshop workflow | Control or behaviour difference | Workshop source |
|---|---|---|---|---|
| [7 Segment Display](../Assets/swire/gates/tools.csx) | No named list | — | — | `tools/parttools.displayfx.csx L16`<br>`parts/parts.displayfx.csx L106` |
| [Cam Controller](../Assets/swire/vehicles/tools.csx) | `camera_entity` | Link seats | Missing tool options for mouse movement, wheel zoom and automatic camera unclipping. | `tools/parttools.camera.csx L16`<br>`parts/parts.camera.csx L471` |
| [Character LCD](../Assets/swire/outputs/tools.csx) | No named list | — | No background or text colour selectors on the placement tool. | `tools/parttools.console.csx L554`<br>`parts/parts.console.csx L126` |
| [Colorer](../Assets/swire/effects/tools.csx) | `cctv` | — | Length is a wire input. No starting range or Output colour toggle in the tool. | `tools/parttools.display.csx L1391`<br>`parts/parts.display.csx L609` |
| [Console Screen](../Assets/swire/media/tools.csx) | No named list | — | — | `tools/parttools.console.csx L16`<br>`parts/parts.console.csx L55` |
| [Digital Screen](../Assets/swire/outputs/tools.csx) | No named list | — | — | `tools/parttools.console.csx L283`<br>`parts/parts.console.csx L90` |
| [EGP Emitter](../Assets/swire/media/tools.csx) | No named list | — | — | `tools/parttools.egp.csx L648`<br>`parts/parts.egp.csx L216` |
| [EGP HUD](../Assets/swire/media/tools.csx) | No named list | Link seats | — | `tools/parttools.egp.csx L285`<br>`parts/parts.egp.csx L112` |
| [EGP Screen](../Assets/swire/outputs/tools.csx) | No named list | — | — | `tools/parttools.egp.csx L16`<br>`parts/parts.egp.csx L56` |
| [FX Emitter](../Assets/swire/effects/tools.csx) | — | — | Delay is a Wire input. The placement tool lacks a starting interval. | `tools/parttools.displayfx.csx L1313`<br>`parts/parts.displayfx.csx L321` |
| [Holographic Emitter](../Assets/swire/effects/tools.csx) | — | Link a reference entity | No Local input, numeric Memory output or maximum fade time setting. | `tools/parttools.displayfx.csx L678`<br>`parts/parts.displayfx.holo.csx L256` |
| [Holographic Grid](../Assets/swire/effects/tools.csx) | — | — | UseGPS is wired only. No starting GPS setting or Use action to toggle it. | `tools/parttools.displayfx.csx L1043`<br>`parts/parts.displayfx.holo.csx L667` |
| [HUD Indicator](../Assets/swire/media/tools.csx) | `segment`, `segment2`, `light_bulb_fitting`, `wall_light` | Link seats | A slot controls placement. No HUD X and Y coordinates or endpoint colour settings. | `tools/parttools.displayfx.csx L287`<br>`parts/parts.displayfx.hud.csx L91` |
| [Indicator](../Assets/swire/outputs/tools.csx) | `segment`, `segment2`, `light_bulb_fitting`, `wall_light` | — | — | `tools/parttools.csx L1155`<br>`parts/parts.csx L507` |
| [Lamp](../Assets/swire/outputs/tools.csx) | `desk_lamp`, `industrial_light`, `ceiling_light`, `security_light` | — | Separate colour channels only. No vector RGB input. | `tools/parttools.display.csx L16`<br>`parts/parts.display.csx L126` |
| [Light](../Assets/swire/outputs/tools.csx) | `industrial_light`, `industrial_strip_light`, `wall_light`, `security_light`, `studio_light_projector` | — | Separate colour channels only. No vector RGB input. | `tools/parttools.csx L1432`<br>`parts/parts.csx L544` |
| [Oscilloscope](../Assets/swire/outputs/tools.csx) | No named list | — | No R, G, B or Length inputs. | `tools/parttools.display.csx L1120`<br>`parts/parts.display.csx L507` |
| [Painter](../Assets/swire/effects/tools.csx) | `cctv` | — | Length is a wire input. No starting range setting in the tool. | `tools/parttools.displayfx.csx L1581`<br>`parts/parts.displayfx.csx L460` |
| [Pixel](../Assets/swire/outputs/tools.csx) | `segment`, `segment2` | — | No PackedRGB or vector Color inputs. | `tools/parttools.display.csx L296`<br>`parts/parts.display.csx L217` |
| [RT Camera](../Assets/swire/media/tools.csx) | No named list | — | No resolution, HDR, maximum FPS or unwired Active setting in the tool. | `tools/parttools.rtcamera.csx L16`<br>`parts/parts.rtcamera.csx L316` |
| [RT Screen](../Assets/swire/media/tools.csx) | No named list | Link a camera | Fixed 4096-unit range and always on when Active is unwired. Both are configurable in Workshop. | `tools/parttools.rtcamera.csx L299`<br>`parts/parts.rtcamera.csx L373` |
| [Screen](../Assets/swire/outputs/tools.csx) | No named list | — | No Round down setting. | `tools/parttools.csx L607`<br>`parts/parts.csx L270` |
| [Sound Emitter](../Assets/swire/outputs/tools.csx) | — | — | No wired SampleName string override. | `tools/parttools.display.csx L563`<br>`parts/parts.display.csx L280` |
| [Text Screen](../Assets/swire/outputs/tools.csx) | No named list | — | No default text colour option in the tool. | `tools/parttools.csx L884`<br>`parts/parts.csx L438` |
| [Trail](../Assets/swire/effects/tools.csx) | `cctv_globe` | — | Length, widths and colour are wire inputs. Missing initial values on the placement tool. | `tools/parttools.display.csx L840`<br>`parts/parts.display.csx L399` |

### Physics

| Tool | Missing model presets | Workshop workflow | Control or behaviour difference | Workshop source |
|---|---|---|---|---|
| [Balloon Deployer](../Assets/swire/mechanics/tools.csx) | `gas_cylinder_01a` | — | Force, length and balloon type are wire inputs. Missing initial values on the placement tool. | `tools/parttools.force.csx L913`<br>`parts/parts.force.csx L679` |
| [Buoyancy](../Assets/swire/mechanics/tools.csx) | — | Select affected props | Percent is a wire input. No starting percentage setting in the tool. | `tools/parttools.force.csx L283`<br>`parts/parts.force.csx L280` |
| [Clutch](../Assets/swire/mechanics/tools.csx) | — | Select controller, pair props, unlink individual pairs | — | `tools/clutchtool.csx L22`<br>`parts/parts.constraint.csx L694` |
| [Detonator](../Assets/swire/effects/tools.csx) | `big_button_2`, `big_button` | Link a target | — | `tools/parttools.ordnance.csx L287`<br>`parts/parts.ordnance.csx L375` |
| [Exit Point](../Assets/swire/vehicles/tools.csx) | — | Link a vehicle | No maximum distance option in the tool. | `tools/parttools.vehicle.csx L396`<br>`parts/parts.vehicle.csx L360` |
| [Explosive](../Assets/swire/effects/tools.csx) | **All** · `oil_drum_explosive`, `gas_cylinder_01a` | — | — | `tools/parttools.physics.csx L1505`<br>`parts/parts.physics.csx L465` |
| [Explosive (Simple)](../Assets/swire/effects/tools.csx) | **All** · `oil_drum_explosive`, `gas_cylinder_01a` | — | — | `tools/parttools.physics.csx L1788`<br>`parts/parts.physics.csx L518` |
| [Forcer](../Assets/swire/mechanics/tools.csx) | — | — | No force multiplier or starting beam length setting on the placement tool. | `tools/parttools.physics.csx L600`<br>`parts/parts.physics.csx L307` |
| [Freezer](../Assets/swire/physics/tools.csx) | — | Select affected props | — | `tools/parttools.physics.csx L877`<br>`parts/parts.physics.csx L375` |
| [Gimbal (Facer)](../Assets/swire/mechanics/tools.csx) | — | — | — | `tools/parttools.force.csx L16`<br>`parts/parts.force.csx L132` |
| [Grabber](../Assets/swire/mechanics/tools.csx) | — | — | No option to suspend gravity while held and restore it on release. | `tools/parttools.physics.csx L2065`<br>`parts/parts.physics.csx L605` |
| [Hoverball](../Assets/swire/physics/tools.csx) | **All** · `beachball`, `sphere` | — | Uses Up and Down. No ZVelocity input or Position, X, Y and Distance outputs. | `tools/parttools.physics.csx L323`<br>`parts/parts.physics.csx L191` |
| [Hydraulic](../Assets/swire/mechanics/tools.csx) | — | — | — | `tools/hydraulictool.csx L23`<br>`parts/parts.constraint.csx L385` |
| [Igniter](../Assets/swire/effects/tools.csx) | — | — | No Ignite players option. | `tools/parttools.ordnance.csx L16`<br>`parts/parts.ordnance.csx L311` |
| [Motor](../Assets/swire/mechanics/tools.csx) | — | Select driven prop, base and controller position | Controller forms one end of the joint. Mul scales speed. A linked motor brakes at zero. | `tools/motortool.csx L22`<br>`parts/parts.constraint.csx L631` |
| [Nailer](../Assets/swire/mechanics/tools.csx) | — | — | Strength is a wire input. No Force limit setting in the tool. | `tools/parttools.physics.csx L2336`<br>`parts/parts.physics.csx L738` |
| [Prop Spawner](../Assets/swire/mechanics/tools.csx) | No named list | — | No SpawnEffect input or placement toggle. | `tools/parttools.ordnance.csx L938`<br>`parts/parts.ordnance.spawner.csx L42` |
| [Teleporter](../Assets/swire/mechanics/tools.csx) | — | — | No Sounds option or Sound input. | `tools/parttools.force.csx L645`<br>`parts/parts.force.csx L414` |
| [Thruster](../Assets/swire/physics/tools.csx) | **All** · `thruster_small`, `thruster_medium`, `thruster_large`, `cola_can` | — | No force bounds, bidirectional toggle or custom effect and sound fields. | `tools/parttools.csx L1703`<br>`parts/parts.csx L641` |
| [Turret](../Assets/swire/effects/tools.csx) | **All** · `w_mp5`, `w_m4a1`, `w_usp`, `w_1911`, `w_magnum`, `w_spaghellim4`, `w_m700` | — | Beam caster, wrong firing axis and origin, missing sound and tracer controls, different spread, cooldown and hit reporting. | `tools/parttools.ordnance.csx L649`<br>`parts/parts.ordnance.csx L435` |
| [Vector Thruster](../Assets/swire/physics/tools.csx) | `thruster_medium`, `thruster_large`, `cola_can` | — | Missing local XY with world Z, force bounds, bidirectional toggle and custom effect and sound fields. | `tools/parttools.physics.csx L16`<br>`parts/parts.physics.csx L116` |
| [Vehicle Controller](../Assets/swire/vehicles/tools.csx) | — | Link a vehicle | — | `tools/parttools.vehicle.csx L758`<br>`parts/parts.vehicle.csx L526` |
| [Weight](../Assets/swire/physics/tools.csx) | — | — | — | `tools/parttools.physics.csx L1238`<br>`parts/parts.physics.csx L419` |
| [Wheel](../Assets/swire/physics/tools.csx) | **All** · `car_tyre`, `bike_wheel`, `tractor_wheel`, `wheel_smooth2` | — | Default attachment fixes the wheel to its support. Axle, drive, braking and reversal differ. | `tools/parttools.physics.csx L2610`<br>`parts/parts.physics.csx L801` |

### Detection

| Tool | Missing model presets | Workshop workflow | Control or behaviour difference | Workshop source |
|---|---|---|---|---|
| [Adv. Entity Marker](../Assets/swire/detection/tools.csx) | — | Select multiple props | — | `tools/parttools.detection.csx L1742`<br>`parts/parts.detection.csx L531` |
| [Beacon Sensor](../Assets/swire/sensors/tools.csx) | — | — | No automatic nearest-locator search with range or Found output. | `tools/parttools.detection.csx L283`<br>`parts/parts.detection.csx L105` |
| [Damage Detector](../Assets/swire/detection/tools.csx) | — | Select monitored props | No Include welded setting. | `tools/parttools.sensor.csx L16`<br>`parts/parts.sensor.csx L140` |
| [Entity Marker](../Assets/swire/detection/tools.csx) | — | Link a prop | — | `tools/parttools.detection.csx L1381`<br>`parts/parts.detection.csx L516` |
| [GPS](../Assets/swire/sensors/tools.csx) | — | — | — | `tools/parttools.csx L2278`<br>`parts/parts.csx L774` |
| [Gyroscope](../Assets/swire/sensors/tools.csx) | — | — | — | `tools/parttools.csx L2812`<br>`parts/parts.csx L830` |
| [Laser Pointer Receiver](../Assets/swire/media/tools.csx) | — | — | — | `tools/parttools.sensor.csx L378`<br>`parts/parts.sensor.csx L442` |
| [Locator](../Assets/swire/sensors/tools.csx) | — | — | — | `tools/parttools.detection.csx L16`<br>`parts/parts.detection.csx L91` |
| [Ranger](../Assets/swire/sensors/tools.csx) | `cctv`, `cctv_globe` | — | — | `tools/parttools.csx L2004`<br>`parts/parts.csx L701` |
| [Speedometer](../Assets/swire/sensors/tools.csx) | — | — | — | `tools/parttools.csx L2545`<br>`parts/parts.csx L799` |
| [Target Finder](../Assets/swire/detection/tools.csx) | `cctv` | — | — | `tools/parttools.detection.csx L551`<br>`parts/parts.detection.csx L215` |
| [Text Receiver](../Assets/swire/controls/tools.csx) | — | — | — | `tools/parttools.sensor.csx L645`<br>`parts/parts.sensor.text.csx L418` |
| [Trigger](../Assets/swire/sensors/tools.csx) | — | — | — | `tools/parttools.detection.csx L1095`<br>`parts/parts.detection.csx L402` |
| [Water Sensor](../Assets/swire/sensors/tools.csx) | — | — | Binary result only. No Depth output. | `tools/parttools.detection.csx L828`<br>`parts/parts.detection.csx L346` |

### Data

| Tool | Missing model presets | Workshop workflow | Control or behaviour difference | Workshop source |
|---|---|---|---|---|
| [Data Plug](../Assets/swire/connectors/tools.csx) | — | — | — | `tools/parttools.data.csx L552`<br>`parts/parts.data.csx L238` |
| [Data Socket](../Assets/swire/connectors/tools.csx) | — | — | No configurable weld on plug or weld strength on Data Socket. The ordinary socket has a separate weld path. | `tools/parttools.data.csx L819`<br>`parts/parts.data.csx L249` |
| [Data Store](../Assets/swire/data/tools.csx) | — | — | — | `tools/parttools.data.csx L1367`<br>`parts/parts.data.csx L534` |
| [Data Transferer](../Assets/swire/data/tools.csx) | — | — | — | `tools/parttools.data.csx L1093`<br>`parts/parts.data.csx L417` |
| [Radio](../Assets/swire/data/tools.csx) | — | — | Workshop radios send and receive on one channel. S&Wire assigns a transmit or receive role and receivers select one transmitter. | `tools/parttools.data.csx L16`<br>`parts/parts.data.csx L78` |
| [Two-way Radio](../Assets/swire/connectors/tools.csx) | — | — | Workshop leaves channel zero unpaired and looks up the nearest partner. S&Wire allows zero and holds an exclusive pair. | `tools/parttools.data.csx L284`<br>`parts/parts.data.csx L152` |

### Other tools

| Tool | Missing model presets | Workshop workflow | Control or behaviour difference | Workshop source |
|---|---|---|---|---|
| [Debugger](../Assets/swire/debugger.csx) | N/A | — | — | `tools/debuggertool.csx L181` |
| [Wire](../Assets/swire/wiring.csx) | N/A | — | — | `tools/wiretool.csx L17` |
| [Wirelink](../Assets/swire/bridge.csx) | N/A | — | — | `tools/wirelinktool.csx L20` |
| [Signal Bridge](../Assets/swire/bridge.csx) | N/A | — | — | `parts/signalbridge.csx L55` |
| [Laser Pointer](../Assets/swire/media.csx) | N/A | Link one receiver and reload to unlink | — | `tools/laserpointertool.csx L162` |
