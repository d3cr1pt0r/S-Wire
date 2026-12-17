# S&Wire

S&Wire is a work-in-progress port of [Wiremod](https://github.com/wiremod/wire) for the s&box **Sandbox** game. Open [s_wire.sbproj](s_wire.sbproj) in the s&box editor. The existing project already targets `facepunch.sandbox` and starts in `scenes/testing_scene.scene`.

The 131 spawn entries include 124 addon prefabs, including two examples, and seven references to Sandbox devices. Use the separate **Wiring Tool** to connect them and **Wire Pointer** to send a world position to a receiver. No Pips setup is needed.

The [coverage inventory](Docs/Coverage.md) lists the available behavior and limitations for all 106 upstream tool files and 18 gate families. This is a partial port. See the [Expression 2 guide](Docs/Expression2.md) for the in-game editor, C# subset and differences from Wiremod. CPU, GPU, SPU and FPGA are deferred. The existing Numeric Expression and Graphics Screen subsets still work. Combat effects are cosmetic. Garry’s Mod dupes and Lua extensions cannot be loaded.

## First circuit

Press **Play** in the s&box editor. Hold **Q** and open the **Tools** tab. Each Wire category contains placement tools. The **Wire** group contains the **Wiring Tool** and **Debugging Tool**. Release Q to aim in the world.

1. Choose **Wire / Inputs → Wire Value**. Set **Value** to `2`, aim at a surface and left-click. Change **Value** to `3` in the same tool and place another chip beside it.
2. Choose **Wire / Gates → Wire Math & Logic**, set **Operation** to **Add** and place a gate. Choose **Wire / Outputs → Wire Screen** and place a screen.
3. Choose **Wire → Wiring Tool**. **Click the receiving input first.** Aim at the gate. The **Inputs** list appears to the left of the crosshair before you click. Use the mouse wheel or right-click to highlight `A`. Left-click the gate, then left-click the `2` chip. Its only output connects automatically.
4. Select `B` on the gate, then click the `3` chip. Select `A` on the screen, then click the gate. The screen should read `5`.
5. Switch back to **Wire Math & Logic**. Set **Operation** to **Multiply** and left-click the existing gate. The wires stay connected and the screen should read `6`.

For a ready-made circuit, choose **Wire / Examples → Wire Counting Board**. Place it on a flat surface. The green clock drives the light and counter. The red total should match the purple count.

### Tool controls

Aim at a receiving chip to see its inputs. The green row is the current selection. **Wired** means that choosing another source will replace the old connection. An output-only chip such as Value shows **Select an input first**.

![Wiring Tool with the Screen input list visible before clicking](Docs/wire-inputs.png)

After you choose an input, the left panel keeps that selection visible. Aim at a source to see its outputs on the right. Click the source to lock its list, cycle to the blue row you want and click again. Incompatible links are dimmed. A source with one compatible output and no other outputs connects on the first click.

![Wiring Tool showing the selected destination and the GPS output choices](Docs/wire-outputs.png)

If neither panel appears, release Q, check that **Wiring Tool** is active and enable **Tool Info** in Sandbox’s interface settings. After an editor hotload that added tool modes, stop Play and start again. Reopen the project if Sandbox still has an older list of tools.

| With a placement tool | Action |
| --- | --- |
| Left-click | Place a device at the preview. By default it attaches to the surface. Click a matching configurable chip to update it. |
| Right-click | Copy settings from a matching chip into the active tool. |
| R | Rotate the next placement by 45 degrees. |
| Shift + R | Apply the selected model to a matching device without changing its settings or wiring. |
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

Each input takes one source. Choosing a new compatible source replaces the previous connection. One output can feed many inputs. The Wiring Tool settings control cable color and width. Cables and their loose ends are drawn in the world. S&Wire supplies its own ports and signal delivery. Older Pips connections need to be rewired. Sandbox’s own tools and built-in devices retain their native features.

![Counting Board showing a clock, lit indicator, counter and total in the s&box editor](Docs/counting-board.png)

### Models and inspection

Open **Q → Tools → Wire / Inputs → Wire Button**. Select a thumbnail above the button settings. The tabs group normal, small and classic buttons and switches. Scroll inside the grid to see more. Hover for names. The M, N and S badges mark Mini, Nano and Small variants. **Wire / Controls → Wire Dynamic Button**, chips and gates use the same inline grid.

Release Q to preview the selected model at its actual size. To change only the model on an existing device, aim at it with the matching placement tool and press **Shift + R**. This preserves wire connections, settings and running programs.

![Editor render of S&Wire gates, processors, passive components and buttons](Docs/wire-models.png)

The picker includes **120 buttons and switches**, **6 dynamic buttons** and **71 chips and gates**, including 18 Expression 2 variants. The thumbnails show the converted Wiremod models. Some models are small. The thumbnails are normalized for visibility and the placement preview shows the actual size. Use **Toggle** for a latching switch. Leave it off for a momentary button. Button sends binary `Pressed` and configurable `Out`. Dynamic Button also has on and off colors. Leave the label blank to show only the original artwork. A custom label draws over the face.

Choose **Wire → Debugging Tool** or press **Shift + F** with the Wiring Tool. Aim at a chip to see its inputs on the left and outputs on the right. A dash means no wire supplies the input. Reference ports can show a linked object name. A short pulse can fall between HUD samples.

- **Left-click** pins a live watch. Up to eight watches stay visible when you switch back to wiring.
- **Right-click** removes the aimed device from the watch list. **R** clears all watches.
- Turn off **Show ports while aiming** for pinned values only. Enable **Vertical watch list** for one port per line.

## Devices

Find each category under **Q → Tools → Wire / Category**. Tool names start with **Wire**. The **Entities** tab also retains prefab entries for direct spawning.

| Category | Devices |
| --- | --- |
| Inputs | Value, Switch, Key Input, Advanced Input, Button |
| Gates | Math & Logic, AND, NOT, Function, Multi Gate, Range, If, Router, Seven Segment, Vector Gate, Vector Measure, Quadratic, Unit Converter |
| Memory | Latch, Counter, RAM, Read Port, ROM, Address Bus, Write Port, Array Gate, Dupe Drive, Flash Drive, Extended Bus, Optical Disk, Optical Head |
| Time | Timer, Clock, Delay |
| Data | Vector, Radio, Text Gate, Data Store, Data Transferer, Satellite Dish, Data Rate, Data Port, Relay |
| Sensors | GPS, Gyroscope, Speedometer, Locator, Waypoint, Trigger, Beacon Sensor, Ranger, Entity Probe, Water Sensor, Camera |
| Outputs | Screen, Indicator, RGB Pixel, Text Screen, Digital Screen, Graphics Screen, Oscilloscope, Character LCD, Sound Emitter, Light, Lamp, Camera Monitor |
| Physics | Vector Thruster, Weight, Freezer, Thruster, Hoverball, Wheel |
| Computing | Numeric Expression, Expression 2 |
| Connectors | Plug, Socket, Two-way Radio, Data Plug, Data Socket |
| Detection | Entity Marker, Advanced Marker, Target Finder, Damage Detector, Friends List, Server Info |
| Mechanics | Constraint Latch, Grabber, Motor, Clutch, Hydraulic, Fastener, Forcer, Buoyancy, Gimbal, Teleporter, Balloon Deployer, Prop Spawner |
| Controls | Dynamic Button, Lever, Graphics Tablet, Interactive Panel, Keypad, Numpad, Numpad Output, User, Text Entry, Keyboard, Text Receiver, Dual Input, Value Bank |
| Vehicles | Pod Controller, Eye Pod, Exit Point, Vehicle Controller, Camera Controller |
| Effects | Colorer, Materializer, Painter, Trail, Holo Grid, Holo Emitter, FX Emitter, Signal Pop, Timed Pop, Spark Light |
| Media | Console Screen, Display Switcher, HUD Indicator, Pointer Receiver |
| Examples | Counting Board, Dial |

Camera, Camera Monitor, Light, Lamp, Thruster, Hoverball and Wheel use the installed Sandbox prefabs and their native controls. The original project template and test scene are unchanged.

### Wiring recipes

- **Buttons and pulses.** Click Counter’s `Increment` and then Button’s `Pressed`. Click Seven Segment’s `Digit` and then Counter’s `Out`. Holding the button counts once. Select `Reset` and click another button. Key Input and Advanced Input accept creator or driver bindings.
- **Signals over time.** Set Clock to **Sine**, **Min** to `-1`, **Max** to `1` and **Seconds** to `1`. Select Oscilloscope’s `Y` and then Clock’s `Out`. Enable **Sweep**, or turn it off and wire both axes for an XY plot. A positive `Hold` pauses acquisition.
- **Selection.** On Multi Gate choose **Select** and set **Inputs** to the number of active sockets. Choice `1` selects A, `2` selects B and so on up to H. Router sends `Data` to the corresponding output according to `Path`. Use a separate input on a gate for each source you want to combine.
- **Position.** Select Beacon Sensor’s `Target`, then GPS’s `Position`. Select Screen’s `A`, then the sensor’s `Magnitude`. X, Y and Z are separate numeric outputs. Vector Gate also accepts vector sockets, including the Gyroscope's pitch, yaw and roll in degrees. Ranger traces up from its face by default. Its component output can feed Entity Probe.
- **Wireless.** Set two radios belonging to one player to the same channel. Enable **Transmit** on one. Wire values into `InA` through `InD` on that unit and read `A` through `D` on the receiver. Use one transmitter per channel. A disconnected receiver searches twice per second.
- **Text.** Set Text Gate to **Literal** and change its text. Select Text Screen’s `Source`, then Text Gate’s `String`. The `Out` port carries a numeric result such as length. Text operations are capped at 256 characters and Text Screen shows up to 128.
- On Character LCD, pulse `Clk` with `CharAddress` from 0 to 31 and `Character` from 32 to 126.
- In **Wire / Outputs → Wire Digital Screen**, set **Pixel width** and **Pixel height** from 1 to 512 each. The default is 32 × 16. **Aspect ratio → Match resolution** keeps pixels square. A fixed aspect ratio stretches the grid to fit. **Screen scale** changes the physical size from 0.25× to 10×. For example, choose 320 × 180 at 4× scale for a larger 16∶9 display. Right-click a screen to copy its settings, then left-click to apply changes. Changing the resolution or color mode clears the pixels. Changing only scale or aspect ratio preserves them.
- Digital Screen coordinates start at the top left. Set `PixelX` from 0 to width minus one, `PixelY` from 0 to height minus one and `PixelG` from 0 to 255. Pulse `Clk` to plot, `Flood` to fill or `Clear` to erase. Turn on **RGB** to use `PixelR`, `PixelG` and `PixelB` with 256 levels per channel. The screen uses point filtering to keep neighboring pixels distinct.
- To light a single bar on Seven Segment, turn on **Manual** and connect `G` to a Switch. The middle bar lights when the switch is on. The other six bars have separate inputs `A` through `F`.

![Oscilloscope rendering a sampled sine wave in the editor](Docs/oscilloscope.png)

### Beacons and volume detection

Select Beacon Sensor’s `Target`, then the first Waypoint’s `Position`. Select the first Waypoint’s `Next`, then the second Waypoint’s `Position`. Each sensor advances when it enters the current waypoint’s **Radius** and pulses `Arrived`. Link the last back to the first for a circuit. Keep arrival areas separate so the sensor can leave one before entering the next. Pulse `Restart` to return to the first target. For a single moving target, link a Locator. Its velocity is also available on `VX`, `VY` and `VZ`.

Trigger counts distinct physics object roots within a world-aligned box ten times per second. It ignores its own root. Set **Dimensions** and **Local Offset**, or provide vector links to `Size` and `Offset`. Wire a counter’s `Increment` and `Decrement` inputs to `Entered` and `Exited` respectively. Enable **Same Owner** to restrict detections. The one-based `Index` selects which object to publish through `Entity`. Fast crossings between samples can be missed.

### Controls and messages

- Press **Use** (default **E**) on a Dynamic Button. Hold Use and move across a Lever to change its value. Graphics Tablet reports normalized X and Y, with a separate `Use` signal while held. Interactive Panel has two switches above a slider.
- Set a Keypad’s **Combination**, press the digits on its face and press `#` to confirm. Press `*` to clear. Wire a Counter to `Valid` or `Invalid` to count attempts. Numpad exposes each digit separately. Numpad Output drives a digit on the same creator’s Wire Numpads by channel.
- Place Text Entry and Text Receiver with the same **Channel**. Select Text Screen’s `Source`, then Text Receiver’s `Message`. Use the entry and press Enter to submit. **Prefix** on the receiver filters submissions. Keyboard also publishes its live `String` and the most recent character code. These devices only read text entered in their own fields.
- Dual Input sets independent levels for positive, negative and idle states. Value Bank supplies eight fixed numbers and a string from one chip. Its `Out` repeats `A`.

### Markers, joints and vehicles

1. Place an **Entity Marker** directly on the movable prop. It publishes the prop through `Entity` and its world coordinates through `Position`. For a changing target, link the marker’s `Ranger` to a Ranger’s `Hit position`.
2. Place **Constraint Latch** on a different body or a fixed surface. Select the latch’s `Target` and then the marker’s `Entity`. Select `Activate` and then a Dynamic Button’s `Out`. Holding the button joins the bodies. Releasing it removes the joint.
3. Try a **Motor** using the same marker. Set `Mul` to `1` or `-1` to change direction. Hydraulic uses `Length` to control a spring. Fastener offers separate `Weld`, `Axis`, `Ballsocket` and `Release` pulses.

Weight, Freezer and Vector Thruster act on their own bodies unless their `Entity` input is linked. A Teleporter moves one body. Prop Spawner accepts a marker on `Template` and copies the model and tint with `Spawn`. Pulse `Undo` to remove its latest copy. The limit is 16 live copies per spawner.

Place Pod Controller or Eye Pod on a chair or link `Seat` to its marker. Exit Point can temporarily override the chair’s exit. For an empty Sandbox buggy, link Vehicle Controller’s `Vehicle` to a marker, set `Engine` to 1 and drive `Throttle` and `Steering` between -1 and 1. This uses chassis forces on the ground. A seated player keeps control.

### Media and effects

- Select Holo Emitter’s `Pos` input and then a Pointer Receiver’s `Pos` output. Choose **Q → Tools → Wire → Wire Pointer**, match the channel and hold the primary button over the world. The receiver’s `Active` drops when updates stop. For a local coordinate system, link a Holo Grid to the emitter’s `Grid` and feed X, Y and Z instead.
- Place Display Switcher on Camera Monitor. Link `A` and `B` to two Camera `Video` outputs. Connect `Select` to a Switch. Camera Controller can move a camera’s view and change its field of view while `Activated` is high.
- Console Screen uses zero-based `CharX` and `CharY` coordinates on a 30 × 18 grid. Pulse `Clk` to write the code in `Char`. HUD Indicator displays `A` to its creator. Use a different **Slot** from 0 to 9 for each readout.
- Use FX Emitter, Spark Light, Signal Pop or Timed Pop for cosmetic feedback. Painter marks a surface, Colorer reads or changes a prop’s tint, and Materializer selects a preset material.

### Display memory

Select Read Port’s or Write Port’s `Memory` input, then the display’s `Memory` output. Both displays use row-major addresses starting at zero. Hold `Clk` low while changing the coordinate inputs, then pulse it to write one pixel or character. By default the clock starts high.

**Console Screen** stores two cells per character. Write the character code at `2 × (30 × y + x)`, then its color at the next address. The last three decimal digits of `CharParam` set the foreground RGB levels from 0 to 9. The preceding three digits set the background. For example, `900` gives red text and `900999` gives white text on red.

| Console register | Behavior |
| --- | --- |
| 2031–2034 | Set the first and last column, then the first and last row of the viewport |
| 2019 | Clear that viewport |
| 2037, 2038 | Shift by columns or rows. Positive values move text right or up |
| 2039, 2040, 2041 | Clear a row, a column or the whole page |
| 2042 | Set the background for cells without an explicit background |
| 2043–2046 | Set cursor blink time, height fraction, memory address and enable |
| 2047 | Control the input clock |

![Editor render of a Console Screen with individually colored cells](Docs/console.png)

**Digital Screen** uses 1048572 for height and 1048573 for width. Both registers accept 1 to 512 and update the tool settings copied from the device. Set 1048569 to choose decimal RGB plus brightness (0), three consecutive channel cells (1), packed 24-bit RGB (2), three decimal groups of three digits (3), or tinted intensity (4). Large decimal values can lose precision on float wires. The address of a pixel is `width × y + x`, multiplied by three for mode 1. Registers 1048570 and 1048571 clear a row and a column. Write a fill value to 1048574, or zero to erase. The host publishes the fill color and changed 16 × 16 tiles up to ten times per second.

### Memory links

Select Write Port’s `Memory` input, then RAM’s `Memory` output. Repeat for Read Port. Set both addresses to `8`, send `22` to Write Port's `Data`, then pulse its `Clk`. Read Port's `Out` should become `22`. Holding the write clock high writes continuously. An unclocked reader follows the selected address. RAM also has direct `AddrWrite`, `Data`, `Clk`, `Reset` and `AddrRead` inputs.

- RAM defaults to 1,024 zero-based cells and supports up to 131,072. ROM takes up to 1,024 space- or comma-separated numbers from the **Values** property, limited to 8,192 characters. Invalid cells read as zero.
- Data Port translates addresses 0 through 7 to independent input and output banks. Reading samples an `In` socket. Writing changes a `Port` socket.
- Address Bus accepts four endpoint links, such as RAM, ROM, Data Store or Data Port. Set each bank's start, size and local offset. The local address is `address - start + offset`. Overlaps read the first matching bank and write to every matching writable bank. The bus itself can feed Read Port or Write Port. Bus-to-bus connections are excluded.
- Extended Bus accepts eight banks. Write the start and inclusive end of bank 1 to registers 0 and 1, continuing through 14 and 15 for bank 8. Register 16 sets the base address, initially 32. For example, with bank 8 spanning 64 through 67, address 99 reads cell 3 of that bank.
- Array Gate uses one-based addresses. Pulse `Append` to add `Value`. `Count` reports the number of cells in use and `Found` gives the first match. Connect Dupe Drive’s `Data` to `Array`, set `AllowWrite` high and pulse `Store` to save a snapshot on the drive.
- Flash Drives with the same owner and **Drive ID** share data in the scene. The host saves changed cells to its game data folder about once a second and on disable. IDs range from 0 to 31. Each drive exposes up to 8,192 cells. Unowned drives are temporary.
- Aim an Optical Head at an Optical Disk. The hit selects one of 16 tracks and 64 sectors per track. Raise `Write` to store `Value`. Lower it to read the cell as the disk moves.
- Live RAM, latched values, counters, display contents and program variables are transient. Configuration, ROM source, expression code and wiring are authored properties. The test suite checks prefab cloning and isolation. Saving and pasting player-built dupes in multiplayer still needs verification.

### Data transfer

Place a Plug and Socket from the same owner within **Join Distance** and set the same channel. Each end sends its A through H inputs to the opposite outputs. Hold `Eject` high to prevent pairing. For a memory link, attach RAM to a Data Socket’s `Memory` and a Read Port to a nearby Data Plug’s `Memory`. Two-way Radio exchanges four numeric lines in both directions without the distance check.

Aim the glass side of a Data Transferer at a Data Store. The transferer reads the store into `Port0` through `Port7`. Hold `Send` high to write `In0` through `In7` back after each read. For direct transmission, aim at a second transferer. The receiving device presents the values on its eight output ports. You can also aim at a Satellite Dish whose `Receiver` input is linked to the receiving transferer’s `Memory` output.

The ray samples roughly every 125 ms. **Default Zero** clears stale values after half a second. **Ignore Zero** keeps a previous value when a direct transmission contains zero. Data Rate measures input changes per second and can also sit between an addressed port and a memory endpoint to count transactions. Its `Out` repeats `Input`.

## Expression 2

Select **Wire / Computing → Wire Expression 2**. Right-click to open the editor. The first tab adds A and B. Close it and left-click a surface to place the chip, then use the Wiring Tool. Right-click your chip to edit, inspect or upload a replacement. **Save** writes a local copy. **Upload** changes a running chip. The [language and API guide](Docs/Expression2.md) covers examples, limits and compatibility.

## Numeric Expression

Edit **Code** on **Wire Numeric Expression**. The four numeric inputs are `A B C D` and the outputs are `Out X Y Z`. With **Clocked** off, the program runs every host physics step. With it on, a pulse on `Clk` requests a run. Multiple pulses in one step coalesce. `Restart` or a code change discards the previous program state. `Fault` goes high on a compile error or instruction limit, and the chip shows the problem.

Try the following with **Clocked** enabled. Set A to 3 and B to 1. The first pulse yields 7 and the next yields 13. Set B to 0 and pulse again to reset the sum.

```text
@inputs A B
@outputs Out X
@persist Acc
if (B > 0) {
    Acc += A
} else {
    Acc = 0
}
Out = Acc * 2 + sin(90)
X = $A
```

- Numeric statements support `=`, `+=`, `-=`, `*=`, `/=`, postfix increment and decrement, arithmetic, comparisons, `!`, `&`, `|`, ternary expressions, `if`, `elseif`, `else` and `while`. Use braces for blocks and separate assignments with newlines. Comments start with `#`.
- Use `@name`, `@inputs`, `@outputs` and `@persist`. Directives declare fixed sockets or numeric state. Variables start with an uppercase letter. Locals and outputs start at zero each run. `$A` gives the change since the previous run and `~A` tests whether A changed. `first()` is true on the first run. `tickInterval()` gives the physics step in seconds.
- Available math includes `_PI`, `abs`, `round`, `floor`, `ceil`, `sqrt`, `exp`, `log`, `sign`, `min`, `max`, `mod`, `clamp`, `lerp`, degree-based `sin`, `cos`, `tan`, `asin`, `acos`, `atan`, `atan2` and radian `sinr`, `cosr`, `tanr`.
- The interpreter permits 2,048 source characters, 64 variables including ports, 16 nesting levels, 256 compiled instructions and 1,024 executed instructions per run. It cannot run arbitrary C# or Lua. General user functions, arrays, events, typed variables and the full E2 standard library are missing.

### Drawing on a Graphics Screen

Spawn **Wire Dial** for a working example. Its Numeric Expression chip and Graphics Screen are linked in the prefab. For a separate chip, select the chip’s **EGP** input and then the screen’s **EGP** output. The reference lets the chip send drawing commands back to the screen. Wire the chip’s A input to a Value and change it to move the circle.

```text
@inputs A EGP:wirelink
if (first()) {
    EGP:egpClear()
    EGP:egpBoxOutline(1, vec2(256,256), vec2(460,460))
    EGP:egpCircle(2, vec2(256,256), vec2(30,30))
    EGP:egpColor(2, vec(70,220,180))
}
EGP:egpPos(2, vec2(clamp(A,60,452),256))
```

Graphics Screen retains 32 objects, numbered 1 through 32 and drawn in index order. Coordinates start at the upper left and span 512 units on each axis. The client draws a 256 × 256 texture. Changed frames publish at most ten times per second.

| Command | Arguments |
| --- | --- |
| `egpBox`, `egpBoxOutline` | Index, center and full size as two `vec2` values |
| `egpCircle`, `egpCircleOutline` | Index, center and radii as two `vec2` values |
| `egpLine` | Index, start and end as two `vec2` values |
| `egpColor` | Index and `vec(r,g,b)` with 0–255 channels |
| `egpPos`, `egpSize` | Index and a `vec2` position or size |
| `egpRemove`, `egpClear` | Remove takes the object index. Clear takes no arguments. |

The vector constructors above are literal argument forms for EGP calls. Each component may be a numeric expression. There is no general vector type in the interpreter.

![The Dial example rendered by the s&box editor](Docs/dial.png)

## Development and verification

[Assets/swire](Assets/swire) contains the editor-loaded `.csx` scripts, `.prefab` files, `.sent` spawn entries and metadata. No extra Lua installation or standalone game project is needed. Edit device behavior in the scripts. Change generated tool modes, presets, geometry and spawn descriptions in [Tools/build_devices.py](Tools/build_devices.py) before regenerating. Preserve each asset's `.meta` alongside its source. Compiled `*_c` files and `.sbox` are editor outputs.

The host evaluates signals on physics steps. Pulse handlers capture edges on delivery. Publishing on the next step prevents a circuit with feedback from recursing indefinitely. Device update order can introduce a step of latency per connection. Numeric logic gates treat positive values as high. A pulse input fires when its signal rises above 0.5. Chip labels sample values more slowly than wires, so use a counter to detect short pulses.

From the project directory, with Python 3 installed, run the following.

```sh
# Check existing sources without changing assets
python3 Tools/check.py

# Regenerate prefab and spawn sources after editing the generator
python3 Tools/build_devices.py

# With S&Wire open in the editor and Play stopped, substitute the sbox install path
python3 Tools/check.py --editor "/path/to/steamapps/common/sbox"

# After Steam downloads the update, check the installed scripts and Digital Screen assets
python3 Tools/check.py --workshop "/path/to/steamapps/workshop/content/590830/3857630523"
```

The Digital Screen uses [its own shader](Assets/shaders/swire_digital.shader). Include `shaders/swire_digital.shader_c` and `swire/outputs/digital_screen.vmat_c` in the Workshop upload. After an update, start Sandbox with only the subscribed copy active. Spawn a low-resolution Digital Screen and check that adjacent colors have a sharp edge.

The Expression 2 editor and Wiring Tool HUD embed their styles in the scripts. The Workshop package omitted loose SCSS files. Open the editor, click the toolbar to move focus away from the code field, press Escape and check that movement and the spawn menu work. Then aim the Wiring Tool at a Wire Screen to check the input list.

The file check verifies generated assets, placement tools, metadata IDs, internal references, script class names and the guide's catalog. The optional editor check writes a temporary script under `Assets`, reads its result from `logs/sbox-dev.log` and removes the script. It uses isolated scenes. It selects every placement tool, clones every prefab, advances the simulation, tests connections and device behavior, and runs both example programs from this guide. A Sandbox player and toolgun exercise simulated input actions against real scene traces. Wait for content compilation to finish before running it. If the editor has stale prefab paths, reopen the project and run it again.

The images above are editor renders. Tests exercise port visibility, placement, scene traces, simulated Use, the text submit handler and an empty buggy on a test floor. Manual menu selection, physical keyboard input, audio playback, multiple network clients, disk persistence across restarts and a published package still need separate testing.

## Credits

S&Wire adapts concepts and behavior from [Wiremod by the Wiremod contributors](https://github.com/wiremod/wire/tree/db3e56d88d309770795235613fe36923f8bfc349). The [upstream Apache 2.0 license](ThirdParty/Wiremod-LICENSE.txt) is included. The [Gates tool](https://github.com/wiremod/wire/blob/db3e56d88d309770795235613fe36923f8bfc349/lua/wire/stools/gates.lua) and [Wiring Tool](https://github.com/wiremod/wire/blob/db3e56d88d309770795235613fe36923f8bfc349/lua/weapons/gmod_tool/stools/wire_adv.lua) inform the controls. Sandbox supplies the toolgun and menu. S&Wire uses middle-click for undoing a bend because Sandbox binds F to the flashlight. The meshes and textures in `Assets/wiremodels` were converted from the supplied Wiremod archive. The [conversion notes](ThirdParty/Wiremod-models.md) describe the changes, credits and omitted assets. The upstream Lua runtime is excluded.
