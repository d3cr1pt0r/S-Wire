# Component mode inventories and acceptance log

Base worktree a873c70763ec89d34236063467d11dcc4e1fb4f6. Pinned wiremod/wire d2535e0ae77755695079c32d7b75c7dba528f3ce, clean tracked files. Untracked plan.txt and review.py outside lua. Paths below are relative to lua. Changes to component scripts, shared wiring and guidance, generated tools, Tests, Tools and these reports are pending in the worktree.

## Final review

All 30 planned mode inventories are implemented in the worktree. Rows 01, 16 and 24 retain their earlier host Play evidence and serve as regression controls. The other 27 have individual editor and host Play results below. Each link gives the comparison with the pinned sources, including deliberate local differences. All [eleven original stale connections](ComponentPorts-Phase2.md#eleven-initial-failures) have regression coverage.

| Row and inventory | Verified behavior | Local differences and limits |
|---|---|---|
| [01 Clock](ClockPorts.md) | Five waves and transition timing | Local fallbacks and two extra waves |
| [02 Latch](#02-latch) | Six modes, all 36 edit pairs | Default unwired toggle high is 1 |
| [03 Function](#03-function) | 28 actions including input-free PI | Float signals |
| [04 Multi Gate](#04-multi-gate) | 12 actions, fixed Select and compact reductions | Unwired script fallback retained |
| [05 Vector Measure](#05-vector-measure) | 11 actions including exact equality | Distance and angle measures retained |
| [06 Calendar](#06-calendar) | Four modes and decoder fan-out | Host date and clock |
| [07 Text Gate](#07-text-gate) | 20 operations, text and number consumers | Bounded pattern and string processing |
| [08 Vector Gate](#08-vector-gate) | 35 operations, typed bounds and eight-way routing | Local component readings and Clear |
| [09 Angle Gate](#09-angle-gate) | 21 operations, typed angle and axes | Guarded near-zero division |
| [10 Entity Gate](#10-entity-gate) | 18 operations and invalid targets | Local names and helper views |
| [11 Button](#11-button) | Four layouts, held controls and identity | Local Pressed output and use adapter |
| [12 Dynamic Button](#12-dynamic-button) | Four layouts, tint, ownership and fan-out | Animated cap replaces Source materials |
| [13 Colorer](#13-colorer) | Paint, sample, hit and miss | Out reports the local hit |
| [14 Speedometer](#14-speedometer) | Four layouts and moving body | Velocity and Magnitude remain |
| [15 Screen](#15-screen) | Both row counts, Hold and labels | One row by default |
| [16 Gate](GatePorts.md) | 33 operations, Add → Divide and Percent | Percent uses Value and Max |
| [17 Relay](#17-relay) | 80 matrices and moved slots | Creator or driver bindings |
| [18 Radio](#18-radio) | 32 counts, paired transfer and memory | Integer frequency and host steps |
| [19 Target Finder](#19-target-finder) | Ten slot counts, beacon contact and deletion | Local filter and highlight options |
| [20 Interactive Panel](#20-interactive-panel) | Counts 0–16 and held button release | Configurable panel and 0–1 knobs |
| [21 Ranger](#21-ranger) | 1,024 masks, trace and typed receivers | Local IDs and Hit |
| [22 Text Receiver](#22-text-receiver) | 0–24 rules in both modes and captures | Capture text and opt-in public chat |
| [23 Value Bank](#23-value-bank) | Four slot types, removal and E2 reads | Four flexible slots plus fixed outputs |
| [24 Beacon Sensor](BeaconPorts.md) | Selectable measurements and target tracking | Local sensor readings and Restart |
| [25 Vector Thruster](#25-vector-thruster) | 12 settings combinations and removal under load | Local exhaust, loop and force units |
| [26 Plug](#26-plug) | Independent letter or array exchange | One-based numeric arrays |
| [27 Socket](#27-socket) | All four pairs and joint lifetime | Local seating and pairing |
| [28 Light](#28-light) | Glow controls, RGB and Lamp regression | Local lights and additive sprite |
| [29 Holo Emitter](#29-holo-emitter) | Direct and wired frames, GPS and grid loss | Local coordinates, drawing and storage |
| [30 RT Screen](#30-rt-screen) | 11 effects, six shared inputs and host GPU samples | Procedural masks and noise, client assets pending |

### Shared wiring

The device declares its active sockets and its own state changes. [SWDevice](../Assets/swire/core.csx) caches the layout, snapshots the committed pins, batches interacting settings and reads per-name revision counters. Each participating direction supplies a host-synced dictionary. Devices with fixed ports allocate neither dictionary. [SWCable](../Assets/swire/cable.csx) reconciles both directions, including typed receivers, cleanup and replication. The HUD, help, debugger and E2 read the same active definitions. The E2 chip retains its separate rebind path. A malformed Light edit used to apply Glow before rejecting SpriteSize. Placement now checks the payload before invoking mode setters. The tests verify retained driven glow wires and rejected RT effect names.

### Network Play

Run [network.csx.in](../Tests/Play/network.csx.in) in a fresh isolated editor lobby by replacing STEP with the stage number in a temporary Assets script. Let both logs report their result before removing the script and reloading the next stage. Use stages 0, 1 and 2 on the host. Join one local client and wait until it has loaded the scene. Run stages 3–7 with that client connected. Check stages 3, 5 and 7 for 30 rows, 31 devices including the grid, and zero failures on both peers. A further late join can repeat stage 7.

- Host placed all 30 using the Toolgun. A removal and restoration advanced the selected revision to 1. The first client saw the saved modes and revisions. It requested another removal and restoration through placement RPCs or a direct Holo Grid link. The host and client agreed on all 30 representative ports and revision 2. A second late join also passed stage 7. A bent A wire survived, both Value1 branches disappeared, and restoring the ports left them empty. These checks cover one representative transition per device. They do not cover every remote presentation, ownership transfer or host migration.
- The client mounted the existing subscribed S&Wire item for assets. FileSystem.Mounted resolved the RT prefab to Workshop item 3857630523, with neither new monitor asset mounted. A second launch specifying the isolated project also loaded that older item. The client logged a missing monitor.vmat_c. The host GPU results apply only to the current editor project. No installed item was changed or uploaded.

### Regression runs

The phase exit suites passed 34,293, 60,080 and 61,426 checks. The final regression used Linux s&box 26.12.18, swire_testing and a copy of the working project with Play stopped. The final runs SWireTest6440c55b7a68 and SWireTest8cc7e240d04a each passed 61,578 assertions, including Timer, Clock, Gate, Beacon Sensor, all 1,690 E2 signatures and 143 placement tools. [CheckModeSaves](../Tests/modeports.csx) saved and reloaded a bent wire on every row, checked the restored layout and receiver, removed the socket, saved and reloaded again, and restored the mode with no cable resurrection. These are in-memory GameObject round trips.

The following checks passed. The editor command ran from the copy. The last command checks a compiled staging directory against the source and the mounted secondary addon's files. It verified 90 scripts, both compiled screen shaders and materials, and 91 identical shared assets without any common script paths or type names. It does not test publication.

```sh
python3 Tools/build_devices.py --check
python3 Tools/check.py
git diff --check
python3 Tools/check.py --editor "$HOME/drives/ssd1/SteamLibrary/steamapps/common/sbox"
python3 Tools/check.py --workshop /tmp/swire-ports-run/Assets --against "$HOME/drives/ssd1/SteamLibrary/steamapps/workshop/content/590830/3856907985"
```

All 27 new [host Play fixtures](../Tests/Play) passed on the final gameplay code, including retests. The replay exposed two fixture assumptions. Plug now resets the peer's saved array preset. Plug and Socket wait at least 200 ms after releasing Eject for a 100 ms scan and subsequent signal delivery. Both observed Connected at 1 on retest. A render-thread exception recurred near teardown of the RT test camera. Keeping the probe and card owned by the Play scene until Stop gave three consecutive clean fixture runs including a black readback on camera loss.

### Outstanding checks

- All 30 [physical sessions](#physical-procedure) remain pending. No claim of human input, subjective listening or exhaustive visual comparison. Test a new Workshop build on both machines, including the RT shader and material, and check restart persistence with older saves.
- Timings, local port names, limits, controls and replacement effects differ as recorded by row. No head-to-head Garry’s Mod session, Internet latency test, dedicated server or host migration acceptance.
- Rapid editor restarts logged Steam lobby warnings outside the host fixtures. Treat those runs as local host checks only. Network results are from separate, confirmed client connections.
- One idle host logged a Breen null-member exception in Scene.RunEvent at 20:22:01 after stage 7. The trace named no component. The full repeat at 20:28–20:29 with two successive late joins had no such exception or failed assertion. The cause remains unknown.

## Common contract and checks

For gate rows the common paths are wire/stools/gates.lua, wire/tool_loader.lua, wire/wiregates.lua, entities/gmod_wire_gate.lua, entities/base_wire_entity.lua, wire/client/cl_wirelib.lua and wire/server/wirelib.lua. See [Clock](ClockPorts.md) for search, placement, copy, attachments, undo, overlays and duplication. Setup resets and evaluates with connected inputs, missing numbers default to zero, references to their type's empty value. A single unnamed result becomes Out. Compact gates discard unwired slots, retain wired zero and pad to their minimum. No gate-specific sounds, use actions, physics or effects unless listed. Local tools copy the settings and use fixed-step publishing, optional Wirelink and named choices. Retain the same signal through edits of the same name, direction and type.

For each following inventory check its ordered lists, values and mode changes, tool and inspector guidance, defaults, old source after removal and explicit reconnection. Exercise copy, invalid edits, bends and fan-out, saved and removed links, rapid changes, same-layout changes and undo as applicable. Results below distinguish actual evidence from targets.

## Physical procedure

For each row, use the actual keyboard and mouse to select every choice in Q while How it works stays open. Check the example and active tabs, place the prefab, wire its example with one bend, and scroll both HUD columns. Copy, update and repeat by inspector with help open. Inspect the result, retained bend and disappearing lines, switch back and operate old sources, rewire, undo and reload. Repeat as a second player including late join. Check movement, visuals and sound where applicable. All rows here await physical verification.

## Repeating the Play fixtures

Copy the project to a fresh temporary directory. Open that copy with the s&box editor on swire_testing. Run the plan's suite with Play stopped from the copy. Start Play, wait for the local host to join and run the following command from the source checkout, substituting the fixture stem and copy path.

```sh
python3 Tools/play_modes.py latch /tmp/swire-ports-run "$HOME/drives/ssd1/SteamLibrary/steamapps/common/sbox"
```

Read the PortPlay messages. After stopping Play, move the temporary Assets/portsfixture.csx outside the copy before the next run. Removing it early invalidates the frame callback. The fixture uses simulated input, Toolgun requests, live menu controls, cable and line counts. A zero failure count covers the assertions in that fixture only. It does not certify screen pixels, audibility, physical input or a remote client. Save checks here use scene serialization in memory where explicitly tested.

## 02 Latch

wire/gates/memory.lua. Standalone Memory tool, housing 38, empty caption, default Latch, no presets. Numeric Out throughout. Test Data moving 4 to 7 while Clk stays positive. Latch (latch) captures 4 on the rising edge, Transparent (dlatch) follows to 7. Both order Data, Clk. SR (srlatch) and RS (rslatch) order S, R. Set alone stores 1, reset alone 0, neither holds. Both high hold in SR and reset in RS except S positive with R below 1 sets RS. Toggle (toggle) orders Clk, OnValue, OffValue. Toggle While (togglewhile) appends While. Toggle on positive edge, force off and rearm when While is nonpositive. Default unwired levels locally 1 and 0, upstream both zero. Check all 36 edits, remove While with high Clk and verify no extra toggle. Preserve state between compatible toggle modes, start fresh across families, never generate a rising edge from retained Clk. Local input delivery captures sub-step pulses. Check rejected settings and serialization.

**Results** · SWireTestfa49625694ec passed 28881 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/latch.csx) ran with [the common harness](../Tests/Play/modes.csx.in). Before the fix Toggle retained While and its source subscription. The first editor run failed 235 assertions. All 36 pairs, rejected edit, in-memory reload and priority checks now pass. Host Play cycled both guides, kept a bent Clk and two receivers at 4 while While disappeared, held 4 on the edge example, followed to 7 on Transparent and finished undo with zero lines.

## 03 Function

wire/gates/{arithmetic,logic,trig,bitwise}.lua. 28 named gate-tree actions, default Identity. PI has no inputs and always returns π. All others take one number A (zero), return numeric Out, and have no state. Arithmetic covers Identity, Negate, Inverse (zero below absolute 0.0001), Sqrt of absolute, natural Log, Log10, Abs, Sign, Floor, Ceiling and Exp. Logic Not tests positive. Sin, Cos, Tan, Asin, Acos, Atan use radians or their six Degrees counterparts. ToDegrees and ToRadians convert units. BitNot complements a 32-bit integer. Local signals are floats. Check every example and guide, A → PI → A after changing the source, explicit rewire and two surviving receivers. Before the fix Pi retained one input and one source subscription.

**Results** · SWireTest883d4aa02026 passed 29382 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/function.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All 28 example calculations and live summaries passed. Play checked Sqrt 4 → 2, the PI constant with two live receivers, the disconnected old source, bent receiver, restored Identity with 7 and undo.

## 04 Multi Gate

wire/gates/{selection,arithmetic,logic}.lua. Add (default), Multiply, Average, Min, Max, And, Or, Xor, Nand, Nor and Xnor take numbers A through H and return numeric Out. Count only connected inputs including zero, pad to two. Logic counts positive inputs for all, any, odd and complements. Select prepends Choice, floors 1 through 8 to a fixed slot, returns zero outside or unwired. Test all examples with B at 2 and H at 3 and Select at 8. Keep wired zero and H when dropping Choice. The old Add retained the ninth input and source subscription. No state beyond local unwired script fallback Inputs (2).

**Results** · SWireTestaf6e9bcd8ea8 passed 29936 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/multi.csx) ran with [the common harness](../Tests/Play/modes.csx.in). 12 calculations and both guides passed. Play selected H at 8, dropped Choice, averaged a wired zero and 4 to get 2, restored Select unwired and reconnected 8.5 for H. The bent H and both receivers survived. Undo left zero lines.

## 05 Vector Measure

wire/gates/vector.lua. Length (vector_mag, default) uses A vector. Dot and the six comparisons Equal, NotEqual, Greater, Less, GreaterOrEqual, LessOrEqual use ordered vectors A,B. All return numeric Out, all missing vectors are zero. Match equality component by component and ordering by length. Local Distance, Degrees and Radians use A,B with zero angle for a zero direction. For (3,4,0) and (0,0,5) expect 5, 0, √50, 90°, π/2 and comparison bits 0,1,0,0,1,1. Before editing Length incorrectly listed A,B. Drop B, keep A, mutate the old source, restore Dot and rewire.

**Results** · SWireTest3a077c83a262 passed 30163 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/measure.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All 11 calculations and guides passed. Play observed Dot 3, Length 5, restored Dot 0 then 6 after rewiring. The bent A and two consumers stayed live. Undo cleared the lines. Exact comparison replaces the former local 0.001 tolerance.

## 06 Calendar

wire/gates/{time,selection}.lua. Server Time (default) samples elapsed game seconds on every timed step while Clk is nonzero (including negative), otherwise holds the last sample, initially zero. OS Time and OS Date have no inputs and read host seconds since midnight or year × 366 + one-based day of year. All three send numeric Out. Time/Date Decoder takes Time,Date and sends Hours,Minutes,Seconds,Year,Day in that order. Floor and use positive modulo 60 or 366, including the upstream day 366 rollover. Check 3723 and 741738 yield 1,2,3,2026,222. All numeric defaults zero. Verify two Out receivers survive time sources then drop, reverse with each decoder output wired. Before change Decoder had six outputs and retained the Out subscription. Use the existing host ReconcileInputs and ReconcileOutputs paths, including per-name revisions.

**Results** · SWireTesta2d77c3b7086 passed 30230 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/calendar.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All four modes, negative modulo and both endpoints passed. Play used negative Clk, preserved a bent Out through the OS sources, removed both receivers on Decoder, verified all five decoded values, reversed and rewired. Undo left zero lines.

## 07 Text Gate

wire/gates/string.lua, wire/wireshared.lua (Trim, CheckRegex). Literal (local default Wire) has no inputs. Identity, Upper, Lower, Trim and Reverse take A. Concat takes A–H and Select prepends Choice. Index takes A,Index and Substring takes A,Start,End inclusive. Repeat takes A,Num. Replace takes String,ToBeReplaced,Replacer for pattern substitution. FromNumber and FromCode take numeric A. These return upstream text Out as local String. Equal and NotEqual take A,B. Length, ToNumber and ToCode take A. Find takes A,B,StartIndex for plain one-based search. These return number Out. Inputs are text except positions, counts, choice and numeric conversions. Use zero/empty defaults, local Literal fallback for unwired A and Replacer, local 256-character bound and bounded Lua matcher. Local strings use .NET character units. Negative indices count from the end. Verify all examples, retyped A, two text sinks and numeric reverse, no stale references or cable resurrection. Before editing Length retained the text sink. Preserve old saved Index as Start, Num, Choice, A or StartIndex by mode, plus A/B as String/ToBeReplaced in Replace. Explode and memory actions are outside the 20 choices.

**Results** · SWireTestbc10317eaa9d passed 30626 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/text.csx) ran with [the common harness](../Tests/Play/modes.csx.in). 20 examples and both guides passed including capture substitution. Host Play dropped both text sinks on Length, kept the bent A, read 4 on two numeric consumers and rewired Upper to display WIRE. Undo cleared lines. The legacy Start mapping was checked directly. Older world files were not loaded.

## 08 Vector Gate

wire/gates/vector.lua. Missing vectors, angles and numbers default to zero. Identity (default), Negate, Normalize, Absolute, Round, LeftShift, RightShift, Derivative and the local NormalizeAngles, Forward, Right and Up take A vector. Integral adds local Clear and caps magnitude at 100000. Add takes vectors A–H. Subtract, Multiply, local Divide, Cross, Longer and Shorter take vectors A,B. Rotate takes A vector and B angle. Scale and DivideBy use numeric B. Clamp and ClampVectors take A then Min,Max numbers or vectors. Select is local A,B vectors then Scalar. Latch and Transparent take In,Clk with local Clear. RandomUnit takes nothing. Multiplexer takes Sel then A–H compacted by connection. SelectEight takes Choice then fixed A–H. These return upstream vector Out with local name Vector and existing local X,Y,Z,Magnitude readings. ToAngles and AnglesRadians take A, return Yaw,Pitch and local Angle. ToStringValue takes A, returns text String. Demultiplexer takes Sel,In and sends vectors A–H by fixed index. Timed random, derivative and integral use the host step. Test all lists, zero-input length, selector compaction, all eight paths, bounds and type changes on both ends. Before change Min was still wired as a number on ClampVectors. Migrate saved Scalar to B, Sel or Choice, A to In and B/C to Min/Max by mode.

**Results** · SWireTest156857c4106f passed 31895 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/vector.csx) ran with [the common harness](../Tests/Play/modes.csx.in). Editor tested all 35 layouts, compact H, both bound types and all 64 routed channel pairs. Play cycled 35 choices in Q and inspector, retained the bent A while dropping numeric bounds, measured vector bounds and Random Unit length 1, rewired Clamp and undid. The existing fixed-letter H test now selects SelectEight. Local Clear, component readings and vector operations remain.

## 09 Angle Gate

wire/gates/angle.lua. All numbers and angles start at zero. Add (default) angles A–H, Select prepends numeric Choice. Subtract, Multiply and Divide take angles A,B. Scale takes angle A and numeric B. Compose takes numeric Pitch,Yaw,Roll. ClampNumbers and ClampAngles take angle A then Min,Max of the named type. Negate, Normalize, Round, Identity, Delta, ShiftLeft and ShiftRight take angle A. All above return local Angle for typed Out. Equal and NotEqual take angles A,B and return numeric Out. Decompose, Directions and ToStringValue take angle A and respectively return numeric Pitch,Yaw,Roll, vectors Forward,Up,Right and text String. Check the three basis vectors at yaw 90, input vs output direction, timed Delta, literal text and switching bounds. Before editing Decompose kept an incoming Yaw and nine outputs. Local division guards near-zero axes. Map saved Scale Scalar to B and ClampAngles B,C to Min,Max.

**Results** · SWireTest2f39532e729d passed 32307 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/angle.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All 21 layouts passed. At yaw 90 the three typed receivers read +Y, +Z and +X. Play removed incoming axes, delivered yaw 90 to both receivers, retained bent A for Directions, and rewired Compose. The first run stopped on a timing stack trace. After correcting log detection the full fixture passed. The text-chain regression now uses ToStringValue explicitly.

## 10 Entity Gate

wire/gates/entity.lua. Map Ent/Entity to local entity A and Vec/Position to vector Point. A alone for Position (default), Velocity, LocalVelocity, AngularVelocity (vector variant), MassCenter → Vector, Angles → Angle, Directions → vectors Forward,Right,Up, Name → text Name, Mass, IsPlayer and IsValidEntity → number Out. A,Point for WorldToLocal and LocalToWorld → Vector and Bearing/Elevation → numeric degrees Out. Equal and NotEqual take entities A,B → Out. Select takes number Choice and entities A–H → Entity, invalid or fractional choice gives no entity. Missing target yields typed zero or empty text except identical nulls compare equal. Host fixed step queries, no force. Keep prop names alongside player names. Before change Name retained Vector. Check 18 modes, both typed consumers, marker deletion, indexed view cleanup, selection, transforms and reversal.

**Results** · SWireTest5b9a7ef2b40b passed 32613 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/entity.csx) ran with [the common harness](../Tests/Play/modes.csx.in). 18 layouts, target deletion, entity selection and two typed receivers passed. Play retained bent A, changed Position to Name, read the object name, rewired Vector and removed the marked target. Undo left only the independent vector-to-screen wire.

## 11 Button

wire/stools/button.lua, entities/gmod_wire_button.lua and common tool loader. Limit 20, clock01 model, preset and normal/small picker, empty description, levels 0/1. Both options off. Toggle adds Set (nonzero on) and local pulse Toggle. Entity output adds EntID then Entity (number, entity) after numeric Out. Local numeric Pressed follows state independently of levels. Use turns on once, release turns off unless toggled, another press switches off. Retain activator while latched, clear when off. Check 4 combinations, driven Set removal, identity fan-out, copy and press across edits. Before change default had 2 inputs and 4 outputs. Upstream Think checks Use or pod attack every 50 ms, animated model and pulsing hover halo, no custom sound. Local Use adapter refreshes every 50 ms with timeout, animated cap and world tip replace model sequences and halo. Housing 136. Preserve old wired identity outputs on load.

**Results** · SWireTest635ec441c1a6 passed 33061 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/button.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All 16 pairs, negative Set, identity fan-out and Pressed passed. In Play the player remained the activator after toggle release. Removing both options dropped Set and EntID, retained the bent Out and allowed fresh Set wiring.

## 12 Dynamic Button

wire/stools/dynamic_button.lua, entities/gmod_wire_dynamic_button.lua and wire/client/cl_modelplug.lua. Limit 20, ranger, normal/small preset models, empty description. Starts off red 0 and on green 1. Both options off. Out always, EntID and Entity (entity) with Output Entity. No Pressed. Toggle enables Set (nonzero on) and local pulse Toggle. Same Use, pod, timeout, identity and release expectations as 11. No sound. Local animated tint, world tip and named model picker (250 default) substitute for Source numbered face materials, outline and halo. Previously Set and identity were always present. Repeat the 16 edit pairs, disable Set under load, disconnect both IDs and typed reference, check actual cap tint through player use and release.

**Results** · SWireTestdd3b5108decd passed 33445 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/dynamic.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All configuration pairs passed. Play checked actual renderer tint on and off, player identity, two numeric consumers removed, bent Out preserved, and fresh Set.

## 13 Colorer

wire/stools/colorer.lua, entities/gmod_wire_colorer.lua, wire/server/wirelib.lua CanTool and SetColor. Siren, model picker, limit 20, preset, 2000 reach, default Out. Fire,R,G,B,A,RGB(vector) plus local Length before RGB. White opaque input, 0–255 clamping. Nonzero Fire change paints a permitted hit on local up. Output Colour replaces Out with R,G,B,A sampled each 100 ms, white on miss. Upstream never drives Out, retain S&Wire 1 on renderer hit and 0 on miss. Local authority excludes player/world painting, reach capped at 8192, wired RGB overrides separate channels, laser and port HUD instead of Source tip swatches. No sound. Previously published all five outputs and transparent black on miss. Check real tint, miss, both directions, high and zero colour cables, fan-out and console reading.

**Results** · SWireTestc6a63fd8a060 passed 33627 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/colorer.csx) ran with [the common harness](../Tests/Play/modes.csx.in). Retained R and G, changed tint with negative Fire, sampled a real target and white miss. Host Play counted the laser separately from the four cable lines, removed both Out consumers, read R and rewired Out after shortening the beam for an empty trace.

## 14 Speedometer

wire/stools/speedometer.lua, entities/gmod_wire_speedometer.lua. Limit 10, fixed speed model, no input, effects, sound or use. Both flags false. Out (speed), MPH, KPH at 0.75 inches per unit or X,Y,Z (right, forward, up from local −y,x,z). Independently append AngVel_P,AngVel_Y,AngVel_R (local y,z,x in degrees/s). Local typed Velocity and numeric Magnitude remain available for existing vector circuits. Velocity follows the chosen frame. Upstream Think 40 ms, local physics step and matching world tip. Duplicator z_only is LocalAxes. Before change all outputs coexisted. Check all four combinations in both directions, a rotated moving body, conversions, angular wire identity and detached speed consumers.

**Results** · SWireTest89af7621961d passed 34193 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/speed.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All 16 transitions and rotated-body checks passed with explicitly typed Velocity. A moving, rotating Play body delivered about 50 on Y and 57.3 on retained bent AngVel_Y. Rewired KPH after changing back.

## 15 Screen

wire/stools/screen.lua, entities/gmod_wire_screen.lua, wire/gpulib.lua and wire/wireshared.lua nicenumber. Monitor, limit 20, preset, flat, two numbers (Value A and Value B), big single font, centered, optional floor, abbreviated numbers or duration override. Editable network flags and legacy dupe setup. A then optional B, no outputs. No use or sound. Preserve local dedicated text prefab and existing formatting choices, one row default, label Screen and second B, floor off and local positive Hold last, 50 ms samples. Previously B could drive hidden state. Check both row choices while held, clear B and second reading, preserve A and Hold, negative rounding, edited labels and fresh rewire. Explicitly enable two rows for existing tests using B.

**Results** · SWireTestcb4ac4dcf689 passed 34293 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/screen.csx) ran with [the common harness](../Tests/Play/modes.csx.in). Single-row default, rounded negative and second label passed. Play retained bent A and positive Hold, cleared the hidden reading, ignored old B and displayed 17 on fresh B after release.

## 17 Relay

wire/stools/relay.lua, entities/gmod_wire_relay.lua. Before fix on a873c70 + Phase 1, shrinking 2×2 to 1×1 left both 2A and receiver B Wired=True. Preset relay, limit 20. Poles 1–8, throws 1–10, default 1×2 open, toggle keys 1–5 and off, No Key Switching false. Local creator/driver bindings, no forced numpad mapping. Numeric inputs in pole order 1A…nA, 1B…nB etc then Switch, outputs A through last pole. Absolute valid Switch selects a throw, fractions select no cell, above range ignored. Local key priority then wired Switch then Normal Position. Fixed step selection, numeric world tip, no sound. Test all 80 matrices, shrink each dimension and both, preserve moved 1B and Switch, disconnect both B consumers and keep A, re-expand, change source and rewire.

**Results** · SWireTest33d2ccac7612 passed 44537 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/relay.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All 80 layouts passed. Play removed 2A, retained moved 1B, Switch, A and bent 1A, removed both B consumers via inspector slider and required fresh 2A to route 9.

## 18 Radio

wire/stools/radio.lua and entities/gmod_wire_radio.lua. Both input and receiver 4 remained wired after shrinking to 1 in the pre-edit probe. Binder model, preset, limit 20. Channel 1 public, four lines, tool 1–20 and entity 1–32. Numbered inputs in order then Channel. Numbered outputs plus local Memory, address 0…count−1. Original missing-count A–D dupe path has no local counterpart. Changed values reach peers with no self echo. Joined subscribers share a 32-cell channel, retuning copies data within the same owner scope. Separate public and secure owners. Unregister on removal, last subscriber drops data. Local integer frequency, fixed-step delivery and world tip. No sound. Verify all counts, both ends of 4, Channel and Memory survival, paired data and boundaries, expansion, new transmissions only and scope changes.

**Results** · SWireTestfd8c2bd4a470 passed 49340 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/radio.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All 32 counts and memory bounds passed. Play exchanged 4 and 10 on line 4, removed input and output 4, neutralized the peer, kept line 1 and bent Channel, then exchanged 8 and 14 after rewiring. Undo left the independent peer wire.

## 19 Target Finder

wire/stools/target_finder.lua and entities/gmod_wire_target_finder.lua. Probe 2→1 left 2-HoldTarget and receiver 2 wired. Limit 20, preset finder, 1–1000 range, NPC only, 1 s scans, red paint on, one slot and alternate, up to 10 and 30. Each i-NextTarget,i-HoldTarget then Hold,Ignore(entity array), local Next,Ignore Entity(entity),Origin(vector). Each i (flag or beacon),i_Ent(entity), local i_Pos(vector), then local X,Y,Z,Magnitude,Count,Valid,Distance,Entity(entity),Position(vector). Select nearest distinct targets, preserve held, cycle spare, exclude ignored, clear invalid, unpaint removed. Local red outlines, sphere/box/cone, scan timing and S&Wire class, model, name, player color, Steam and ownership filters replace GMod classes, reload class sampling and CPPI buddy filtering. No sound. Check every count, kept 1, Hold and Ignore, retired next, hold, flag, position, entity and numbered beacon, highlight cleanup and fresh acquisition.

**Results** · SWireTestf4bda11c10c2 passed 51073 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/finder.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All 10 counts passed. Play used three locators with highlighting explicitly enabled, kept slot 1 and bent Hold, retired slot 2 including its numeric beacon provider, removed its outline entry and reacquired via fresh 2_Pos.

## 20 Interactive Panel

wire/stools/interactiveprop.lua and entities/gmod_wire_interactiveprop.lua. Pre-edit Button2 receiver stayed wired. Limit 20. Source uses model-specific receiver, keypad, numpad, tap, radio, vending, washer, phone, plotter and monitor layouts, single user, 100 ms prompt guard, checkbox with switch sound, −1…1 knob, held buttons. S&Wire adaptation is a configurable Use panel with independent 0–16 counts, per-button owner, 192-unit range and 600 ms timeout, 50 ms refresh, 0…1 sliders, optional direct face. No inputs. Local Out mirrors first knob or zero, then Switch1…N, Knob,Knob2…N, Button1…N, defaults 2/1/1. Keep names and slot indices stable when other rows disappear. Test 0–16, remove held button and nonzero knob and switch, restore at zero, verify rows and hit targets, bent surviving control and both guidance views.

**Results** · SWireTest6bf77c617abf passed 52895 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/panel.csx) ran with [the common harness](../Tests/Play/modes.csx.in). Counts 0–16 and independent removals passed. Play pressed Button2 while changing counts, confirmed immediate release, retained a bent knob at 0.7, reopened with three control rows and rewired Button2. Switch event triggered, audibility pending.

## 21 Ranger

wire/stools/ranger.lua and entities/gmod_wire_ranger.lua. Before edits Vel X stayed Wired=True after motion off. Laser picker, limit 10, 1500 range (65536 cap), visible beam, zero miss, include world, skip water, 40 ms normal or each physics step high resolution. X,Y,SelectValue,Length,Target(vector),Ignore(entity list), local Ignore Entity(entity),Direction(vector). Nonzero target overrides direction and skew. Independent outputs in order

- Distance on by default → Dist. Position → Pos(vector),Pos X/Y/Z. Velocity → Vel(vector),Vel X/Y/Z. Angle → Ang(angle),Ang Pitch/Yaw/Roll.
- Colour → Col RGB(vector),Col R/G/B/A. Value → Val,ValSize using one-based numeric outputs. Steam ID → SteamID(text), Unique ID → UniqueID, entity → EntID,Entity(entity). Normal → HitNormal(vector),HitNormal X/Y/Z.
- RangerData(trace) and local Hit always. Miss gives zero or configured length, zero vectors, white RGBA and no identity. Local SteamID64 and connection ID replace GMod IDs. No sound. Local OutputMotion and OutputIds now select velocity and entity respectively, with angle and player IDs separated. Recover old saved wires by name. Check all 1024 masks, single and combined guide pages, hit, miss, motion removal and multiple typed helpers, trace and input retention.

**Results** · SWireTest6d2194e61ba3 passed 54659 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/ranger.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All 1024 layouts and single-group guides passed. Fixed an invalid hit held until the next sample. Play removed Vel X, Col RGB and SteamID with three surviving lines including RangerData, exercised all ten switches, confirmed white miss and rewired.

## 22 Text Receiver

wire/stools/textreceiver.lua, entities/gmod_wire_textreceiver.lua, wire/wireshared.lua CheckRegex. Probe left Match 2 wired after removing line 2. Limit 10, range model, copy with secondary action. One Hello World rule, ignore case on, literal, up to 24 nonblank lines. Message(text),Player(entity),Clk, optional PatternError(text) then Match i with optional Matches i (local comma-separated capture text instead of Lua array), local Out length. Pattern-only outputs require Lua Patterns. Local Clear pulse, channel 0, optional prefix, public chat opt-in. Accept matching submissions, update sender and message, clock and match even when no rule succeeds. No audio. Local bounded pattern matcher and 256 character limit. Check 0–24, same-count edit, literal mode, bad pattern, Clear, two removed wires, retained first and explicit rewire.

**Results** · SWireTest30fd4751ea0a passed 59732 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/receiver.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All counts in both modes, same-count tool reset and error handling passed. Play captured 42, deleted both second-slot wires, retained bent Match 1, switched literal mode, cleared an invalid pattern and captured 7 after rewiring.

## 23 Value Bank

wire/stools/value.lua, entities/gmod_wire_value.lua and wire/wireshared.lua RegisterPlayerTable and ParseEscapes. Probe left numeric Value1 receiver wired after vector edit. Limit 20, preset, copy, model size. Original uses 1–20 numbered outputs, guessed or explicit number/string/angle/vector/2D/4D type, validation and reset, zero-based numeric ReadCell and legacy ValueN prefixes. This row preserves the S&Wire bank schema and E2 access. No inputs, Out mirrors A, four optional ValueN in order (number, vector, angle, text, blank hides, initial Value1=0), A–H numeric defaults 1–8 with comma labels, String(text Wire), Vector and Angle fixed. Explicit named types, 256-character strings, zero parse fallback, legacy string/vector/angle tags. No sound. Check every slot and type, multiple consumers, typed helpers, editable names, aliases, same-type updates, E2 OutputType and ReadOutput, loss on blank and rewire.

**Results** · SWireTestcdf8a443d9c7 passed 60080 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/bank.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All four slots, legacy atomic tool edit, unchanged aliases and E2 numeric and type reads passed. Play removed both Value1 consumers, kept bent A, read vector length 5 and rewired to 12 after retyping.

## 25 Vector Thruster

`wire/stools/vthruster.lua`, `entities/gmod_wire_vectorthruster.lua`, `wire/client/thrusterlib.lua`, WireLib Weld, SoundExists and clampForce. Limit 10, speed model, freeze then rotate (Shift snaps 45°), click to weld, holster abort, copy/setup and undo. Default local, 1500 force, 0 minimum, 10000 maximum, bidirectional, fire above and same below water, both enabled, no loop. Inputs Mul, X, Y, Z, Vector (vector) or Mul, Pitch, Yaw. No outputs. Zero defaults. The motion controller negates exhaust (cos P cos Y, sin P, cos P sin Y) in degrees or supplied components. Rotate locally, leave world fixed or restore world Z after rotation. Length can replace Mul after transformation. Otherwise use signed multiplier above max(0.01, minimum), forbid negative if one-way, cap and multiply by 50. Source applies at top mass axis, skips held and excluded water states, shows mode and force, directs effects along exhaust and stops sound on removal.

Test all 12 combinations, signed scaling, explicit zero angle vs absent control, new direction after retirement, retained bent Mul in Play, active particles and cleanup. The [thruster update](Thruster.md) moves the force point to the upper face, pauses held bodies and adds water overrides. It keeps the symmetric limit. Entity targets a body in both modes. Keep Direction as a second vector source with Vector first, then Direction then XYZ. Old angle wires select angles on bind. Deliberately wait for a fresh angle command to avoid residual force.

**Results** · SWireTestc6eda9ca20e1 passed 60463 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/thruster.csx) ran with [the common harness](../Tests/Play/modes.csx.in). Twelve combinations, computed exhaust and positive force, explicit wired zero, pitch/yaw axes, copy and both changes passed. Play retained bent Mul, stopped particles on edit, restarted on zero Yaw, removed Yaw via inspector, rewired Z and undid. The fixture explicitly sets 1500 after observing a stored 8000 preference. The final replay enabled motion with gravity off. Z velocity reached −1000. After changing modes and zeroing velocity the body stayed at rest with Mul still wired. Listening and old world-file migration remain unverified.

## 26 Plug

Read `wire/stools/plug.lua`, `entities/gmod_wire_plug.lua` and `entities/gmod_wire_socket.lua` together, including `wire/sh_modelplug.lua` pairs. Shared preset tool left creates/updates socket, right loose plug, reload rotates 45°, holder and matching model, limit 20 each. Both default to A–H numbers, zero. Array selects In and Out (array, empty) instead. Send on change and resend on attachment. Lettered pairs preserve letters, numbers to array write A–H at 1–8, array to letters updates only present numeric entries, two arrays copy the full table. Both clear outputs and private high-speed memory on weld loss. Source overlay reports type and peer, optional outline, attachment click. Duplicator restores setup.

Test Plug independently now with default socket, then both array and reverse mixed pair in row 27. Check attached edits, end-to-end data, sparse and empty inputs, duplicate receivers, Eject, Connected, reconnect, removal and copy. Keep separate S&Wire tools, model picker, same-owner channel, Join Distance 5, fixed-step sampling, plug seating, Eject and Connected first, read-only remote A–H Wirelink cells 0–7 in place of separate writable memory. No change to Data Plug, Data Socket or radio modes. Old In/Out cables request array mode when binding. Old simultaneous letters plus array cannot fit one layout, so array wins. The S&Wire numeric array uses one-based indexes, fills interior gaps with zero, and stores up to 4096 entries.

**Results** · SWireTest2be2b1ed0c5f passed 60568 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/plug.csx) ran with [the common harness](../Tests/Play/modes.csx.in). Line values, attached change, mixed transfer, empty and eighth entry, two array receivers, release, copy, Play ejection, reattachment, inspector switch back, bend, rewire and undo passed. One unaffected socket H cable remains. Cross-instance calls needed public visibility in Breen, fixed and retested.

## 27 Socket

Same complete sources and transfer contract as [Plug](#26-plug). Socket defaults to 5000 weld force and 5 range (1–100), finds the closest eligible released plug with mutual proximity, owner permission and matching model. Source checks after 5 s then every 50 ms, 1 s while joined, 2 s cooldown after weld loss. Align to per-model seat, reuse/create weld, click, resend both directions, publish Linked. Duplication resolves peer and restores weld after 0.5 s. Client draws helper when held. S&Wire retains the 100 ms nearest-channel search, model-size seat, optional breakable joint, leave-range latch when pulled free, wired ejection, no separate helper, and a local switch sound on seating. Pairing is recreated by proximity on reload.

Retest both ends for all four independent modes, numeric A–H order, sparse, empty, zero and long arrays, typed E2 snapshots, retained joint through edits, ejection and removal. Check Data Plug, Data Socket and Two-way Radio via CheckStorage and E2. Verify live Socket guide, default, copy, both new and restored pins, and peer behavior on Undo.

**Results** · SWireTest73ac15344a34 passed 60814 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/socket.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All four modes, joint identity, typed E2 snapshot, channel 110 and removal passed. Play covered four combinations, ejection, rejoin, undo clearing the peer and an additional Plug replay. The remaining line belongs to the peer. Data devices and Two-way Radio passed their editor regressions. Audibility and legacy combined saves unverified.

## 28 Light

`wire/stools/light.lua`, `entities/gmod_wire_light.lua`. Limit 8, siren, weld by default or frozen or rope (64, 4–1024). Initial black, start off. Directional (90° projected), radiant, glow switches off, brightness 2, size 256, sprite 128. No outputs. On nonzero, Red Green Blue 0–255, optional GlowBrightness 0–10 and GlowSize 0–1024 before RGB vector, SpriteSize 0–256. Source network colours, colour tip, occlusion-tested sprite (extra dots on tubular model), glow dynamic light only while on with positive size, directional and radiant follow on and colour. No sound. Setup/duplicate and removal manage child lights.

Check both layouts, copy, wired zero and clamps, On, RGB priority and continuing cable, remove both driven controls, drive again, real point, spot and billboard renderer state and Lamp regression. Use S&Wire mounting, additive flare, local brightness and distance fallbacks, pulse controls and frame-updated lights. Keep existing saved point lights radiant by default on the device, explicitly disable radiant for new Light tool placements. Lamp must keep its settings, texture, cone and original inputs.

**Results** · SWireTest370feedc459b passed 60941 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/light.csx) ran with [the common harness](../Tests/Play/modes.csx.in). Clamps, zero radius, copy, beam, spotlight and lamp regressions passed. Play checked flare texture, red point radius 128 and brightness 4, retained blue RGB bend, disabled glow, restoration of saved 3/1024 tool settings and rewiring. The original fixture assumed factory defaults despite stored preferences. The final 64×64 host readback at (32,32) changed from (1,0.53,0.56) to (0.50,0.53,1) as RGB switched from red to blue. Human visual review remains open.

## 29 Holo Emitter

The [Holo Emitter rework](HoloEmitter.md) supersedes the point defaults, retention, rendering and tool behavior recorded below.

`wire/stools/{holoemitter,hologrid}.lua`, `entities/gmod_wire_{holoemitter,hologrid}.lua`. Range model, limit 10. Place, right-click emitter then object, self/world unlinks, reload cancels. Duplicate saves link. Holo Grid (limit 20) toggles on Use, UseGPS nonzero selects world, otherwise Reference entity or grid. Valid grid removes Local even for GPS. Losing grid or linking another entity restores it. Source order Pos vector, X Y Z (changes append), Local (off), Color vector (white), FadeTime 1, LineBeam and GroundBeam off, Size 1, Clear, Active on. Memory numeric compatibility output. Cells 0 draw, 1–3 coordinates, 4 local, 5–7 colour, 8–11 style, 12 clear, 13 active. Server batches at 0.3 s. Client projects relative points on draw, draws sprites, consecutive/ground beams, fade, optional keep-latest, max 5 s. No audio.

Check direct and wired Grid, replacement, deletion, ordinary entity, GPS, reference, reload, common cables, actual coordinates, stale Local removal and no recursive edits. Local tool uses Reload to clear, direct link takes priority, typed Grid and Draw inputs, Out active and Memory count plus optional Wirelink. Retain S&Wire defaults (unwired XYZ local, Pos world, teal, size 2, no fade, max 600), continuous or Keep Points (150, rate limited), emissive dots and synced snapshots. Test both help contexts separately since Q previews a new unlinked emitter.

**Results** · SWireTeste7143455e683 passed 61041 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/holo.csx) ran with [the common harness](../Tests/Play/modes.csx.in). Direct and wired changes, GPS and Reference, replacement, deletion, Wirelink and serialized wired pair passed. Play used real LinkRequest, cleared the direct link to fall back to Grid, checked point coordinates and live help before and after deletion and wired Local zero. Retained drawing appearance awaits visual review.

## 30 RT Screen

`wire/stools/{rt_screen,rt_camera}.lua`, `entities/gmod_wire_{rt_screen,rt_camera}.lua`, `wire/wiremonitors.lua` and all eleven root `materials/improvedrt_screen/monitor_*.vmt` blobs via git show at the pinned revision. Big monitor, limit 20, left place/update and duplicate material. Active nonzero, Camera (entity restricted to RT Camera), Scroll X/Y zero, Scale X/Y one, then declared parameters. No outputs or audio. Server provides visibility, client observes active cameras in range (512), shares render targets, sets UVs from scroll plus scale and aspect, draws black on signal loss, releases unobserved feeds. RT Camera FOV 80, client resolution/filter/HDR/frame skip settings. S&Wire retains Start Active on, 4096 range, Video type and direct links, square glass, camera-specific rate/resolution, FOV and HDR, 1 s idle release. Old devices start at Normal.

| Material suffix | Behavior to test | Additional ordered inputs |
|---|---|---|
| normal | Unmodified feed | none |
| ep1_projector | Desaturation 0.08, multiply second sample, horizontal sine/noise jitter | Param NoiseScale number 8 |
| ep1_projector_noisy | Desaturation, noise overlay and jitter | none |
| flicker1, flicker2 | Animated 128 and 256 flicker at 24 Hz | none |
| hl2_combinedisplay1 | Scrolling modulated scanlines, sinusoidal tint | Param Color1 vector (0.99,0.99,0.99), Param Color2 vector (1,1,1), Param ColorPeriod number 0.1 s |
| hl2_combinedisplay2 | Scrolling interface mask | none |
| hl2_combineholo | Slow additive scanlines, sinusoidal tint | Same three colour inputs in that order |
| noisy1 | Desaturated blue security noise | none |
| noisy2 | Interlaced TV noise | none |
| scanlines | Scrolling scanlines and flicker | none |

Test all eleven named presets and guides, selection and copy, all six live common cables including bent camera, both tints retaining three cables, projector clearing three then returning to Normal, no resurrection, default restoration and a GPU image comparison. Recreate Source texture proxies procedurally in s&box. Compare rendered results, without assuming pixel identity to GMod.

**Results** · SWireTesta6be5756953b passed 61426 editor checks. Generator, static checks and git diff --check passed. [Host Play fixture](../Tests/Play/monitor.csx) ran with [the common harness](../Tests/Play/modes.csx.in). All layouts, copy and defaults passed. Isolated editor indexed the new material after restart. Real camera in Play, 64×64 GPU readback at (32,43) clear of the bent cyan cable. Display (0.59,0,0), Hologram (0.53,0,0), Projector (0.39,0.41,0.42), Normal (0.53,0.56,0.59). Read back all eleven effects. Verified 9 → 6 → 7 → 6 cables, bend and crop, return to defaults, rewire and undo. Noise and masks approximate Source assets. The final fixture also measured black after switching off the camera. See [client asset limitation](#network-play).
