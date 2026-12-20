# Basic Wiremod components for review

For the latest results and current port names see the [component comparison](ComponentParity.md). This earlier review records the baseline.

**Approved scope · 55 of 106 upstream tools · Basic component pass**

The 55 rows count tools. Plug and Socket share a row, and Gates covers the basic subset below. The reference for this pass is [Wiremod d2535e0](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua). [Coverage](Coverage.md) records the current mapping. [The player guide](../README.md#player-tracking-spotlight) shows how to wire a spotlight.

## Implementation and verification

| Area | Editor checks | Remaining differences and live checks |
|---|---|---|
| Detection | [Two player prefabs, closest selection, hold, cycling, channel references, trigger crossings and light control](../Tests/beacons.csx). [Damage events, health fallback and reset](../Tests/mechanics.csx). | Verify beam alignment and highlights with two connected players. SteamID64 and Sandbox model and object names replace GMod identifiers. No CPPI buddy list. Health-only changes lack attacker and impulse details. |
| Controls | [Masked keypad, two-second results, virtual key release, simultaneous keys and value labels](../Tests/controls.csx). [Physical hit tests for all 16 keys](../Tests/devices.csx). | Test creator and driver keys with separate clients. The panel has a fixed layout. User operates permitted Wire controls. The keypad mask only affects its readout. |
| Logic and connections | [Sparse sockets, connected zero, live operation changes, pulse timing and button-to-light circuit](../Tests/logic.csx). [Relay resizing, 32 signals, radio isolation and collision restoration](../Tests/links.csx). [Socket detachment](../Tests/storage.csx). | S&Wire uses float signals and fixed simulation steps. The existing picker and named ports remain. The full upstream gate catalog and Lua event ordering are outside this pass. |
| Motion | [Motor reversal, marked bodies and joint release](../Tests/mechanics.csx). [Hydraulic placement, spring response, winch slack and axis guidance](../Tests/hydraulic.csx). [Tether and welded balloon checks](../Tests/world.csx). | Verify actual break thresholds under load, wheel traction, immersion, balloon damage and water traces in Play. Buoyancy checks the body origin. |
| Seats | [Driver presence, exit transforms, ejection, lock restoration and eye limits](../Tests/vehicles.csx). | Test remote driver inputs. Locks prevent entry to empty seats. Human drivers retain control of the buggy. |
| Feedback | [Light switching](../Tests/logic.csx) and [spotlight color, brightness and angle](../Tests/links.csx). | Check lighting, indicator transparency and sound playback on clients. Sound uses installed Sandbox sound events. |

The editor tests create temporary scenes. A live multiplayer session and a published Workshop build require separate verification.

## In-game comparison checklist

Each component name links to the original implementation. The checks below describe what to compare. Treat these as comparison scenarios. Some still require live play. For each device, also check placement, settings, port types, existing connections, removal and multiplayer behavior.

### 1. Detection and tracking

| # | Component | What to compare in game |
|---|---|---|
| 1 | [Target Finder][target_finder] | Select players, NPCs, vehicles, props and device classes. Compare owner exclusions, names, IDs, ignored entities, range, ranking, scan interval, highlighting and independent target channels. |
| 2 | [Beacon Sensor][sensor] | Read a specific target channel. Compare local offsets, world coordinates, bearing, elevation, direction and target velocity, including normalization and target loss. |
| 3 | [Locator][locator] | Move the locator on a vehicle. Compare its reported position and velocity at a stationary sensor. |
| 4 | [Waypoint][waypoint] | Connect a loop and run two sensors through it independently. Check arrival radius, route list and removal of the next waypoint. |
| 5 | [Ranger][ranger] | Compare distance, angle, hit entity, surface normal, water, ignored objects and the value reported on a miss. |
| 6 | [Trigger][trigger] | Change filters by wire. Check which entities entered and exited, the full occupant list and the count when two players cross together. |
| 7 | [Entity Marker][emarker] | Link, replace and delete the marked prop. Check that downstream devices release stale references. |
| 8 | [Advanced Entity Marker][adv_emarker] | Add and remove several props. Compare list order, numbered outputs, count and clear. |
| 9 | [Damage Detector][damage_detector] | Compare separate hits, attacker, victim, position, force and damage type. Check reset with more than one linked prop. |
| 10 | [GPS][gps] | Save several positions, cycle and remove them, then compare the reported coordinates. |
| 11 | [Gyroscope][gyroscope] | Rotate through the angle boundary. Compare signed and unsigned readings, axis order and the combined angle output. |
| 12 | [Speedometer][speedometer] | Drive forward, backward and sideways. Compare axis signs, local and world values, angular speed and unit conversions. |
| 13 | [Water Sensor][watersensor] | Lower a mounted sensor into water and lift it out. Check both transitions. |
| 14 | [Pointer Receiver][las_receiver] | Pair the pointer, move across surfaces and release. Check position, hit data, active state and separation between users. |

### 2. Buttons and controls

| # | Component | What to compare in game |
|---|---|---|
| 15 | [Button and Switch][button] | Check momentary and toggle operation, custom output levels, Set behavior and the identity of the player pressing it. |
| 16 | [Dynamic Button][dynamic_button] | Repeat the button checks and compare pressed and released color, material and movement. |
| 17 | [Lever][lever] | Check drag limits, minimum and maximum values, SetValue and the player using the handle. |
| 18 | [Keypad][keypad] | Check masked entry, cancellation, correct and incorrect codes and the duration of each result signal. |
| 19 | [Numpad][numpad] | Compare the ten digits plus decimal, Enter and four arithmetic keys. Test simultaneous keys, toggle and custom output levels. |
| 20 | [Numpad Output][output] | Hold and release a virtual key. Check which devices respond and what happens when the source is removed. |
| 21 | [Key Input][input] | Check press, release, toggle, configured on and off values and ownership. |
| 22 | [Dual Input][dual_input] | Press both keys in different orders. Check precedence, release and the idle value. |
| 23 | [Advanced Input][adv_input] | Compare increase and decrease bindings, ramp speed, start value, limits and reset. |
| 24 | [Interactive Panel][interactiveprop] | Check which controls belong to each model, their hit areas and the output produced by each action. |
| 25 | [User][user] | Aim at a usable prop, trigger Use by wire and check reach, permissions and release. |

### 3. Basic logic and signal connections

| # | Component | What to compare in game |
|---|---|---|
| 26 | [Value and Value Bank][value] | Check configurable number outputs, names, order and editing an already wired value. |
| 27 | [Basic Gates][gates] | Compare the operation subset below, including unwired pins, repeated pulses, reset and editing the operation in place. |
| 28 | [Relay][relay] | Switch several signals together. Check configurable pole and position counts, the normal position, off state and key control. |
| 29 | [Plug][plug] and [Socket][socket] | Check physical attachment, range, force needed to detach, signal direction and values after reconnecting. |
| 30 | [Radio][radio] | Check channel matching, selectable signal count, owner restrictions and transmitter removal. |
| 31 | [Two-way Radio][twoway_radio] | Pair two units, send different values in both directions and replace one unit without mixing pairs. |

**[Basic gate operations](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/gates)** include AND, OR, NOT, XOR, NAND, NOR, XNOR, add, subtract, multiply, divide, minimum, maximum, clamp, comparisons, range checks, If, Select, Router, latches, toggle, counter, timer, clock and delay. Check how a button pulse travels through a counter and a relay to a light. Keep the rest of the gate library outside this pass.

### 4. Motion and constraints

| # | Component | What to compare in game |
|---|---|---|
| 32 | [Motor][motor] | Mount a hinge, reverse it and stall it under load. Compare axis, torque, friction and speed multiplier. |
| 33 | [Hydraulic][hydraulic] | Drive extension and retraction by wire. Compare actual and target length, spring strength and damping under load. |
| 34 | [Clutch][clutch] | Link rotating bodies, vary friction, disengage and remove the clutch while moving. |
| 35 | [Constraint Latch][latch] | Compare weld strength, collision modes and Welded feedback when the joint breaks or releases. |
| 36 | [Fastener][nailer] | Trace two props and compare weld, hinge and ball socket placement, range and strength. |
| 37 | [Grabber][grabber] | Change reach and strength, pick up a moving object and check holding and entity outputs on break or release. |
| 38 | [Freezer][freezer] | Compare freezing, collision control and restoration on release or removal. |
| 39 | [Forcer][forcer] | Compare force through the center, off-center force, velocity, range and reaction on the mount. |
| 40 | [Gimbal][gimbal] | Rotate the mount while switching between a position, direction and angle. Check offsets and disabling. |
| 41 | [Weight][weight] | Change a prop’s mass and compare feedback, limits and restoration. |
| 42 | [Buoyancy][buoyancy] | Compare floating and sinking at different percentages, prop masses and immersion depths. |
| 43 | [Balloon Deployer][balloondeployer] | Check deployment, tether length, lift, weld and popping options, deployed state and balloon reference. |
| 44 | [Thruster][thruster] | Compare forward and reverse thrust, limits, water behavior and on/off response. |
| 45 | [Vector Thruster][vthruster] | Check local and world directions, pitch and yaw, vector magnitude and multiplier behavior. |
| 46 | [Hoverball][hoverball] | Change target height and load. Compare height error, speed, resistance and on/off behavior. |
| 47 | [Wheel][wheel] | Check axle placement, forward and reverse values, braking, torque and speed adjustment. |

### 5. Seats and vehicle controls

| # | Component | What to compare in game |
|---|---|---|
| 48 | [Pod Controller][pod] | Enter and leave a seat. Check driver identity, key and aim outputs, locks, ejection and clearing held inputs. |
| 49 | [Eye Pod][eyepod] | Compare absolute and relative view controls, limits, reset and behavior after the driver exits. |
| 50 | [Exit Point][exit_point] | Check exit position and facing on a moving vehicle using both local and world coordinates. |
| 51 | [Vehicle Controller][vehicle] | Compare throttle, steering, handbrake, engine, lock and what happens when a player takes the wheel. |

### 6. Simple feedback

| # | Component | What to compare in game |
|---|---|---|
| 52 | [Indicator][indicator] | Drive below, between and above the two thresholds. Compare color interpolation and alpha. |
| 53 | [Lamp][lamp] | Check projected light, color, brightness, beam angle, distance and switching. |
| 54 | [Light][light] | Compare color, brightness, range and turning the light off. |
| 55 | [Sound Emitter][soundemitter] | Check sound selection, play, stop, toggle, repeat, pitch, volume and silence after removal. |

## Boundaries

Keep the existing S&Wire cone and box searches, adjustable origin and direct outputs while comparing the original spherical search. Check existing circuits before changing defaults or port names. The priority is that a working contraption stays wired.

Leave out programming and editors, every screen and display, graphics tablets, HUDs, holograms, cameras, text and keyboard systems, advanced memory and data transfer, specialized gate families, cosmetic effects, combat devices, prop spawning and teleportation. Include only the wiring changes required by the listed parts.

[Full review](WiremodParityReview.md) · [Wiremod tool definitions](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/stools) · [S&Wire source](../Assets/swire/)

[target_finder]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_target_finder.lua
[sensor]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_sensor.lua
[locator]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_locator.lua
[waypoint]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_waypoint.lua
[ranger]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_ranger.lua
[trigger]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_trigger.lua
[emarker]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_emarker.lua
[adv_emarker]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_adv_emarker.lua
[damage_detector]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_damage_detector.lua
[gps]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_gps.lua
[gyroscope]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_gyroscope.lua
[speedometer]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_speedometer.lua
[watersensor]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_watersensor.lua
[las_receiver]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_las_receiver.lua
[button]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_button.lua
[dynamic_button]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_dynamic_button.lua
[lever]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_lever.lua
[keypad]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_keypad.lua
[numpad]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_numpad.lua
[output]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_output.lua
[input]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_input.lua
[dual_input]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_dual_input.lua
[adv_input]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_adv_input.lua
[interactiveprop]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_interactiveprop.lua
[user]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_user.lua
[value]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_value.lua
[gates]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_gate.lua
[relay]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_relay.lua
[plug]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_plug.lua
[socket]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_socket.lua
[radio]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_radio.lua
[twoway_radio]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_twoway_radio.lua
[motor]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_motor.lua
[hydraulic]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_hydraulic.lua
[clutch]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_clutch.lua
[latch]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_latch.lua
[nailer]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_nailer.lua
[grabber]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_grabber.lua
[freezer]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_freezer.lua
[forcer]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_forcer.lua
[gimbal]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_gimbal.lua
[weight]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_weight.lua
[buoyancy]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_buoyancy.lua
[balloondeployer]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_balloondeployer.lua
[thruster]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_thruster.lua
[vthruster]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_vectorthruster.lua
[hoverball]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_hoverball.lua
[wheel]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_wheel.lua
[pod]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_pod.lua
[eyepod]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_eyepod.lua
[exit_point]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_exit_point.lua
[vehicle]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_vehicle.lua
[indicator]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_indicator.lua
[lamp]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_lamp.lua
[light]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_light.lua
[soundemitter]: https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_soundemitter.lua
