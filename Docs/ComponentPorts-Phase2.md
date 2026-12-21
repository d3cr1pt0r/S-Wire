# Phase 2 · Remove stale connections

**Group 2 · 8 components · In progress at 16.** Read the [Phase 1 handoff](ComponentPorts-Phase1.md#handoff) and [shared rules and acceptance checks](ComponentPorts-Plan.md). Reuse the edit and disconnect paths established in Phase 1. Start with Gate and stop after Value Bank.

The initial review observed 11 cables still enabled after their ports disappeared or changed type in both the editor and scripted host Play at `8eede9b`. The middle column identifies those cases. Reproduce each on the current revision before changing its component. If shared work has already fixed a case, retain it as a regression test and complete the remaining checks.

Local files are under `Assets/swire/`. Each Wiremod stem identifies `wire/stools/<stem>.lua` and `entities/gmod_wire_<stem>.lua`. For Gate read `wire/stools/gates.lua`, `entities/gmod_wire_gate.lua`, `wire/wiregates.lua` and the arithmetic, logic, selection, comparison, bitwise and trig files under `wire/gates/`.

## Ordered checklist

For every row, update “How it works” for all modes and verify live changes in Q and the inspector. Follow the [shared guide checks](ComponentPorts-Plan.md#mode-specific-how-it-works). The examples below are starting points for each component.

| Done | Component · local file · Wiremod stem | Reproduce | Then verify in both directions | “How it works” example to verify |
|---|---|---|---|---|
| [ ] 16 | Gate · `gates.csx` · Gate sources above | Add → Divide left H connected. | Inventory all 33 actions, including Percent's Value and Max. Remove C–H when switching to binary A, B. Keep common A, B and Out. Return to Average and verify H is silent until rewired. Recheck Multi Gate. | Switch Add to Multiply with 2 and 3 wired. The example changes from 5 to 6 even though the same ports remain. |
| [ ] 17 | Relay · `data.csx` · `relay` | Two throws → one left input 2A connected. Two poles → one left output B connected. | Change one dimension at a time, then both. Drive Switch, keep 1A and A live, remove every B consumer. Exercise a surviving cell whose index moved. Verify routing follows its name. | Show the active switch positions and a valid path through the current matrix. Remove examples using deleted throws or poles. |
| [ ] 18 | Radio · `physics.csx` · `radio` | Four signals → one kept both input 4 and output 4 wired. | Verify a transmitting pair across the 1–32 range. Keep Channel, signal 1 and applicable Memory connections. Vary channel and security settings without losing compatible wires. Re-expand and check for stale transmissions. | Show a matching transmitter and receiver using an available signal. Update channel numbering and memory guidance when the count changes. |
| [ ] 19 | Target Finder · `detection.csx` · `target_finder` | MaxTargets 2 → 1 kept 2-HoldTarget and output 2. | Also check 2-NextTarget, 2_Ent and 2_Pos. Release indexed references and any removed beacon view while a sensor is tracking. Keep slot 1 and common Hold and Ignore connections. Verify reacquisition after rewiring. | Use an existing target slot for hold and advance instructions. Remove the second slot’s examples when only one remains. |
| [ ] 20 | Interactive Panel · `controls.csx` · `interactiveprop` | Removing Button2 kept its outgoing cable. | Shrink buttons, switches and knobs independently with live controls. Remove a held control, verify receiver release and check surviving names, values and UI hit targets after reordering. | Describe only the installed buttons, knobs and switches. Match each example to a visible control and its output. |
| [ ] 21 | Ranger · `sensors.csx` · `ranger` | Disabling motion left Vel X connected. | Inventory each independent Wiremod output flag and any S&Wire grouping. Exercise motion, colour, identifiers and typed trace outputs on hit and miss. Include Col RGB and SteamID. Keep unrelated active outputs and trace inputs intact. | Describe the enabled measurements and their hit and miss results. Remove velocity instructions when motion is disabled. |
| [ ] 22 | Text Receiver · `entry.csx` · `textreceiver` | Deleting the second pattern left Match 2 connected. | Also detach the typed Matches 2 output. Change the first pattern without changing the count, then clear, match and trigger a pattern error. Verify retained first-slot wires and no stale second-slot events. | Use a current pattern to explain the match flag and matching text. Remove examples for deleted patterns. |
| [ ] 23 | Value Bank · `constants.csx` · `value` | Value1 number → vector kept a numeric receiver. | Exercise number, vector, angle, text and inactive slots with multiple consumers. Check ValueN, local A–H and applicable aliases separately. Editing a display label or value keeps compatible wires. Retyping disconnects every old consumer. Check E2 reads of the resulting ports. | Reflect the configured label and type of each active slot. Replace the numeric wiring example when Value1 becomes a vector. |

### Gate regression at row 16

[CheckBasicGates](../Tests/logic.csx) now requires immediate removal of H. With B at 10 and the disconnected H source changed to 12, Average gives 5 until an explicit reconnection restores 11. [CheckGatePorts](../Tests/gate.csx) and [host Play](GatePorts.md#scripted-play) cover the tool path.

## Handoff

| Row and revision | Inventory and automated checks | Play evidence | Differences or blockers | Next action |
|---|---|---|---|---|
| 16 Gate · 21 Dec 2026 · base `c2bdb88217ffd8a5cae7f536dd155842c55de392` · Gate, cable, core, placement, wiring, UI, generator, tests and docs | [Inventory and results](GatePorts.md) · CheckGatePorts, CheckBasicGates, CheckGateHelp, CheckTools · 25,689 editor checks passed | [Scripted Play](GatePorts.md#scripted-play) · H held 12 before the fix, now released at both ends. Retained A, B, bend and Out fan-out. Both help views, 33 examples, HUD, late join, remote edit and Undo checked. | Percent uses Value and Max. Physical input still open. | [Finish physical Play](GatePorts.md#physical-play-still-open) before 17 Relay. |

One of the 11 initial faults has a verified fix in scripted Play. Gate and Clock opt into `SWDevice.TracksInputChanges`, per-name revisions and `SWCable.ReconcileInputs`. Gate has no disappearing outputs. Relay still needs the output path for all receivers, including typed links. Timer and E2 keep their own paths. The Phase 2 and Phase 3 files were untracked at entry. Phase 3 remains untouched.

After each row record the revision and working tree, before/after evidence for the affected cables, retained controls, tests, physical and scripted Play observations, unresolved checks and the next row. Finish with all 11 cases accounted for and the Phase 1 suite rerun. Identify the shared hooks for option and link changes needed by Phase 3.

**Fresh-session instruction**

> Read AGENTS.md, Docs/ComponentPorts-Plan.md, the Phase 1 handoff and Docs/ComponentPorts-Phase2.md. Implement Phase 2 only. Resume at the handoff, reproduce each fault, then finish the current component through Play and record evidence before moving on. Stop after Value Bank and report the Phase 3 handoff.
