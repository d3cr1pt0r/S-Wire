# How it works

## Scope and reference

The placement and inspection guides describe what players can do in S&Wire. The baseline is the [original Wiremod at d2535e0ae77755695079c32d7b75c7dba528f3ce](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua). The [per-tool source index](WiremodParityReview.md) links the tools in `lua/wire/stools` and their server, shared and client implementations in `lua/entities`. See [component comparisons](ComponentParity.md) for placement, settings, effects, timing, ownership, cleanup and known differences. Gate operations are in `lua/wire/gates`. The mode updates below also change wiring and toolgun hints.

## Beacon Sensor · 21 December 2026

[Beacon Sensor](BeaconPorts.md) shows the chosen measurements in Q and the active outputs on the placed sensor. Start with Distance. Right-click the sensor and a Locator 100 units ahead. With the sensor level and facing world +X, Distance and Direction_X both read 100 if Direction is on. Normalize Direction changes Direction_X to 1 without changing its wires. Turning off Direction disconnects its receivers. Distance returns when no group is selected.

`CheckBeaconHelp` compares both guides for all 64 choices. Scripted Play checked both open panels, including [Q with normalization](beacon-q.png) and the [inspector with the wiring HUD](beacon-inspector.png). Physical input remains open.

## Gate · 21 December 2026

[Gate](GatePorts.md) follows the selected operation in Q and the placed device in the inspector. With 2 and 3 wired, Add shows 5 and [Multiply shows 6](gate-q.png). Both keep the same eight available inputs. Divide removes C through H. [Percent shows Value and Max](gate-inspector.png) and needs fresh wires when switching from a lettered operation. Wire 3 and 4 to get 75. Out stays connected throughout.

`CheckGateHelp` compares the guides and active pins for all 33 operations, including examples, output descriptions, tabs and optional Wirelink. Scripted Play exercised both views. Physical input remains open.

## Clock · 21 December 2026

The [Clock update](ClockPorts.md) changes the ports and the tool hint as well as the guide. Q follows the placement settings. The context inspector follows the placed Clock. Both show the current waveform, timing example, expected result, settings, active ports and what a change disconnects. Triangle and Sine have the same ports and different examples. Changing Square duty only affects the Square guide.

`CheckClockHelp` compares the two guides with independent pin lists for all five waves, checks the text and exercises the open and collapsed states. Scripted Play checked both panels with Inputs open. See [Saw in Q](clock-q.png) and [Pulse in the inspector with the wiring HUD](clock-inspector.png). Physical input remains open.

## Inventory and acceptance checks

The old panel showed one unstructured tool description. It could not explain a particular input, distinguish a numeric output from a memory connection, or show the commands a player could write. Check each catalog entry against its mounted ports and the component's input handling and output calculations. Check inherited ports and optional groups too. Use the same entry in the placement menu and on the placed object.

| Area | What to check |
|---|---|
| Menu | Open How it works under Q and in the context inspector. Switch between setup, inputs, outputs and memory where present. Check wrapping, scrolling, keyboard focus, light and dark themes. Closing help must leave settings accessible. Switching tools or inspecting a different object must discard the previous guide. |
| Gates and configurable devices | Change gate families and operations. Check a maximum relay, Ranger details, multiple targets, a named Value Bank, uploaded E2 ports, native and mounted Wheels and a device with an added Wirelink. Every displayed name should have a useful description under the correct direction. |
| Digital Screen | Compare `digitalscreen` against SWDigital. Write a green pixel with E2. Read back mode and size, check row, column and whole-screen commands and confirm that the input clock does not block memory writes. Check all five color modes. |
| Console Screen and Character LCD | Compare `consolescreen` and `characterlcd` against SWConsole and SWLcd. Write a colored letter on the extended page and move the cursor. Check viewport shifts and channel order. On the LCD check advancing, scrolling, contrast and wrapping. |
| Other memory | Check `soundemitter` for different read and write meanings at 3, `extbus` for relative ranges and base, `addressbus` for overlap, `radio` and `dataport` for line numbering and data plugs for remote access. Check storage bounds, protection and persistence. Check E2 memory separately from named input and output access. |
| Other controls | Follow the first-use instruction on each device. Compare links, key actions, wire overrides, units, pulse versus hold, preset effects, and loss of signal against the relevant checks in the component comparison. Test a new player's wiring sequence with a Button and Indicator. |

## What the guides describe

The [guide text](../Assets/swire/guide.csx) uses the names on the S&Wire wiring menu. The short toolgun hints have a separate purpose and stay in the placement tools. Both menus use the same guide ID. Related ports can share a row, with the individual names recorded for the port checks. Optional ports are explained alongside the settings that expose them. An inspected E2 chip supplies its own port names and wire types. Only the player’s program can say what a custom signal means.

The screen programs live entirely in the help text. **Copy code** copies the displayed text. There are no links to the E2 example library or lookups by example name.

| Reference behavior | S&Wire details for players | Local source |
|---|---|---|
| Pixel formats and control addresses | Five Digital Screen modes, separate pen clock, high control registers, packed frame writes and S&Wire scaling | `displays.csx`, `e2/links.csx` |
| Text pages, cursor and scrolling | Console Screen keeps interleaved character and color cells on the extended page from 2048. Character LCD uses consecutive character addresses. The guides omit upstream display controls with no visible effect here. | `media.csx`, `displays.csx` |
| Addressed playback and routing | Reading and writing Sound Emitter cell 3 have different meanings. Extended Bus ranges are relative to its base. Address Bus writes can reach several devices. | `audio.csx`, `memory.csx`, `storage.csx` |
| Storage and data transfer | Address origins differ between arrays and drives. Ordinary plugs and two-way radios expose read-only peer cells with the Wirelink tool. Data plugs forward remote memory. Keyboard and Holo Emitter outputs called Memory carry numbers. | `storage.csx`, `data.csx`, `transfer.csx`, `connectors.csx`, `physics.csx`, `entry.csx` |
| Wirelink permissions | E2 writes require the same owner, access to the device and a distance of at most 8,192 units. E2 chip memory has its own ownership check for reads as well. | `core.csx`, `e2/world.csx`, `e2/links.csx`, `e2/chip.csx` |

## Verification on 2026-12-21

- `python3 Tools/build_devices.py --check` and `python3 Tools/check.py` passed. The file check compares the guide IDs with the placement catalog and the four utility tools.
- The final `Tools/check.py --editor` run on s&box 26.12.18 passed 21,291 checks across the addon. The catalog checks over 143 placement modes require each mounted input and output to have exactly one description in the correct direction. The tests also cover 192 gate choices, expanded port sets, renamed Value Bank outputs, an added Wirelink and an E2 upload. The three inline programs compiled and ran against their respective devices. The tests checked the resulting cell values.
- In scripted Play, the spawn menu showed Digital Screen help in dark and light colors. The inspector switched among Sound Emitter, RAM and Digital Screen. Captures showed the register list scrolling down to the settings and the code fitting the panel. The program from the Digital Screen panel read width 32 at both 8,193 and 8,192 units. The first pixel stayed at 0 beyond the write limit and changed to 65280 at the limit.
- An earlier run during editor startup timed out and logged two rendering failures for Console Screen glyph size and Digital Screen pixel edges. Both passed on subsequent full runs. No rendering code changed.
- The port checks establish coverage. They cannot establish the meaning of every description. Physical mouse and keyboard interaction, clipboard transfer, every individual device workflow in Play, and multiplayer remain unverified. This review used the existing component comparisons and targeted upstream source checks. It does not establish full gameplay parity.

## Live mode help

See the [final checks](ModePortEvidence.md#final-review), [network results](ModePortEvidence.md#network-play) and [eleven corrected cable faults](ComponentPorts-Phase2.md#eleven-initial-failures). In Q, selecting an option changes the example and active tabs before placement. The inspector follows the device, including a Holo Grid gained or lost through a link. Same-layout choices such as Add and Multiply still change the example. [CheckModeGuide](../Tests/guide.csx) checks guide text and compares both views with ordered typed ports. See the individual Play fixtures for the control transitions exercised.

- [01 Clock](ClockPorts.md)
- [02 Latch](ModePortEvidence.md#02-latch)
- [03 Function](ModePortEvidence.md#03-function)
- [04 Multi Gate](ModePortEvidence.md#04-multi-gate)
- [05 Vector Measure](ModePortEvidence.md#05-vector-measure)
- [06 Calendar](ModePortEvidence.md#06-calendar)
- [07 Text Gate](ModePortEvidence.md#07-text-gate)
- [08 Vector Gate](ModePortEvidence.md#08-vector-gate)
- [09 Angle Gate](ModePortEvidence.md#09-angle-gate)
- [10 Entity Gate](ModePortEvidence.md#10-entity-gate)
- [11 Button](ModePortEvidence.md#11-button)
- [12 Dynamic Button](ModePortEvidence.md#12-dynamic-button)
- [13 Colorer](ModePortEvidence.md#13-colorer)
- [14 Speedometer](ModePortEvidence.md#14-speedometer)
- [15 Screen](ModePortEvidence.md#15-screen)
- [16 Gate](GatePorts.md)
- [17 Relay](ModePortEvidence.md#17-relay)
- [18 Radio](ModePortEvidence.md#18-radio)
- [19 Target Finder](ModePortEvidence.md#19-target-finder)
- [20 Interactive Panel](ModePortEvidence.md#20-interactive-panel)
- [21 Ranger](ModePortEvidence.md#21-ranger)
- [22 Text Receiver](ModePortEvidence.md#22-text-receiver)
- [23 Value Bank](ModePortEvidence.md#23-value-bank)
- [24 Beacon Sensor](BeaconPorts.md)
- [25 Vector Thruster](ModePortEvidence.md#25-vector-thruster)
- [26 Plug](ModePortEvidence.md#26-plug)
- [27 Socket](ModePortEvidence.md#27-socket)
- [28 Light](ModePortEvidence.md#28-light)
- [29 Holo Emitter](ModePortEvidence.md#29-holo-emitter)
- [30 RT Screen](ModePortEvidence.md#30-rt-screen)
