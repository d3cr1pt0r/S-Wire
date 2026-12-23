# S&Wire guide

S&Wire is a work-in-progress port of [Wiremod](https://github.com/wiremod/wire) for the s&box **Sandbox** game. Open [s_wire.sbproj](../s_wire.sbproj) in the s&box editor. The existing project already targets `facepunch.sandbox` and starts in `scenes/swire_testing.scene`.

**Using Wiremod Port too?** S&Wire can share a project with Wiremod Port (Workshop item 3856907985). Their tools and wiring systems remain separate. Earlier S&Wire builds can still prevent both addons from loading. If the console reports an inaccessible interface on `SWDevice`, disable the older S&Wire copy and restart Sandbox. Use one copy of S&Wire at a time.

See the [component comparison](ComponentParity.md) for verified behavior, known gaps and the current socket names. The latest changes use the new names directly. Reconnect any existing wires that used earlier names.

The 111 spawn entries include 110 addon prefabs and one Sandbox wheel. Use the separate **Wiring Tool** to connect them and **Wire Pointer** to send a world position to a receiver. No Pips setup is needed.

The [coverage inventory](Coverage.md) lists the available behavior and limitations for all 106 upstream tool files and 18 gate families. This is a partial port. See the [Expression 2 guide](Expression2.md) for the in-game editor, C# subset and differences from Wiremod. CPU, GPU, SPU and FPGA are deferred. Explosives and weapons deal gameplay damage. Spark Light is cosmetic. Garry’s Mod dupes and Lua extensions cannot be loaded.

Hosts can open **Q → Utilities → S&Wire** to set [server limits](ServerLimits.md). Expression 2 starts at 16,384 weighted operations per chip step. The host can also configure E2 extensions, screens, devices, gate categories and per-player counts.

## First circuit

Press **Play** in the s&box editor. Hold **Q** and open **S&Wire** beside Tools. Open **Tools** for the Wiring Tool, Debugging Tool, Wirelink and Pointer. Select a device and expand **How it works**. Release Q to aim in the world.

Start with **Setup** for a circuit to try. **Inputs** and **Outputs** use the names you see while wiring. A pulse means sending 1 and then returning to 0. For devices with special registers, open **Memory** to find addresses and commands. Digital Screen, Console Screen and Character LCD include short programs you can copy directly into an E2 chip. Connect the chip’s **Screen** input to the display’s **Memory** output.

1. Choose **Input, Output → Constant Value**. Set **Value (A and Out)** to `2`, aim at a surface and left-click. Change **Value** to `3` in the same tool and place another chip beside it.
2. Open **Chips, Gates → Gate**, choose **Arithmetic → Add** and place a gate. Choose **Visuals / Screens → Screen** and place a screen.
3. Choose **S&Wire → Tools → Wiring Tool**. **Click the receiving input first.** Aim at the gate. The **Inputs** list appears to the left of the crosshair before you click. Use the mouse wheel or right-click to highlight `A`. Left-click the gate, then left-click the `2` chip. Choose `Out` and click again to connect it.
4. Select `B` on the gate, then connect `Out` from the `3` chip. Select `A` on the screen, then click the gate. The screen should read `5`.
5. Switch back to **Wire Gate**. Choose **Arithmetic → Multiply** and left-click the existing gate. The wires stay connected and the screen should read `6`.

### Tool controls

Aim at a receiving chip to see its inputs. The green row is the current selection. Connected inputs appear in red with **Wired** beside them. Highlight one to blink its cable twice per second. Cycle to another input or look away to stop tracing it. An output-only chip such as Value shows **Select an input first**.

![Wiring Tool with the Screen input list visible before clicking](wire-inputs.png)

After you choose an input, the left panel keeps that selection visible. Aim at a source to see its outputs on the right. If the input is already wired to that source, its current output is highlighted in teal and labeled **Connected**. Click a multi-output source to lock the list with that output selected. Cycle to another output and click again to replace the wire, or press **R** to cancel. The original output stays marked while you browse. Incompatible links are dimmed. A source with one compatible output and no other outputs connects on the first click.

![Wiring Tool showing the selected destination and the GPS output choices](wire-outputs.png)

If neither panel appears, release Q, check that **Wiring Tool** is active and enable **Tool Info** in Sandbox’s interface settings. After an editor hotload that added tool modes, stop Play and start again. Reopen the project if Sandbox still has an older list of tools.

[Wheel](#wheel-motor-servo-and-turret) uses Sandbox’s wheel placement controls. **Motor**, **Servo** and [Hydraulic](#hydraulic) use three clicks. **R** cancels a placement in progress or removes an existing constraint. **Spawn angle** rotates the controller.

| With a placement tool | Action |
| --- | --- |
| Left-click | Place or update a device. With **Weld** on, devices weld to props. On floors and walls, **Allow Weld to World** creates a removable weld when on and freezes the device when off. Turn off **Weld** to place loose devices everywhere. Plugs and Optical Disks start loose unless a saved Weld preference overrides the default. |
| Right-click | Copy settings. With Optical Head, hold on a surface to preview a Disk Lock and release to place it. On tools that support direct linking, select a device and then its target. **Shift + right-click** copies settings on those tools. |
| R | Rotate the next placement by 45 degrees. While linking, cancel selection. Aim at a linkable controller outside selection mode to clear links. |
| Shift + R | Apply the selected model to a matching device without changing its settings or wiring. Optical Disk size applies only to new placements. |
| Shift + left-click | Place another chip even when aiming at a matching chip. |

| With the Wiring Tool | Action |
| --- | --- |
| Shift + F | Switch between the Wiring Tool and Debugging Tool. |
| Wheel or right-click | Cycle the receiving inputs. After choosing a source with several outputs, cycle its outputs. The tool shows the current port. |
| Left-click | Pick the input, then pick the source. When there are several outputs, left-click again to confirm the selected output. |
| Right-click while routing | Add a bend on the aimed surface, up to eight per cable. The bend moves with that object. Middle-click removes the last bend. |
| R | Cancel a pending wire. With no pending wire, disconnect the selected input. Alt + R disconnects all inputs on the aimed device. |
| Shift + left-click | Pick several inputs, up to 16. Release Shift to choose their source. |
| Alt + left-click | Select all inputs up to the limit. On the source, connect matching names or a single compatible output automatically. |

Open **How it works** in Q to preview the current settings or in the inspector to see the placed device. Changing a mode keeps wires whose direction, internal name and type still match, including their bends. Removing or retyping an output disconnects every receiver. Switching back brings back the socket empty. See the [mode inventory](ModePortEvidence.md) for individual layouts.

**Allow Weld to World** has no effect on props. A device placed with **Weld** on moves with the prop. Other objects can pass through the device, but you can still target it with tools. Removing the prop also removes devices still welded to it.

To keep a device, remove its weld first. Equip the Sandbox **Weld** tool, aim at the device and press **R**. Aiming at a prop removes all its welds. Detached devices regain solid collisions and keep their wires. Use the physics gun to release a frozen device.

Each input takes one source. Choosing a new compatible source replaces the previous connection. One output can feed many inputs. The Wiring Tool settings control cable color and width. Turn off **Scroll to cycle ports** to leave the wheel available to other tools. You can also disable **Shift + F switches tools** in the Wiring Tool and Debugging Tool settings. Cables and their loose ends are drawn in the world. S&Wire supplies its own ports and signal delivery. Older Pips connections need to be rewired. Sandbox’s own tools and built-in devices retain their native features.

### Models and inspection

Select **Models** for presets specific to a tool or **Gun** for the Turret. **Devices** contains 37 equipment models. Other tabs offer circuit boards, packages and button sets. Select a tile to preview that model. The Lever has two valve handles. Keypads, tablets and screens have purpose-built surfaces.

For direct links, keep the matching placement tool selected. Right-click a marker, controller, screen or other linkable device, then right-click the desired prop, chair, vehicle or camera. For a list, repeat the target click for each item. Selecting the same item again removes it. With **Clutch**, select the controller, then two props for each pair. With no first prop pending, press **R** on a prop to remove its pairs. **Wire Pointer** links directly by right-clicking a Pointer Receiver. **R** unlinks it. To resume channel operation, change the pointer channel.

Select one device in the context menu, open the **S&Wire** tab and expand **How it works**. Turn off **Show laser** to hide an aiming beam. Ray tools stop the beam at the hit point. A linked constraint uses its marker instead of tracing.

Open **Q → S&Wire → Input, Output → Button**. Select a thumbnail above the button settings. The tabs group normal, small and classic buttons and switches. Scroll inside the grid to see more. Hover for names. The M, N and S badges mark Mini, Nano and Small variants. **Input, Output → Dynamic Button**, chips and gates use the same inline grid.

Choose **Flat panel**, **Framed monitor**, **PCB** or **PCB2** under **Models** on Console Screen, Digital Screen and Graphics Tablet. Console and Digital size the opening to your grid. The tablet keeps its selected outside dimensions. Screen, Text Screen, Graphics Screen, Oscilloscope, Character LCD, RT Screen and Interactive Panel also offer individual sizes in each family. Character LCD adds **Modules** and **Controls**. Press Use on a control model to operate its buttons or knobs. Disabling Interactive keeps the ports. A housing change removes wires to missing controls and keeps matching connections.

Release Q to preview the selected model at its actual size. To change only the model on an existing device, aim at it with the matching placement tool and press **Shift + R**. This preserves wire connections, settings and running programs.

![Editor render of S&Wire gates, processors, passive components and buttons](wire-models.png)

The picker includes **120 buttons and switches**, **6 dynamic buttons** and **71 chips and gates**, including 18 Expression 2 variants. The thumbnails show the converted Wiremod models. Some models are small. The thumbnails are normalized for visibility and the placement preview shows the actual size. Use **Toggle** for a latching switch. Leave it off for a momentary button. Button sends binary `Pressed` and configurable `Out`. Dynamic Button also has on and off colors. Leave the label blank to show only the original artwork. A custom label draws over the face.

Aim at a component within 256 units with any tool or weapon to see its [world tip](WorldTips.md). It shows the label or component name, entity number, owner and any live readout. For example, a Button shows its off, on and current values. Its outline pulses red while it is on. Open **Q → Utilities → S&Wire → World Tips** to switch information and outlines on or off independently.

Choose **S&Wire → Tools → Debugging Tool** or press **Shift + F** with the Wiring Tool. Aim at a chip to see its inputs on the left and outputs on the right. A dash means no wire supplies the input. Reference ports can show a linked object name. A short pulse can fall between HUD samples.

- **Left-click** pins a numbered card in the upper right. Each card separates inputs from outputs. Up to eight watches stay visible when you switch back to wiring.
- **Right-click** removes the aimed device from the watch list. **R** clears all watches.
- **Show detection zones** shows your own Trigger zones while aiming or watching them. Turn it off to keep just the port readouts.
- **Show ports while aiming** starts on. Turn it off for pinned values only.
- **One port per line in watches** starts on. Turn it off for compact rows. An ellipsis means the list was shortened to fit.

## Devices

In **Q → S&Wire**, click a category to open or close it. For example, open **Visuals → Screens** and choose **Digital Screen**. Clicking a folder keeps your current tool equipped. The checkmark shows the active tool. Use **Expand all** to browse the full list and **Collapse all** to return to the top level.

Use the search icon above the tree to find a component or category. Matching branches open automatically. Clear the search to restore your open folders. If you picked a new tool, its branch opens too.

The tree follows [Wiremod’s menu](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/client/customspawnmenu.lua). Camera Controller, Keyboard and Weight each appear in two groups. Both entries open the same tool. S&Wire extensions use their closest functional group. The **Entities** tab also retains prefab entries for direct spawning.

| Category | Devices |
| --- | --- |
| Chips, Gates | Expression 2, Gate |
| Visuals | Camera Controller, Colorer, FX Emitter, GPULib Switcher, Materializer, Painter, RT Camera, RT Screen, Trail |
| Visuals/Holographic | Holo Emitter, Holo Grid |
| Visuals/Indicators | HUD Indicator, Indicator, RGB Pixel, Seven Segment |
| Visuals/Lights | Lamp, Light |
| Visuals/Screens | Character LCD, Console Screen, Digital Screen, EGP Emitter, EGP HUD, Graphics Screen, Multi-segment LCD, Oscilloscope, Screen, Text Screen |
| Detection | Advanced Marker, Damage Detector, Entity Marker, GPS, Gyroscope, Pointer Receiver, Ranger, Speedometer, Trigger, Water Sensor, Weight |
| Detection/Beacon | Beacon Sensor, Locator, Target Finder, Waypoint |
| Input, Output | Button, Constant Value, Dynamic Button, Friends List, Interactive Panel, Keypad, Lever |
| Input, Output/Data Transfer | Plug, Radio, Relay, Signal Bridge, Socket, Two-way Radio |
| Input, Output/Keyboard Interaction | Advanced Input, Dual Input, Key Input, Keyboard, Numpad, Numpad Output, Text Entry, Text Receiver |
| Input, Output/Mouse Interaction | Graphics Tablet |
| Vehicle Control | Camera Controller, Exit Point, Eye Pod, Keyboard, Pod Controller, Vehicle Controller |
| Physics | Balloon Deployer, Clutch, Detonator, Explosive, Gimbal, Igniter, Prop Spawner, Simple Explosive, Spark Light, Teleporter, Weight |
| Physics/Constraints | Constraint Latch, Fastener, Freezer, Grabber, Hydraulic |
| Physics/Force | Buoyancy, Forcer, Hoverball, Motor, Servo, Thruster, Vector Thruster, Wheel |
| Other | Turret, User |
| Other/Sound | Sound Emitter |
| Memory | Data Store, Data Transferer, Dupe Drive, Optical Disk, Optical Disk Lock, Optical Head, Satellite Dish |
| Advanced | Address Bus, Data Plug, Data Port, Data Rate, Data Socket, Extended Bus, Flash Drive, ROM |

For a mounted wheel with suspension and Wiremod controls, use **S&Wire → Physics / Force → Wheel**. The Entities entry spawns a loose Basic wheel. You can also apply the Wire Wheel tool to a mounted Sandbox wheel.

[Garry’s Mod Wiremod](https://github.com/wiremod/wire) defines the original tool behavior. The s&box Workshop port is a secondary reference. See the [Workshop comparison and implementation notes](WorkshopParityAudit.md) and the [Workshop component guide](WorkshopComponentReview.md) for Signal Bridge, Wirelink, player views, LCD registers, ordnance and the new gates.

### Wiring recipes

Open **Chips, Gates → Gate**. The picker has 229 operations in 17 categories. Click a category to expand or collapse it, then select an operation. The checkmark shows the equipped gate. Click its name at the top to find it in the tree.

| Former component | Where to find it |
| --- | --- |
| Clock, Delay, Timer | Gate → Time. Choose a wave such as Square Pulse, or choose Delay or Timer. |
| Counter, Latch, RAM | Gate → Memory. Choose Up/Down Counter, a latch type or a RAM size. |
| Vector | Gate → Vector → Compose |
| Read Port, Write Port | Gate → Highspeed → Highspeed Read or Highspeed Write |
| Entity Probe | Gate → Entity → Entity Probe for all readings together, or pick an individual reading. |
| Server Info | Gate → Server → Server Info for all readings together, or pick Hostname, Num Players, Max Players or Uptime. |
| Switch | Input, Output → Button with Toggle enabled |
| Value, Value Bank | Input, Output → Constant Value |

Existing chips keep their saved settings and wires. Use the inspector to edit a saved Switch or Value. See the [migration checks](GateConsolidation.md) for details.

Type a gate or category name into **Search gates**. Matching branches open automatically. Clear the search to restore your open categories. To change a placed gate, choose another operation on the same device. Switching to a smaller input set disconnects any missing sockets. When you return to eight inputs, reconnect those wires.

<img src="gate-tree.png" width="360" alt="Wire Gate tree with Logic expanded and XOR selected">

- **Button options.** On Button and Dynamic Button, enable **Toggle** to wire `Set`. A nonzero value turns the button on. To reproduce the old Switch, use Button, enable **Positive Set only** and choose **Start on** if needed. Enable **Output Entity** to get `EntID` and `Entity` for the activator.
- **Buttons and pulses.** Click Counter’s `Increment` and then Button’s `Pressed`. Click Seven Segment’s `Digit` and then Counter’s `Out`. Holding the button counts once. Select `Reset` and click another button. Key Input and Advanced Input accept creator or driver bindings.
- **Signals over time.** Choose **Gate → Time → Sine**. Set **Min** to `-1`, **Max** to `1` and **Seconds** to `1`. Select Oscilloscope’s `Y` and then Clock’s `Out`. Enable **Sweep**, or turn it off and wire both axes for an XY plot. A positive `Hold` pauses acquisition.
- **Combining inputs.** Add, Multiply, Average, Min, Max and multi-input logic gates use the connected sockets from A through H. One connected value is paired with zero. With `10` on C and `20` on H, Average gives `15`. Connecting `0` to A changes the result to `10`. Disconnecting A restores `15`.
- **Changing a Gate.** Updating Add to Divide keeps A, B and Out and disconnects C through H. Switching back requires rewiring the removed inputs. Percent uses `Value` and `Max`. Wire 3 and 4 respectively to get 75. Older Percent gates need their A and B wires replaced. [See the operation list.](GatePorts.md)
- **Clock waves.** Choose a wave in **Gate → Time** before wiring. **Square Pulse** takes `PulseTime` and `GapTime`. **Saw Pulse** adds `SlopeRaiseTime` and `SlopeDescendTime`. Once you wire any stage, unwired stages last zero seconds. **Pulser** takes `TickTime`. Only **Triangle** and **Sine** take `Period`. With no timing wires, use **Seconds per cycle** and, for Square, **Square duty**. Changing Wave restarts the cycle and disconnects inputs that disappear. [Switching back requires rewiring those inputs.](ClockPorts.md)
- **Latch.** With `Data` at 4, raise `Clk` and then change `Data` to 7. Latch keeps 4, while D-Latch follows to 7. Toggle While needs positive `While` to toggle.
- **Screen.** Enable **Two Rows** to add `B`. Switching back clears the second reading, even while `Hold` is high.
- **Clocked circuits.** With no wire on Counter’s `Clk`, each rising edge of `Increment` or `Decrement` counts once. Wire `Clk` to control when to count. Clock’s `Run` overrides Free Running. Delay accepts a zero-length delay and gives a single high tick for zero hold.
- **Selection.** In Gate → Multi-input choose **Select**. Choice `1` selects A, `2` selects B and so on up to H. Router sends `Data` to the corresponding output according to `Path`. Use a separate input on a gate for each source you want to combine.
- **Position.** Select Beacon Sensor’s `Target`, then GPS’s `Vector`. Select Screen’s `A`, then the sensor’s `Magnitude`. Enable **Relative XYZ** for separate numeric offsets. Vector Gate also accepts vector sockets, including the Gyroscope's pitch, yaw and roll in degrees. Ranger traces up from its face by default. Connect its `RangerData` to Entity Probe or Entity Marker. Enable motion, colour or ID outputs in the Ranger settings when needed. A GPS stores points on `Store/Save Pos`. Pulse `Next` to cycle or `Remove Save Position` to delete the selected point.
- **Wireless.** Match **Channel** and **Secure**. Radio starts on public channel 1 with four numbered signals. Connect an input on one radio to send to the matching output on the others. Increase **Signals** for up to 32 lines. Memory address 0 corresponds to signal 1. Each channel retains its last values until its final radio leaves. Switching channels copies those values into the destination within the same access group. Enable **Secure** on both ends to limit sharing to the same owner.
- **Constant Value.** Use **Value (A and Out)** for one number. For additional outputs, pick a numbered tab and set each slot’s type and value. The five tabs cover 20 slots. For a light’s `RGB`, select **Vector** and enter `255,128,0`. For a Text Screen, select **Text** and enter `ready`. **Angle** takes pitch, yaw and roll in degrees. Leave unused values blank. The A through H outputs remain available.
- **Text.** In Gate → Text choose **Literal** and change its text. Select Text Screen’s `Source`, then Text Gate’s `String`. Numeric modes such as Length use `Out` instead. Changing result type disconnects the old receivers. Text operations are capped at 256 characters and Text Screen shows up to 128.
- On Character LCD, set `CharAddress` to 0, send 65 to `Char` and pulse `Clk` to display A. Each new `Char` writes at the cursor and advances it. A nonzero change to `Clk` also copies the last code to `CharAddress`. For a whole message write consecutive cells through `Memory` and finish with `Screen[1023] = 1;` to redraw. The placement grid starts at 16 × 2 and goes up to 56 × 16. Choose **Create flat to surface** for a wall. Save a named preset to reuse the model, dimensions, colors and control settings.
- In **Visuals / Screens → Digital Screen**, set **Pixel width** and **Pixel height** from 1 to 512 each. The default is 32 × 16. **Aspect ratio → Match resolution** keeps pixels square. A fixed aspect ratio stretches the grid to fit. **Screen scale** changes the physical size from 0.25× to 10×. For example, choose 320 × 180 at 4× scale for a larger 16∶9 display. Right-click a screen to copy its settings, then left-click to apply changes. Changing the resolution or color mode clears the pixels. Changing only scale or aspect ratio preserves them.
- Digital Screen coordinates start at the top left. Set `PixelX` from 0 to width minus one, `PixelY` from 0 to height minus one and `PixelG` from 0 to 255. Pulse `Clk` to plot, `Flood` to fill or `Clear` to erase. Turn on **RGB** to use `PixelR`, `PixelG` and `PixelB` with 256 levels per channel. The screen uses point filtering to keep neighboring pixels distinct.
- **Indicator** turns one number into a color. For a battery, set **A value** to 0 and **B value** to 100. Choose red and green, then connect the charge percentage to input `A`. Aim at the Indicator to see where the reading falls on the color scale. To fade in as the battery charges, lower **A color**’s alpha to zero. Swap the values to reverse the scale. Both colors support alpha.
- Indicator starts with the **Siren** model and **Matte** finish. Try **Shiny** or **Metal** for more reflection. Use **Rotate segment or station clock 90°** before placing either segment or the large clock. Right-click copies settings. Left-click an existing Indicator to apply them and keep its cable. [See the placement and color checks.](Indicator.md)
- **Seven Segment** places seven physical bars that move together. Aim at any bar to wire the indicator. Connect `Digit` to show the last digit, or turn on **Manual** to drive the bars separately. Inputs `A` through `F` run clockwise from the top. Connect `G` to a Button with **Toggle** enabled to light the middle bar. A positive `Clear` turns all seven off. Set **On color** and **Off color** in the tool.

![Four Seven Segment indicators showing 0, 2, 4 and 8 in the editor](seven-segment.png)

![Oscilloscope rendering a sampled sine wave in the editor](oscilloscope.png)

### Beacons and volume detection

Weld a **Locator** to the point you want to track. Pick the compact Locator puck, Range sensor or Siren. The model changes the shape and leaves the readings in world coordinates. Leave **Create Flat to Surface** on to place the base against a wall or floor. Turn it off to stand new Locators on edge. On the map, the Locator freezes by default. Enable **Allow Weld to World** for a joint instead.

![Locator puck mounted flat on the left and on edge on the right](locator-mounting.png)

Wire `Position` to a Beacon Sensor’s `Target` or use the sensor’s right-click link. The Locator also provides `X`, `Y`, `Z`, distance from the world origin through `Magnitude`, and velocity along each world axis through `VX`, `VY`, `VZ`. The **Locators** filter on a Target Finder skips Waypoints.

Beacon Sensor starts with **Distance**. Choose any combination of Distance, Relative XYZ, Bearing and elevation, World XYZ, Direction and Target velocity. With all six off, Distance returns. Changing the selection disconnects every wire on removed outputs. Adding them back requires rewiring. Magnitude, Offset and Found stay available.

Relative XYZ and Offset use right, forward and up on new tool placements. Turn off **Local axes for XYZ and Offset** for world-aligned displacement. Direction always uses world axes. Normalize Direction and Normalize Velocity independently to get unit vectors without changing the wiring. Zero stays zero. For example, with a level sensor facing world +X and a stationary Locator 100 units ahead, Distance reads 100. Direction_X reads 100, or 1 when normalized.

The white arrow points toward the lens. A level target straight ahead gives zero bearing. With the Beacon Sensor tool, right-click the sensor and then a Locator, Waypoint, Target Finder, Pod Controller or Pointer Receiver. Aim at the sensor to see a yellow line to the active source. Picking the same source again keeps it linked. Reload on the sensor clears its direct link. Selecting an incompatible prop clears the direct link and lets you pick again.

A wire on `Target` overrides the direct link. Use a position vector, a numbered Finder output, or any numeric output from a Pod Controller or Pointer Receiver. The wire identifies the source even when the signal is zero. A directly linked Finder uses slot 1. An empty Finder returns the sensor's own world position and velocity with `Found` at 0. A Pod Controller gives the driver's aim point and vehicle velocity. Wiremod's Pointer Receiver beacon returns the world origin and zero velocity. To track the laser spot, wire `Pos` to `Target`.

For a route, turn on **Auto-link previous** and place Waypoints in order. With the Waypoint tool, right-click a point and click a destination with either button to change the route. Aim at a point to see its outgoing beam. Reload clears that link. Left-click a point to adjust its **Range**. Hold Walk to place a loose point. Turn off **Create Flat to Surface** to mount it on edge.

With the Beacon Sensor tool, right-click the sensor and then the first Waypoint. Inside the point’s range the sensor reports that position once more and switches to the next point. At the end it unlinks. Link the last point back to the first to make a circuit. Each point’s `Waypoints` output supplies the same array of connected entities, including branches.

Water Sensor checks for water every 0.125 seconds. Buoyancy uses a ratio from −10 to 10 on its `Percent` input. A value of 1 keeps normal lift. Right-click the controller and each body to link more than one.

Trigger counts distinct physics object roots within a world-aligned box ten times per second. It ignores its own root. Set **Dimensions** and **Local Offset**, or provide vector links to `Size` and `Offset`. Wire a counter’s `Increment` and `Decrement` inputs to `Enter Pulse` and `Exit Pulse` respectively. Use `Entered` and `Exited` to identify the last objects that crossed. Enable **Same Owner** to restrict detections. The one-based `Index` selects which object to publish through `Entity`. Fast crossings between samples can be missed.

**Detection Zone Preview** defaults to **Contextual**. The cyan box shows the dimensions before placement. Aim at your own Trigger to see its current dimensions, filter and count. Yellow means empty and green means occupied. A line connects the housing to the offset center. **My Triggers** also shows your other zones within 4096 units while holding the tool. **Off** hides the Trigger tool previews.

To walk through the zone while testing, pin your Trigger with the **Debugging Tool**, then switch tools. Right-click it with the debugger to unpin, or press **R** to clear all watches. Only the owner sees the zone, regardless of the **Same Owner** detection filter. No extra wiring is needed.

### Controls and messages

![Keypad with its LCD, the Wiremod number pad with 9 highlighted, and the hinged Lever](controls.png)

- Press **Use** (default **E**) on a Dynamic Button. Grab the hinged Lever with the physics gun or hold Use and drag across its travel. Adjust Min Angle and Max Angle in degrees and Minimum and Maximum for the output levels. SetValue drives the handle. Graphics Tablet Width and Height are outside dimensions in world units. The surface reports normalized X and Y, with a separate `Use` signal while held. Use **Interactive Panel** to open up to 16 switches, 16 knobs and 16 momentary buttons. Disable **Open Panel** for the original face controls.
- Set a Keypad’s **Combination**, press the digits on its face and press `#` to confirm. Press `*` to clear. Wire a Counter to `Valid` or `Invalid` to count attempts. **Secure Mode** masks the digits on the keypad. The result lasts two seconds, during which the keypad ignores further presses.
- Numpad uses the **Number pad** model next to **Keyboard** in the Devices picker. Press **Use** on a printed key. Active keys light up with a green outline. Numpad Output drives keys on the same creator’s matching channel. Keys 0–9 are digits. Keys 10–15 correspond to `Decimal`, `Enter`, `Plus`, `Minus`, `Multiply` and `Divide`. A positive `A` holds the key. Toggle mode latches each key independently.
- Place Text Entry and Text Receiver with the same **Channel**. Pulse `Prompt` for the nearby owner or a linked driver. For direct use, turn off **Disable Use**. Press Enter to submit. `Text` holds the submission for one second by default and `Entered` pulses. `Block Input` closes the field. The receiver’s **Prefix** filters submissions. It can also listen to public chat and expose the sender and up to 24 matches.
- Use Keyboard to open a live text field. Read `Output` for the line, `OutputChar` for the most recent character, `Memory` for its code and `ActiveKeys` for held keys. Pulse `Reset Output String` to clear the line. Hold `Kick` to close and lock the keyboard.
- Enter comma-separated player names in Friends List. `Friends` lists the connected matches. Wire `CheckEntity`, `CheckSteamID`, `CheckEntityID`, `Any` or `All` to test membership. `Checked` pulses 1 for a match or −1 for a miss.
- Dual Input sets independent levels for positive, negative and idle states. Constant Value supplies eight fixed numbers, a string, a vector and an angle from one chip. Its `Out` repeats `A`. **Output Names** accepts comma-separated labels such as `Speed, Turn, Brake`. Changing labels preserves the connections.

### Player-tracking spotlight

1. Place a **Target Finder**. Enable **Players**, disable **NPCs** and set **Maximum range**. Separate player names or Steam IDs with commas or spaces. Enable **Ignore Owner** to exclude yourself.
2. Connect an **Entity Probe**’s `Entity` input to the finder’s `1_Ent`. Connect a **Gimbal**’s `Target` to the probe’s `Position`. Wire the Gimbal and Lamp `On` inputs to the finder’s `1`. A Beacon Sensor can also track `1` directly.
3. The finder scans once a second. Raise `Hold` to pause all scans. Each slot takes one of the nearest contacts. With default settings, wait for the next scan to collect a spare. Pulse `1-NextTarget` to select and lock it. Raise then lower `1-HoldTarget` to resume automatic selection.
4. **Max Targets** gives you up to ten slots. **Max Bogeys** determines how many unselected contacts each scan collects before filling empty slots. Zero uses the slot count. Connect an Advanced Marker’s `Entities` or an E2 entity array to `Ignore` to exclude contacts from searches.
5. Press Reload on an object to include its class independently of the category switches. Reload on the map clears this filter. **Paint Target** turns permitted targets red until released.

### Markers, joints and vehicles

1. Place an **Entity Marker** directly on the movable prop. It publishes the prop through `Entity` and its world coordinates through `Position`. For a changing target, link the marker’s `Ranger` to a Ranger’s `RangerData`.
2. Place **Constraint Latch** on a different body or a fixed surface. Select the latch’s `Target` and then the marker’s `Entity`. Select `Activate` and then a Dynamic Button’s `Out`. Holding the button joins the bodies. Releasing it removes the joint.
3. To weld two remote props, wire a marker for each to `Ent1` and `Ent2`. The latch itself can sit elsewhere. Fastener offers separate `Weld`, `Axis`, `Ballsocket` and `Release` pulses.

**Thruster** pushes into the mounting surface when you wire a positive value to `A`. With **Bidirectional** enabled, a negative value pushes out and moves the exhaust to the base. Both thrusters start with silent fire. Choose **Fine control** for a gentler push or **Submarine** for underwater-only thrust with bubbles. You can set **Works above water**, **Works underwater**, **Underwater effect** and **Thrust sound** separately. Right-click copies settings. Shift + R swaps the housing while keeping the weld.

**Vector Thruster** places in one click by default. Enable **Rotate before welding**, click the surface, then move the mouse to turn the axes. Shift snaps to 45°. Click again to weld or press R to cancel. Wire `Mul` and either `X`, `Y`, `Z` or `Vector`. With no rotation on a wall, local X points down. Try `X = 1` and `Mul = 1` for upward thrust. Negative `Mul` reverses the force while the plume keeps its aim. **Direction space** selects local axes, world axes or local XY with world Z. **Use Pitch and Yaw** takes degrees. Switching layouts keeps `Mul` and `Entity` and stops thrust until you wire the new direction.

**Existing builds** keep their saved mounting angles. Sideways vector thrust now acts at the top of the housing, which can change or reverse rotation. Check the balance of vehicles that steer with thrusters. [Behavior and test results](Thruster.md)

Weight, Freezer and Vector Thruster act on their own bodies unless their `Entity` input is linked. Wire a positive mass to `Weight`. Zero leaves it unchanged. Teleporter uses `TargetPos` and `TargetAngle` and moves the connected assembly by default. Choose single-body mode to move just the target. Prop Spawner accepts a marker on `Template` and copies the model and tint with `Spawn`. The `Props` list puts the newest first. Pulse `Undo` to remove the oldest copy. For a specific copy, link its marker to `UndoEnt`. The limit is 16 live copies per spawner.

Right-click a Pod Controller or Eye Pod and then a chair, mount the controller on a chair or wire a seat marker to Pod Controller’s `Seat` or Eye Pod’s `Vehicle`. Pod Controller reports the driver on `Entity` and `Driver`, the seat on `Vehicle` and the aimed object on `AimEntity`. `Disable` suppresses driver inputs while preserving occupancy. Pulse `Eject` to release the driver. `Lock` prevents entry into a vacant seat. Eye Pod’s `Reset` centers the view. Set `SetPitch`, `SetYaw` or `SetViewAngle` to control the driver’s aim. `UnfreezePitch` and `UnfreezeYaw` release each axis independently. Exit Point’s **Local** option makes wired positions and angles relative to the chair. For an empty Sandbox buggy, link Vehicle Controller’s `Vehicle` to a marker, set `Engine` to 1 and drive `Throttle` and `Steering` between -1 and 1. This uses chassis forces on the ground. A seated player keeps control.

<a id="wheel-motor-and-turret"></a>

### Wheel, Motor, Servo and Turret

- **Physics / Force → Wheel.** Choose a wheel in the Sandbox picker. Right-click a surface to change the suspension axis and press **R** to reverse the drive. Left-click a surface to mount the wheel. Aim at an existing wheel to copy its settings with right-click or update it with left-click. **Shift + left-click** places another wheel. The owner can press **Use** to reverse a mounted wheel.
  - Bind the Sandbox creator or driver controls, or wire `A: Go`. Its default commands are `1` forward, `-1` reverse and `0` coast. Choose three different values. Unrecognized values keep the previous command.
  - `B: Break` applies 0–100% of Sandbox’s brake torque. `C: SpeedMod` adjusts drive torque by a percentage. At `-100` the wheel coasts. `TurnLeft` and `TurnRight` accept values from 0 to 1.
  - **Speed** and **Power** both start at 0.5. The `Speed` and `Torque` wires override these settings. The **Torque** slider scales wired drive relative to 3000. **Friction** limits coasting torque. **Force limit** sets the break force and zero means unlimited. **No collision with support** starts on. [Wheel verification](Wheel.md)
- **Physics / Force → Motor.** Click the wheel hub on the face that should sit against the base. Click the base or map to attach the axle immediately. **Position Offset** sets the gap between the faces. Click a surface to place the controller, or press **R** to remove the unfinished axle. Unfreeze the rotor. Left-click the controller to update it or right-click to copy its settings.
  - Choose **Drive mode** in the Q menu or the controller inspector. **Torque** is the default. `Mul = 0.5` gives half the turning force and `-1` reverses it. Zero cuts power. **Friction** (0–10,000, default 1) resists motion even under power. Set it to 0 to coast, type a small decimal for light drag, or raise it to brake a heavy wheel.
  - **Constant Speed** uses **RPM** multiplied by `Mul`. At the default 60 RPM, wire a Button to `Mul` for one revolution per second while held. Use `-0.5` for 30 RPM in reverse. The target is limited to 120 RPM in either direction. A zero or disconnected `Mul` brakes. **Max torque** (the `Torque` input) limits acceleration and braking, so increase it for heavy loads or set it to 0 to coast.
  - Switch modes to replace the `Friction` input with `RPM` or vice versa. The old input’s wire disconnects and stays disconnected if you switch back. The hidden setting keeps its saved value. Shared wires and both outputs (`Out` and `Angle`) keep their connections.
- **Physics / Force → Servo.** Click the pivot end of a lever, click the base, then place the controller. Orange marks zero and green shows increasing angles. Unfreeze the lever. Wire a 0/90 switch to `A: Angle` on the controller and send its `Angle` to a display. Turn on **Lock at target** to hold a load. **R** cancels either step or removes a completed Servo. Older two-click builds still use the lever for wiring.
  - Set `B: Direction` before changing A. Zero takes the short route, negative turns toward increasing angles and positive turns toward decreasing angles. Set **Acceleration** for the ramp and **Max Speed** for cruising. The hinge compensates for the arm’s inertia and gravity. `C: SpeedMod` scales the next speed limit. −50 halves it, −100 cuts drive and +100 doubles it up to 1440°/s. [Servo controls and checks](Servo.md)
- **Other → Turret.** Choose MP5, M4A1, USP, 1911, Magnum, Shotgun or M700 on **Gun**. Aim the barrel with **Spawn angle**. Pulse `Shoot` once or hold `Fire`. A pulse during cooldown is discarded. `HitEntity` keeps the last hit through a miss. Each gun uses its Sandbox firing sound. The USP and 1911 share a sound. Open **Firing sound** to search and preview sounds, then choose **Apply**. **Clear** restores the selected gun’s sound. A wired `Sound` input overrides the picker and accepts a `.sound` event path. **Mute shots** silences both. The **Tracer** dropdown offers Default, AR2, Helicopter, Airboat, Laser, Tool and None. **Tracer every X bullets** sets the interval within a shot. Zero hides tracers.

### Light and sound

- **Lamp** projects a beam. Use the texture picker to choose the projected image. **Light** starts off with black colour. Choose a colour and switch it on. **Glow** adds `GlowBrightness` and `GlowSize`. Try 4 and 128 respectively. Wire `SpriteSize` to change the flare independently.
- **Sound Emitter** starts with a square wave. Choose a sound in the picker and pulse `Play`, `Stop` or `Toggle`. Enable **Repeat** for a loop. The `Sample` input selects square (1), saw (2), triangle (3) or sine (4). Disconnect it to return to the picker. With **Relative Inputs** on, `Volume` and `PitchRelative` use 1 for full gain and normal pitch.

### Hydraulic

Select **Physics → Constraints → Hydraulic**. Left-click a point on a prop, then a point on another prop or the map. The preview follows both surfaces. You can also right-click the first prop to find the opposite point along the surface normal. Left-click a third time to place the controller. The controller stays attached to the map by default.

- The starting length is the distance between the two points. Wire a Constant Value to `Length` to change the rest length. Read `Length` for the actual distance under load and `Target Length` for the setpoint.
- Use `Out` to extend or `In` to retract. A value of 1 moves the setpoint by 16 units per second at the default speed. The most recently changed direction input wins. Set it to 0 to stop.
- `Constant` sets spring stiffness and `Damping` controls how quickly motion settles. A zero input restores the corresponding default. For the lighter movable mass `m`, defaults are `100 × m` and `20 × m`. Older controllers wired to a marker through `Target` still work. Retune any values previously set in hertz or damping ratios.
- **Winch** pulls only. **Fixed Axis** keeps the ends in line. Choose a rope material, width and controller model in the tool settings.

Left-click an existing controller to rebuild at the same attachment points with the new settings. Right-click it to copy settings. **R** cancels a placement. When idle, **R** removes the aimed controller or all accessible hydraulics attached to the aimed prop. Undo removes the whole pair and its controller.

### Media and effects

- [Try the Holographic atom](HoloEmitter.md) for a complete Wirelink projection. For a single local dot, enable **Keep latest dot**, set `Local` to 1, then change `Z` to 50. With `Local` off the coordinates are world positions.
- With [Holo Grid](HoloGrid.md) or Holo Emitter selected, right-click an emitter and then a grid. Right-click the emitter twice to unlink. Press **Use** on the grid to switch between local and GPS coordinates. A steady `UseGPS` wire leaves that choice in place until its value changes. Any nonzero value selects GPS. Zero or disconnect selects local.
- To follow a moving prop, connect the grid’s `Reference` to an Entity Marker’s `Entity` output. GPS ignores the reference until you return to local mode. With the Grid tool, **R** cancels an active selection or disconnects only `Reference` on the aimed grid. **Shift + right-click** copies the grid’s current settings.
- Select Holo Emitter’s `Pos` input and then a Pointer Receiver’s `Pos` output. Choose **Q → S&Wire → Tools → Pointer**, match the channel and hold the primary button over the world. The receiver’s `Active` drops when updates stop. For a local coordinate system, link a Holo Grid to the emitter’s `Grid` and feed X, Y and Z instead. A valid grid removes `Local`. A direct link overrides a wired grid. Clear both to restore `Local` unwired.
- Connect RT Screen’s `Camera` to RT Camera’s `Video`. Both start off. Enable **Start Active** on both or wire a nonzero value to both `Active` inputs. A connected input overrides Start Active. The camera defaults to 80°. Wire `FOV` from 10° to 120° to zoom. Disconnecting sets it to 10°. Both **Camera** and **CCTV** look away from the mounting surface.
- Under **RT Camera**, choose resolution, HDR, filtering and rendering slowdown, then click **Apply to all RT cameras for me**. These settings affect your view of every RT camera. The default 0.8 slowdown renders two visible cameras every other frame. Zero renders every frame. Several screens can share one camera.
- Under **RT Screen**, set **Render range** and click **Apply range to all RT screens for me**. The default is 512 units. Screens beyond that distance go black. The **Models** picker groups TVs, flat panels, framed monitors and both PCB families together. Hover over a board to see its size. For a centered close-up on a square screen, set both scales to 0.5 and both scroll inputs to 0.25. Negative scale flips the picture. The screen shape adjusts the vertical span. Unplugging a scale sets that axis to zero. Wire 1 to restore it.
- Select **Screen effect** to change the picture. **Projector** adds `Param NoiseScale`. **Combine display** and **Combine hologram** share two vector tints and a period in seconds. Switching between those two keeps all three wires. Disconnecting sends black for a tint and zero for the period or noise scale.
- Right-click the GPULib Switcher, then the screen whose picture you want to move. Mark a flat prop with an Entity Marker and wire its `Entity` output to `Target`. Disconnect to draw on the original screen again. Press R on the switcher to unlink.
- Camera Controller switches your view when `Activated` is nonzero. Connect `Position` to a GPS first. Press Backspace to leave or set `Activated` to zero. Right-click the controller and then a chair to show the view to its driver. Hold Shift to link more chairs. With the controller selected, press R on a chair to unlink it or on the controller to clear all links.
- Enable Client movement to orbit `Position` with the mouse. Set `Distance` for the initial pullback. Use the mouse wheel with zoom enabled. Connect a Sandbox Camera’s `Video` to `Camera` and turn off owner viewing to steer only the feed.
- Console Screen uses zero-based `CharX` and `CharY` coordinates on a grid of 1–120 columns and 1–60 rows (default 30 × 18). Pulse `Clk` to write the code in `Char`.
- For a fuel gauge, place a **HUD Indicator**, turn on **Show in my HUD**, set **HUD description** to Fuel, choose **Percent Bar** and **Percent**, and set Low and High to the empty and full readings. Wire your sensor to `A`. Gauges stack alphabetically at your personal **My HUD X** and **My HUD Y**. Basic shows a percentage by default when owner display is on.
- Press Reload on an indicator and then a chair to toggle its link. Reload twice on the indicator clears direct links. You can also wire `Seat` or `Seats`. Right-click another player's indicator with the tool, or press Use, to register or unregister. Q also lists your registrations. Select **Respect HideHUD on next registration** before joining to let a positive `HideHUD` hide your gauge. Owners follow this input automatically. Drivers with only seat access ignore it. `Out` always passes through `A`.
- Under **Visuals → FX Emitter**, choose a thumbnail in **Effect** and wire `On` to play it. Set `Delay` in seconds and aim with a `Direction` vector. The Sandbox picker includes eight more existing effects while S&Wire is mounted, including Balloon Pop, Buggy Backfire and three muzzle flashes.
- A connected `Effect` input overrides the picker. Use 0 for sparks, 1 for water splash, 2 for stomper dust or 3 for energy orb. Disconnect it to use the selected thumbnail again.
- Use Spark Light for cosmetic feedback. Painter marks a surface, Colorer reads or changes a prop’s tint, and Materializer selects a preset material.

### Multi-segment LCD

Pick **Visuals / Screens → Multi-segment LCD** for a custom instrument. One panel can have a floor number, arrows and warning lights. Select **Flat panel → Square**, right-click empty space and choose **Elevator**. In **Test**, click the arrows to try them. Choose **Place**, then left-click a wall. The new panel starts clear.

1. Connect **Write Port.Memory ← Multi-segment LCD.Memory**. On the Write Port, connect **Address** and **Data** to separate Constant Value outputs and **Clk** to a momentary Button’s **Pressed**.
2. Set Address to **0** and Data to **102**. Press and release the button to light **4**.
3. Set Address to **1** and Data to **1**. Press again to add the up arrow. Send **2** for down or **0** to clear the arrows. The floor stays lit.
4. Right-click the panel to download a copy. Change a shape and choose **Upload** to keep its wiring and floor. **Save** keeps a local file. **Shift + click** places another clear panel.

For a chip, wire **Screen ← Multi-segment LCD.Memory**. The [four E2 examples](Expression2-Examples.md#multi-segment-lcd) cover Elevator, Clock, Battery and RGB matrix. See the [editor and address guide](MultiSegmentLCD.md) for custom glass, bit order and interactive cases.

### Display memory

Select Read Port’s or Write Port’s `Memory` input, then the display’s `Memory` output. Both displays store rows from top to bottom, with zero-based coordinates. Hold `Clk` low while changing the coordinate inputs, then pulse it to write one pixel or character. By default the clock starts high.

**Console Screen** grows wider with each column and taller with each row. At the same **Character size** (8–64, default 16), letters stay the same physical size on every grid. For example, going from 30 × 18 to 60 × 36 doubles both dimensions of the text area. Changing the grid clears the page, resets the viewport and hides the cursor. Changing only character size scales the text and the cells together and preserves the page.

For any grid, write the character code at `2048 + 2 × (columns × y + x)`, then its color at the next address. Read the column count from `Screen[2023]`. Addresses 0–1999 still access the first 1,000 characters if present, so existing 30 × 18 programs work unchanged. Use the 2048 base for larger pages to avoid writing to control registers.

The last three decimal digits of `CharParam` set the foreground RGB levels from 0 to 9. The preceding three digits set the background. For example, `900` gives red text and `900999` gives white text on red.

| Console register | Behavior |
| --- | --- |
| 2022, 2023, 2024 | Read height divided by width of the lens, column count and row count |
| 2031–2034 | Set the first and last column, then the first and last row of the viewport |
| 2019 | Clear that viewport |
| 2037, 2038 | Shift by columns or rows. Positive values move text right or up |
| 2039, 2040, 2041 | Clear a row, a column or the whole page |
| 2042 | Set the background for cells without an explicit background |
| 2043–2046 | Set cursor blink time, height fraction, memory address and enable |
| 2047 | Control the input clock |

![Editor render of a Console Screen with individually colored cells](console.png)

**Digital Screen** uses 1048572 for height and 1048573 for width. Both registers accept 1 to 512 and update the tool settings copied from the device. Set 1048569 to choose decimal RGB plus brightness (0), three consecutive channel cells (1), packed 24-bit RGB (2), three decimal groups of three digits (3), or tinted intensity (4). Large decimal values can lose precision on float wires. The address of a pixel is `width × y + x`, multiplied by three for mode 1. Registers 1048570 and 1048571 clear a row and a column. Write a fill value to 1048574, or zero to erase. The host publishes the fill color and changed 16 × 16 tiles up to ten times per second.

### Memory links

Select Write Port’s `Memory` input, then RAM’s `Memory` output. Repeat for Read Port. Set both addresses to `8`, send `22` to Write Port's `Data`, then pulse its `Clk`. Read Port's `Out` should become `22`. Holding the write clock high writes continuously. An unclocked reader follows the selected address. RAM also has direct `AddrWrite`, `Data`, `Clk`, `Reset` and `AddrRead` inputs.

- RAM defaults to 1,024 zero-based cells and supports up to 131,072. ROM takes up to 1,024 space- or comma-separated numbers from the **Values** property, limited to 8,192 characters. Invalid cells read as zero. ROM accepts `Data` arrays, addressed writes and `Clear` by default. Set `AllowWrite` to zero to protect it.
- Data Port translates addresses 0 through 7 to independent input and output banks. Read address 0 to sample input `Port0`. Write address 0 to drive output `Port0`. The same rule applies through `Port7`.
- Address Bus accepts four endpoint links, such as RAM, ROM, Data Store or Data Port. Set each bank's start, size and local offset. The local address is `address - start + offset`. Overlaps read the first matching bank and write to every matching writable bank. The bus itself can feed Read Port or Write Port. Bus-to-bus connections are excluded.
- Extended Bus accepts eight banks. Write the start and inclusive end of bank 1 to registers 0 and 1, continuing through 14 and 15 for bank 8. Register 16 sets the base address, initially 32. For example, with bank 8 spanning 64 through 67, address 99 reads cell 3 of that bank.
- Array Gate uses one-based addresses. Pulse `Append` to add `Value`. `Count` reports the number of cells in use and `Found` gives the first match. Connect Dupe Drive’s `Data` to `Array`, then pulse `Store` to refresh the snapshot. `AllowWrite` defaults to 1.
- Flash Drives with the same owner and **Drive ID** share data in the scene. The host saves changed cells to its game data folder about once a second and on disable. IDs range from 0 to 31. Each drive exposes up to 8,192 cells. Unowned drives are temporary.
- Live RAM, latched values, counters, display contents and program variables are transient. Configuration, ROM source, expression code and wiring are authored properties. The test suite checks prefab cloning and isolation. Saving and pasting player-built dupes in multiplayer still needs verification.

### Optical Disk

1. Choose **Memory → Optical Disk**, pick a size and finish, and leave **Weld** off. Check saved settings if the disk stays fixed. Right-click a physics prop to use its mounted model and finish. Pick a disk size to return to the standard shapes.
2. Weld an **Optical Disk Lock** to a surface. You can also use **Optical Head** and hold right-click to preview a lock, then release to place it using the head tool’s Weld settings. Right-clicking an existing head copies its settings.
3. Bring the loose disk within 16 units of the spindle. Its edge can enter range first. Leave room for the whole disk to snap into place. A fixed lock holds it still. Use a rotating support to spin it.
4. Watch `Locked` or `Out` for 1. `DiskEntity` gives you the seated disk. Connect `Disable` to a Button’s `Out`. A value of 1 or more releases the disk and prevents capture. The lock waits two seconds after release or a break before it can grab again.
5. Aim an **Optical Head** at the ring within 64 units. The first object blocks the beam. Both enables start off, so you can line up a sector without changing it. The default Medium disk has one stack, tracks 2–7 and 172 sectors. Track 3, local sector 9 gives sector 22 and address 11264.
6. Connect a Constant Value set to 42 to `Value` and a Button’s `Out` to `Write`. Tap the Button, then move the head away. **Writing replaces all 512 numbers in the block.** Holding Write while the disk turns replaces each block the beam samples.
7. Aim a second head at the same spot and send 1 to `Read`. Check that `Data` and `Out` show 42 and an untouched track reads zero. The first head can still show 42 from its own buffer. A miss clears the position outputs. **Default Zero** hides the buffered number on a miss without erasing it.

White means idle, blue means Write is 1, and other active settings show red. Any nonzero Write takes priority over Read. **Show laser** only changes visibility. Range Sensor, Siren, Beam Caster and Mini LED use the same controls. Set **Range** from 1 to 512 or wire a distance from 0 to 32,000. Zero disables the beam. Turn the disk slowly to avoid passing sectors between samples.

For a targeted edit, connect **Head ← Optical Head.Memory** in [Disk sector](Expression2-Examples.md#disk-sector). Leave the head’s numeric control inputs free. The example waits for a sector, reads its block into cells 512–1023, changes the second number at 513 and writes the block back. The Memory tab in **How it works** lists the command cells. Changes to `Value`, `Read` or `Write` restore continuous operation.

For direct disk access, add a slot offset from 0 to 511 to the head’s `Address`. Wire the result to the disk’s `AddrRead` and read `Out`, or use the same address on **Optical Disk.Memory**. Above 16,777,216 numeric wires can round adjacent slots to the same address. Sector starts stay exact. Use the head buffer for individual slots on very large disks.

Smaller **Block spacing** fits more tracks and can create several layers. **Inner radius** skips whole tracks, starting at the radius divided by spacing and rounded down. It leaves the physical hole unchanged. The preview and world tip show usable capacity. If no tracks remain, reduce spacing or inner radius.

Left-click an existing disk to change settings while keeping its model, contents and cables. A layout change can hide sectors or move their addresses. Restore the original settings to reach the same numbers again. Right-click a disk to copy settings only. Use Sandbox’s Duplicator for an independent copy including data. Each disk can carry up to 4,096 nonzero numbers through duplication. Clear unwanted slots with zero before copying larger disks. The old 16-by-64 address layout has been removed.

### Data transfer

Place a Plug and Socket from the same owner within **Join Distance** and set the same channel. Each end defaults to A through H. Enable **Use array ports** on either end to replace its letters with `In` and `Out`. On mixed pairs, entry 1 maps to A and entry 8 maps to H. Older simultaneous array and letter connections load in array mode. Hold `Eject` high to prevent pairing. Data Plug and Data Socket also carry A through H in both directions. For a memory link, attach RAM to a Data Socket’s `Memory` and a Read Port to a nearby Data Plug’s `Memory`. Enable **Weld On Plug** on a Data Socket to hold its plug with a configurable break force. Two-way Radio exchanges four numeric lines with the nearest matching radio on a nonzero channel. Channel zero disconnects it.

**Relay** switches up to eight lines together across ten positions. With two poles, switch position 3 routes `3A` and `3B` to `A` and `B`. A zero on `Switch` turns it off. Disconnect the wire to return to **Normal Position**, or use key bindings to override the selection.

The default join distance is 5 units. Socket starts with a **Break Force** of 5000. Choose zero for a loose connection. Attach the socket to a surface, match channels and bring the plug to the socket or release it inside the join radius. Pull it away and clear the join radius before reconnecting. Pulse Eject to push a seated plug out.

Aim the face of a Data Transferer at a Data Store. The transferer reads the store into outputs `A` through `H`. Hold `Send` high to write inputs `A` through `H` back after each read. For direct transmission, aim at a second transferer. The receiving device presents the values on its eight output ports. You can also aim at a Satellite Dish whose `Receiver` input is linked to the receiving transferer’s `Memory` output.

The ray samples roughly every 125 ms. **Default Zero** clears stale values after half a second. **Ignore Zero** keeps a previous value when a direct transmission contains zero. Data Rate measures input changes per second and can also sit between an addressed port and a memory endpoint to count transactions. Its `Output` repeats `Input`. `Wire_DataRate` counts signal changes and `HiSpeed_DataRate` counts memory operations.

## Expression 2

Select **Chips, Gates → Expression 2**. Right-click to open the editor. The first tab adds A and B. The host compiles validated programs to Breen with per-step operation limits. For a 10 Hz pixel demo, load **RGB noise** and connect the chip’s `Screen` input to a 256 × 256 Digital Screen’s `Memory` output with RGB enabled. Close it and left-click a surface to place the chip, then use the Wiring Tool. Right-click your chip to edit, inspect or upload a replacement. **Save** writes a local copy. **Upload** changes a running chip. The [language and API guide](Expression2.md) covers limits and compatibility.

Search **Library** for a device, function or event. [Port Inspector](Expression2-Examples.md#port-inspector) lists a linked device’s ports. Try [Reaction Lights](Expression2-Examples.md#reaction-lights) with a Button and Indicator or play [Pocket Sequencer](Expression2-Examples.md#pocket-sequencer) with a Sound Emitter. The [example library and Wirelink index](Expression2-Examples.md) includes all the scripts and wiring steps.

### Drawing on a Graphics Screen

1. Place **Visuals / Screens → Graphics Screen**.
2. Open the **Expression 2** editor, select **Graphics and HUD → Dial**, then close the editor and place the chip.
3. With the **Wiring Tool**, select the chip’s `Display` input first, then the screen’s `EGP` output.

The chip draws the face once when connected and redraws it if the screen is cleared. The hand turns clockwise every six seconds. The chip’s `Out` reports the angle in degrees. Edit the `60` in `OnTick` to change the speed, then click **Upload**.

The host retains up to 128 objects. Clients draw the ordered frame on a 512 × 512 texture. Try **EGP compass** for parenting, **EGP chart** for a line strip, **EGP pages** for saved frames, **EGP cursor** for hit testing and **EGP tracker** for world projection. See the [Graphics Screen guide](GraphicsScreen.md) for limits and differences from EGP3.

![The Dial example rendered by the s&box editor](dial.png)

## Addon compatibility

- Placement goes through Sandbox tool and spawn events. Server limits and other addons can reject a new device, prop, balloon, paint stamp or E2 object. Updating an existing device only sends tool events. Automated spawns in multiplayer require an owner.
- Unplugging a drive signal releases it. Unplugging a persistent native setting such as light brightness or a TV feed restores its previous value if it still matches the wire’s last write. Another tool can change it while the wire’s input stays steady. A new signal can take control again.
- S&Wire keeps help within its own tab. Text entry requests focus once on Use. The E2 editor handles Escape while its controls have focus. If a different window has focus, click back in E2 or use **Close**.

For script authors, look up press and control interfaces on the device’s game object. Local components forward these callbacks to the saved device. Keeping the interfaces on direct `Component` subclasses avoids a Breen load failure when unrelated scripts share the batch. The listeners are recreated on enable, including for clones and loaded prefabs.

## Development and verification

[Assets/swire](../Assets/swire) contains the editor-loaded `.csx` scripts, `.prefab` files, `.sent` spawn entries and metadata. No extra Lua installation or standalone game project is needed. Edit device behavior in the scripts. Change generated tool modes, presets, geometry and spawn descriptions in [Tools/build_devices.py](../Tools/build_devices.py) before regenerating. Preserve each asset's `.meta` alongside its source. Keep the imported compiled device resources and both compiled screen shaders. The remaining compiled files and `.sbox` are editor outputs.

Keep the [component guides](../Assets/swire/guide.csx) in sync with port names, controls and memory maps. The [help checks](ComponentHelp.md) cover both menus and the editor tests compare the guides with the ports on mounted devices.

The host evaluates signals on physics steps. Pulse handlers capture edges on delivery. Publishing on the next step prevents a circuit with feedback from recursing indefinitely. Device update order can introduce a step of latency per connection. Numeric logic gates treat positive values as high. A pulse input fires when its signal rises above 0.5. Chip labels sample values more slowly than wires, so use a counter to detect short pulses.

From the project directory, with Python 3 installed, run the following.

```sh
# Check existing sources without changing assets
python3 Tools/check.py

# Regenerate prefab and spawn sources after editing the generator
python3 Tools/build_devices.py

# Refresh the E2 Library after editing Docs/Expression2-Examples.md or changing device names
python3 Tools/e2_examples.py

# Regenerate the four Sound Emitter presets from their waveforms
python3 Tools/build_tones.py

# With S&Wire open in the editor and Play stopped, substitute the sbox install path
python3 Tools/check.py --editor "/path/to/steamapps/common/sbox"

# After Steam downloads the update, check the installed scripts, models and screen assets
python3 Tools/check.py --workshop "/path/to/steamapps/workshop/content/590830/3857630523"

# Check the updated package for shared paths and script names with another addon
items="/path/to/steamapps/workshop/content/590830"
python3 Tools/check.py --workshop "$items/3857630523" --against "$items/3856907985"
```

The [Multi-segment LCD](../Assets/shaders/swire_lcd.shader), [Digital Screen](../Assets/shaders/swire_digital.shader) and [RT Screen](../Assets/shaders/swire_monitor.shader) use separate shaders. Include `shaders/swire_lcd.shader_c`, `swire/lcd/glass.vmat_c`, the compiled housings under `wiremodels/lcd`, `shaders/swire_digital.shader_c`, `swire/outputs/digital_screen.vmat_c`, `shaders/swire_monitor.shader_c`, `swire/media/monitor.vmat_c` and the compiled assets under `models/swire` and `materials/wiremod` when packaging. Review the [asset credits and distribution notes](../ThirdParty/Wiremod-models.md) before publishing. After an update, start Sandbox with only the subscribed copy active. Spawn a low-resolution Digital Screen and check that adjacent colors have a sharp edge. Join with the same package on a second client and check a live RT Screen in Normal and Projector modes.

The `--against` check compares file paths and scans script declarations without executing the other addon. It flags shared script paths, shared type names and different files at the same path. Without `--workshop` it compares the local Assets tree, which can include editor-generated textures absent from a package. The 91 shared Wiremod Port materials and textures matched in the tested packages. Repeat the check after updating either package.

For a release check, start a fresh Sandbox host with both addons and join from a second client. Try holding a button, using a driver input, submitting text and editing E2. Give the joining player a light limit of one. Place a light with each tool in turn and check that the second placement is refused, undo frees the slot and an update leaves the count unchanged. Check focus and Escape with another addon's text field open over E2.

The LCD and Expression 2 editors and Wiring Tool HUD embed their styles in the scripts. The Workshop package omitted loose SCSS files. Aim the Wiring Tool at a Wire Screen to check the input list. Check E2 keyboard focus in Play.

- Press Escape with the caret in the code field. Without clicking, hold W to walk, then Q to open the spawn menu. Repeat from Library search, Reference search and the toolbar. With Find or autocomplete open, the first Escape should dismiss only that panel and the second should close E2.
- Leave an unsaved edit in E2 and have the other player kill you. E2 should close on death. Wait for automatic respawn, then try W and Q without clicking. Reopen E2 and check that the edit survived. Repeat with Find focused and press Space to respawn.

The file check verifies generated assets, placement tools, metadata IDs, internal references, script class names and the guide's catalog. The optional editor check writes a temporary script under `Assets`, reads its result from `logs/sbox-dev.log` and removes the script. It uses isolated scenes. It selects every placement tool, clones every prefab, advances the simulation, tests connections and device behavior, compiles and binds every E2 example, and exercises wired projects and editor actions. A Sandbox player and toolgun exercise simulated input actions against real scene traces. Wait for content compilation to finish before running it. If the editor has stale prefab paths, reopen the project and run it again.

The images above are editor renders. Tests exercise port visibility, placement, scene traces, simulated Use, the text submit handler and an empty buggy on a test floor. Manual menu selection, physical keyboard input, subjective audio, disk persistence across restarts and a published package still need separate testing. The [mode test log](ModePortEvidence.md#network-play) covers local clients.

## Credits

S&Wire adapts concepts and behavior from [Wiremod by the Wiremod contributors](https://github.com/wiremod/wire/tree/db3e56d88d309770795235613fe36923f8bfc349). The [upstream Apache 2.0 license](../ThirdParty/Wiremod-LICENSE.txt) is included. The [Gates tool](https://github.com/wiremod/wire/blob/db3e56d88d309770795235613fe36923f8bfc349/lua/wire/stools/gates.lua) and [Wiring Tool](https://github.com/wiremod/wire/blob/db3e56d88d309770795235613fe36923f8bfc349/lua/weapons/gmod_tool/stools/wire_adv.lua) inform the controls. Sandbox supplies the toolgun and menu. S&Wire uses middle-click for undoing a bend because Sandbox binds F to the flashlight. The meshes and textures in `Assets/wiremodels` were converted from the supplied Wiremod archive. The [conversion notes](../ThirdParty/Wiremod-models.md) describe the changes, credits and omitted assets. The upstream Lua runtime is excluded.
