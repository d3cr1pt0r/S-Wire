# Phase 3 · Add missing Wiremod options

**Group 3 · 7 components · Implementation checked. Physical acceptance pending.** Read the [Phase 2 handoff](ComponentPorts-Phase2.md#handoff) and [shared rules and acceptance checks](ComponentPorts-Plan.md). See the [handoff](#handoff) for the completed implementation and remaining acceptance checks. For each new setting verify the named choice, placement default, preset, copy, update, saved configuration and effective behavior. Identify how older saved devices are recognized before introducing new defaults. Preserve existing compatible circuits on load.

Local files are under `Assets/swire/`. The upstream column lists the tool and entity stems in that order. Expand them to `wire/stools/<tool>.lua` and `entities/gmod_wire_<entity>.lua`.

## Ordered checklist

For every row, update “How it works” for all modes and verify live changes in Q and the inspector. Follow the [shared guide checks](ComponentPorts-Plan.md#mode-specific-how-it-works). The examples below are starting points for each component.

Mark a row implemented once automated checks and scripted Play pass and the evidence is recorded. Track physical acceptance separately in the [handoff](#handoff). [Pending physical input never blocks progress](ComponentPorts-Plan.md#implementation-and-physical-acceptance).

| Implemented | Component · local file | Tool / entity | Layout and live cable check | “How it works” example to verify |
|---|---|---|---|---|
| [x] 24 | Beacon Sensor · `sensors.csx` | `sensor` / `sensor` | Expose independent groups for Distance, relative XYZ, Bearing and Elevation, world XYZ, direction and target velocity. Distance is the default and fallback when all groups are off. Keep normalization independent of membership. Follow a moving beacon, remove one group with two receivers and retain the target, other groups and applicable local outputs. Recheck Target Finder. | Show how to link a target and read the selected measurements. Explain normalization even when it leaves the port names unchanged. |
| [x] 25 | Vector Thruster · `physics.csx` | `vthruster` / `vectorthruster` | Default Mul, X, Y, Z, Vector versus Mul, Pitch, Yaw. Separate input choice from local, world and mixed direction spaces. Change modes under load with Mul connected. Check force direction, magnitude, length scaling and zero input. Removed controls must exert no residual thrust. Map local Direction and Entity explicitly. | Give a direction example using XYZ or Vector in one mode and Pitch and Yaw in the other. Explain the chosen coordinate space. |
| [x] 26 | Plug · `connectors.csx` | `plug` / `plug` | Default individual A–H in each direction versus typed array In and Out. Preserve S&Wire Eject and Connected. Change only the plug while attached. Check mixed-mode transfer in both directions, release of removed lines, peer state, ejection and reattachment. Read the socket's transfer code before implementing the plug. | Show how to send a value using a lettered line or array entry and explain what the connected peer receives. |
| [x] 27 | Socket · `connectors.csx` | `plug` / `socket` | Wiremod's Plug tool places both ends. Change the socket independently and repeat the four endpoint combinations. Check A–H ordering, array indexes, peer reset on disconnect, weld, eject and removal. Retest Plug, Data Plug, Data Socket and Two-way Radio for shared-code regressions. | Explain how to receive and return a value in the selected mode. Cover mixed pairs and what happens on ejection. |
| [x] 28 | Light · `outputs.csx` | `light` / `light` | Glow defaults off. Enabling it inserts GlowBrightness and GlowSize before RGB. Check On, Red, Green, Blue, RGB and SpriteSize plus applicable local controls. Disable Glow with both new inputs driven. Verify visible light, sprite and colour, the retained RGB cable and unchanged Lamp behavior. | Explain the current light controls. Show how to adjust glow size and brightness only while Glow is enabled. |
| [x] 29 | Holo Emitter · `effects.csx` | `holoemitter` / `holoemitter` | Follow Holo Grid (`hologrid`) too. A valid grid removes Local. Unlinking or losing the grid restores Local unwired. Test direct linking, wired Grid, replacement, deletion and reload. Keep common drawing inputs live, check actual point coordinates and guard against recursive edits during a link callback. | Explain the coordinate frame supplied by a linked grid. Restore instructions for Local when the grid is removed. |
| [x] 30 | RT Screen · `views.csx` | `rt_screen` / `rt_screen` | Start with Normal. Keep Active, Camera, Scroll X, Scroll Y, Scale X and Scale Y across effects. Inspect all 11 upstream `materials/improvedrt_screen/monitor_*.vmt` files from the repository root. Derive additional inputs from declared `!parameters` names, types and defaults. Test a parameterized effect → Normal → effect with a live camera. Verify the image changes and removed controls stay unwired. | Describe the selected effect even when the parameter names overlap. Normal has no extra controls. The projector explains NoiseScale. |

## RT Screen reference for row 30

Only three of the eleven [Wiremod materials](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/materials/improvedrt_screen) declare extra inputs at the pinned revision.

| Material suffix | Extra inputs and defaults |
|---|---|
| `hl2_combinedisplay1`, `hl2_combineholo` | Vector `Param Color1` (0.99, 0.99, 0.99), vector `Param Color2` (1, 1, 1), number `Param ColorPeriod` 0.1 |
| `ep1_projector` | Number `Param NoiseScale` 8 |
| Other eight, including `normal` | None |

Switch between the two colour effects with all three parameters wired. All three cables should survive. Switch to the projector and check that all three detach. Wire NoiseScale, return to Normal and check its removal. The six common inputs must keep working throughout.

## Decisions to record with the affected component

- For Plug and Socket, document how typed arrays travel through S&Wire and how each mixed pair converts values. Keep physical attachment distinct from cable compatibility. Include an empty array, sparse channels and a disconnected peer.
- For RT Screen, record the upstream material-to-port table and effect support in s&box. Expose implemented effects by name. A material without parameters adds no ports. Record unsupported rendering or parameter types as gaps and avoid presenting inert controls as working options.

## Handoff

**Phase 3 complete · No remaining implementation rows.**

The [final comparison](ModePortEvidence.md#final-review) includes all three phase reruns, [remote edits and late join](ModePortEvidence.md#network-play), and pending checks. Counts and next steps below record the original sequence.

At a873c70 plus [working changes](ModePortEvidence.md), SWireTesta60cbefe84ef passed 61426 checks on the phase rerun including Timer, Clock, Gate, Beacon Sensor and E2 (1690 signatures). Generator, static checks and git diff --check passed. All seven rows have host evidence. Plug and Socket share a single mode driver. Light keeps its own controls separate from Lamp. RT Screen uses per-renderer attributes on the same GPU camera target.

| Row and revision | Inventory and automated checks | Scripted Play | Physical acceptance | Differences or blockers | Next implementation |
|---|---|---|---|---|---|
| 30 RT Screen · a873c70 + working changes | [Inventory and 61426 checks](ModePortEvidence.md#30-rt-screen) | [Host, Q and inspector](../Tests/Play/monitor.csx) | [Pending](ModePortEvidence.md#physical-procedure) | [Remote ports passed](ModePortEvidence.md#network-play). Updated client rendering pending. | Phase exit |
| 29 Holo Emitter · a873c70 + working changes | [Inventory and 61041 checks](ModePortEvidence.md#29-holo-emitter) | [Host, Q and inspector](../Tests/Play/holo.csx) | [Pending](ModePortEvidence.md#physical-procedure) | [Network check](ModePortEvidence.md#network-play) and row-specific adaptations in inventory. | 30 RT Screen |
| 28 Light · a873c70 + working changes | [Inventory and 60941 checks](ModePortEvidence.md#28-light) | [Host, Q and inspector](../Tests/Play/light.csx) | [Pending](ModePortEvidence.md#physical-procedure) | [Network check](ModePortEvidence.md#network-play) and row-specific adaptations in inventory. | 29 Holo Emitter |
| 27 Socket · a873c70 + working changes | [Inventory and 60814 checks](ModePortEvidence.md#27-socket) | [Host, Q and inspector](../Tests/Play/socket.csx) | [Pending](ModePortEvidence.md#physical-procedure) | [Network check](ModePortEvidence.md#network-play) and row-specific adaptations in inventory. | 28 Light |
| 26 Plug · a873c70 + working changes | [Inventory and 60568 checks](ModePortEvidence.md#26-plug) | [Host, Q and inspector](../Tests/Play/plug.csx) | [Pending](ModePortEvidence.md#physical-procedure) | [Network check](ModePortEvidence.md#network-play) and row-specific adaptations in inventory. | 27 Socket |
| 25 Vector Thruster · a873c70 + working changes | [Inventory and 60463 checks](ModePortEvidence.md#25-vector-thruster) | [Host, Q and inspector](../Tests/Play/thruster.csx) | [Pending](ModePortEvidence.md#physical-procedure) | [Network check](ModePortEvidence.md#network-play) and row-specific adaptations in inventory. | 26 Plug |
| 24 Beacon Sensor · 21 Dec 2026 · `a873c70` | [Inventory and results](BeaconPorts.md) · CheckBeaconPorts, CheckBeaconHelp, CheckBeacons, CheckFinder, CheckTools · 27,959 editor checks passed | [Scripted Play](BeaconPorts.md#scripted-play) · Q and inspector, moving Locator, two receivers, bent Distance, HUD, late join, remote edit and Undo | [Pending](BeaconPorts.md#physical-play-still-open) | S&Wire keeps Target as a vector or Finder channel and adds Restart, Magnitude, Offset, Found and Arrived. | 25 Vector Thruster |

Beacon Sensor opts into `TracksOutputChanges`, per-output revisions and `SWCable.ReconcileOutputs`. The [December 23 update](BeaconPorts.md#23-december-2026--tracking-and-housing-review) uses the configured groups directly, defaults to local axes and adds Pod Controller and Pointer Receiver targeting.

After each row record the revision and working tree, configuration and migration decisions, tests, physical and scripted Play observations, unresolved checks and the next row. After 30 rerun all three phases' regressions and report the 30 rows against their inventories. Include remaining gaps and environments that were not tested.

After 30 RT Screen, follow the [shared phase exit and final review](ComponentPorts-Plan.md#finish-one-component-before-starting-the-next). For a full run, use the [shared fresh-session prompt](ComponentPorts-Plan.md#fresh-session-prompt-for-the-full-plan).
