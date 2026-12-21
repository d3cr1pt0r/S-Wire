# Phase 3 · Add missing Wiremod options

**Group 3 · 7 components · In progress.** Read the [Phase 2 handoff](ComponentPorts-Phase2.md#handoff) and [shared rules and acceptance checks](ComponentPorts-Plan.md). Start with Beacon Sensor. Finish RT Screen and close the three-phase review. For each new setting verify the named choice, placement default, preset, copy, update, saved configuration and effective behavior. Identify how older saved devices are recognized before introducing new defaults. Preserve existing compatible circuits on load.

Local files are under `Assets/swire/`. The upstream column lists the tool and entity stems in that order. Expand them to `wire/stools/<tool>.lua` and `entities/gmod_wire_<entity>.lua`.

## Ordered checklist

For every row, update “How it works” for all modes and verify live changes in Q and the inspector. Follow the [shared guide checks](ComponentPorts-Plan.md#mode-specific-how-it-works). The examples below are starting points for each component.

| Done | Component · local file | Tool / entity | Layout and live cable check | “How it works” example to verify |
|---|---|---|---|---|
| [ ] 24 | Beacon Sensor · `sensors.csx` | `sensor` / `sensor` | Expose independent groups for Distance, relative XYZ, Bearing and Elevation, world XYZ, direction and target velocity. Distance is the default and fallback when all groups are off. Keep normalization independent of membership. Follow a moving beacon, remove one group with two receivers and retain the target, other groups and applicable local outputs. Recheck Target Finder. | Show how to link a target and read the selected measurements. Explain normalization even when it leaves the port names unchanged. |
| [ ] 25 | Vector Thruster · `physics.csx` | `vthruster` / `vectorthruster` | Default Mul, X, Y, Z, Vector versus Mul, Pitch, Yaw. Separate input choice from local, world and mixed direction spaces. Change modes under load with Mul connected. Check force direction, magnitude, length scaling and zero input. Removed controls must exert no residual thrust. Map local Direction and Entity explicitly. | Give a direction example using XYZ or Vector in one mode and Pitch and Yaw in the other. Explain the chosen coordinate space. |
| [ ] 26 | Plug · `connectors.csx` | `plug` / `plug` | Default individual A–H in each direction versus typed array In and Out. Preserve S&Wire Eject and Connected. Change only the plug while attached. Check mixed-mode transfer in both directions, release of removed lines, peer state, ejection and reattachment. Read the socket's transfer code before implementing the plug. | Show how to send a value using a lettered line or array entry and explain what the connected peer receives. |
| [ ] 27 | Socket · `connectors.csx` | `plug` / `socket` | Wiremod's Plug tool places both ends. Change the socket independently and repeat the four endpoint combinations. Check A–H ordering, array indexes, peer reset on disconnect, weld, eject and removal. Retest Plug, Data Plug, Data Socket and Two-way Radio for shared-code regressions. | Explain how to receive and return a value in the selected mode. Cover mixed pairs and what happens on ejection. |
| [ ] 28 | Light · `outputs.csx` | `light` / `light` | Glow defaults off. Enabling it inserts GlowBrightness and GlowSize before RGB. Check On, Red, Green, Blue, RGB and SpriteSize plus applicable local controls. Disable Glow with both new inputs driven. Verify visible light, sprite and colour, the retained RGB cable and unchanged Lamp behavior. | Explain the current light controls. Show how to adjust glow size and brightness only while Glow is enabled. |
| [ ] 29 | Holo Emitter · `effects.csx` | `holoemitter` / `holoemitter` | Follow Holo Grid (`hologrid`) too. A valid grid removes Local. Unlinking or losing the grid restores Local unwired. Test direct linking, wired Grid, replacement, deletion and reload. Keep common drawing inputs live, check actual point coordinates and guard against recursive edits during a link callback. | Explain the coordinate frame supplied by a linked grid. Restore instructions for Local when the grid is removed. |
| [ ] 30 | RT Screen · `views.csx` | `rt_screen` / `rt_screen` | Start with Normal. Keep Active, Camera, Scroll X, Scroll Y, Scale X and Scale Y across effects. Inspect all 11 upstream `materials/improvedrt_screen/monitor_*.vmt` files from the repository root. Derive additional inputs from declared `!parameters` names, types and defaults. Test a parameterized effect → Normal → effect with a live camera. Verify the image changes and removed controls stay unwired. | Describe the selected effect even when the parameter names overlap. Normal has no extra controls. The projector explains NoiseScale. |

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

| Row and revision | Inventory and automated checks | Play evidence | Differences or blockers | Next action |
|---|---|---|---|---|
| 24 Beacon Sensor · 21 Dec 2026 · base `4d8a474cd61d5860aa88d7a86536d2daca4f95fd` · device, output reconciliation, tool, UI, generator, tests and docs, including this previously untracked checklist | [Inventory and results](BeaconPorts.md) · CheckBeaconPorts, CheckBeaconHelp, CheckBeacons, CheckFinder, CheckTools | [Scripted Play](BeaconPorts.md#scripted-play) · Q and inspector, moving Locator, two receivers, bent Distance, HUD, late join, remote edit and Undo | S&Wire keeps Target as a vector or Finder channel and adds Restart, Magnitude, Offset, Found and Arrived. Physical input still open. | [Finish physical Play](BeaconPorts.md#physical-play-still-open) before row 25 Vector Thruster. |

Only Beacon Sensor opts into `TracksOutputChanges`, per-output revisions and `SWCable.ReconcileOutputs`. Older cables without `SelectedMeasurements` restore the groups they need. The placement tool starts with local axes, while old world-aligned offsets remain supported. No other Phase 3 row has started.

After each row record the revision and working tree, configuration and migration decisions, tests, physical and scripted Play observations, unresolved checks and the next row. After 30 rerun all three phases' regressions and report the 30 rows against their inventories. Include remaining gaps and environments that were not tested.

**Fresh-session instruction**

> Read AGENTS.md, Docs/ComponentPorts-Plan.md, the Phase 2 handoff and Docs/ComponentPorts-Phase3.md. Implement Phase 3 only. Resume at the handoff, complete one component through Play and record evidence before moving on. Stop after RT Screen and report the results across all three phases.
