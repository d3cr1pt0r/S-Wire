# Phase 2 · Remove stale connections

**Group 2 · 8 components · Implementation checked. Physical acceptance pending.** Read the [Phase 1 handoff](ComponentPorts-Phase1.md#handoff) and [shared rules and acceptance checks](ComponentPorts-Plan.md). Reuse the edit and disconnect paths established in Phase 1. See the [handoff](#handoff) for the completed implementation and remaining acceptance checks.

The initial review observed 11 cables still enabled after their ports disappeared or changed type in both the editor and scripted host Play at `8eede9b`. The middle column identifies those cases. Reproduce each on the current revision before changing its component. If shared work has already fixed a case, retain it as a regression test and complete the remaining checks.

Local files are under `Assets/swire/`. Each Wiremod stem identifies `wire/stools/<stem>.lua` and `entities/gmod_wire_<stem>.lua`. For Gate read `wire/stools/gates.lua`, `entities/gmod_wire_gate.lua`, `wire/wiregates.lua` and the arithmetic, logic, selection, comparison, bitwise and trig files under `wire/gates/`.

## Ordered checklist

For every row, update “How it works” for all modes and verify live changes in Q and the inspector. Follow the [shared guide checks](ComponentPorts-Plan.md#mode-specific-how-it-works). The examples below are starting points for each component.

Mark a row implemented once automated checks and scripted Play pass and the evidence is recorded. Track physical acceptance separately in the [handoff](#handoff). [Pending physical input never blocks progress](ComponentPorts-Plan.md#implementation-and-physical-acceptance).

| Implemented | Component · local file · Wiremod stem | Reproduce | Then verify in both directions | “How it works” example to verify |
|---|---|---|---|---|
| [x] 16 | Gate · `gates.csx` · Gate sources above | Add → Divide left H connected. | Inventory all 33 actions, including Percent's Value and Max. Remove C–H when switching to binary A, B. Keep common A, B and Out. Return to Average and verify H is silent until rewired. Recheck Multi Gate. | Switch Add to Multiply with 2 and 3 wired. The example changes from 5 to 6 even though the same ports remain. |
| [x] 17 | Relay · `data.csx` · `relay` | Two throws → one left input 2A connected. Two poles → one left output B connected. | Change one dimension at a time, then both. Drive Switch, keep 1A and A live, remove every B consumer. Exercise a surviving cell whose index moved. Verify routing follows its name. | Show the active switch positions and a valid path through the current matrix. Remove examples using deleted throws or poles. |
| [x] 18 | Radio · `physics.csx` · `radio` | Four signals → one kept both input 4 and output 4 wired. | Verify a transmitting pair across the 1–32 range. Keep Channel, signal 1 and applicable Memory connections. Vary channel and security settings without losing compatible wires. Re-expand and check for stale transmissions. | Show a matching transmitter and receiver using an available signal. Update channel numbering and memory guidance when the count changes. |
| [x] 19 | Target Finder · `detection.csx` · `target_finder` | MaxTargets 2 → 1 kept 2-HoldTarget and output 2. | Also check 2-NextTarget, 2_Ent and 2_Pos. Release indexed references and any removed beacon view while a sensor is tracking. Keep slot 1 and common Hold and Ignore connections. Verify reacquisition after rewiring. | Use an existing target slot for hold and advance instructions. Remove the second slot’s examples when only one remains. |
| [x] 20 | Interactive Panel · `controls.csx` · `interactiveprop` | Removing Button2 kept its outgoing cable. | Shrink buttons, switches and knobs independently with live controls. Remove a held control, verify receiver release and check surviving names, values and UI hit targets after reordering. | Describe only the installed buttons, knobs and switches. Match each example to a visible control and its output. |
| [x] 21 | Ranger · `sensors.csx` · `ranger` | Disabling motion left Vel X connected. | Inventory each independent Wiremod output flag and any S&Wire grouping. Exercise motion, colour, identifiers and typed trace outputs on hit and miss. Include Col RGB and SteamID. Keep unrelated active outputs and trace inputs intact. | Describe the enabled measurements and their hit and miss results. Remove velocity instructions when motion is disabled. |
| [x] 22 | Text Receiver · `entry.csx` · `textreceiver` | Deleting the second pattern left Match 2 connected. | Also detach the typed Matches 2 output. Change the first pattern without changing the count, then clear, match and trigger a pattern error. Verify retained first-slot wires and no stale second-slot events. | Use a current pattern to explain the match flag and matching text. Remove examples for deleted patterns. |
| [x] 23 | Value Bank · `constants.csx` · `value` | Value1 number → vector kept a numeric receiver. | Exercise number, vector, angle, text and inactive slots with multiple consumers. Check ValueN, local A–H and applicable aliases separately. Editing a display label or value keeps compatible wires. Retyping disconnects every old consumer. Check E2 reads of the resulting ports. | Reflect the configured label and type of each active slot. Replace the numeric wiring example when Value1 becomes a vector. |

### Gate regression at row 16

[CheckBasicGates](../Tests/logic.csx) now requires immediate removal of H. With B at 10 and the disconnected H source changed to 12, Average gives 5 until an explicit reconnection restores 11. [CheckGatePorts](../Tests/gate.csx) and [host Play](GatePorts.md#scripted-play) cover the tool path.

## Handoff

**Phase 2 complete · No remaining implementation rows.**

The [final comparison](ModePortEvidence.md#final-review) includes all three phase reruns, [remote edits and late join](ModePortEvidence.md#network-play), and pending checks. Counts and next steps below record the original sequence.

At a873c70 plus [working changes](ModePortEvidence.md), SWireTestb6c5294a93d5 passed 60080 checks on the phase rerun including Timer, Clock, Gate, Beacon Sensor and E2 (1690 signatures). Generator, static checks and git diff --check passed. All eight rows have host evidence. See the eleven-case table below.

| Row and revision | Inventory and automated checks | Scripted Play | Physical acceptance | Differences or blockers | Next implementation |
|---|---|---|---|---|---|
| 23 Value Bank · a873c70 + working changes | [Inventory and 60080 checks](ModePortEvidence.md#23-value-bank) | [Host, Q and inspector](../Tests/Play/bank.csx) | [Pending](ModePortEvidence.md#physical-procedure) | [Network check](ModePortEvidence.md#network-play) and row-specific adaptations in inventory. | Phase exit |
| 22 Text Receiver · a873c70 + working changes | [Inventory and 59732 checks](ModePortEvidence.md#22-text-receiver) | [Host, Q and inspector](../Tests/Play/receiver.csx) | [Pending](ModePortEvidence.md#physical-procedure) | [Network check](ModePortEvidence.md#network-play) and row-specific adaptations in inventory. | 23 Value Bank |
| 21 Ranger · a873c70 + working changes | [Inventory and 54659 checks](ModePortEvidence.md#21-ranger) | [Host, Q and inspector](../Tests/Play/ranger.csx) | [Pending](ModePortEvidence.md#physical-procedure) | [Network check](ModePortEvidence.md#network-play) and row-specific adaptations in inventory. | 22 Text Receiver |
| 20 Interactive Panel · a873c70 + working changes | [Inventory and 52895 checks](ModePortEvidence.md#20-interactive-panel) | [Host, Q and inspector](../Tests/Play/panel.csx) | [Pending](ModePortEvidence.md#physical-procedure) | [Network check](ModePortEvidence.md#network-play) and row-specific adaptations in inventory. | 21 Ranger |
| 19 Target Finder · a873c70 + working changes | [Inventory and 51073 checks](ModePortEvidence.md#19-target-finder) | [Host, Q and inspector](../Tests/Play/finder.csx) | [Pending](ModePortEvidence.md#physical-procedure) | [Network check](ModePortEvidence.md#network-play) and row-specific adaptations in inventory. | 20 Interactive Panel |
| 18 Radio · a873c70 + working changes | [Inventory and 49340 checks](ModePortEvidence.md#18-radio) | [Host, Q and inspector](../Tests/Play/radio.csx) | [Pending](ModePortEvidence.md#physical-procedure) | [Network check](ModePortEvidence.md#network-play) and row-specific adaptations in inventory. | 19 Target Finder |
| 17 Relay · a873c70 + working changes | [Inventory and 44537 checks](ModePortEvidence.md#17-relay) | [Host, Q and inspector](../Tests/Play/relay.csx) | [Pending](ModePortEvidence.md#physical-procedure) | [Network check](ModePortEvidence.md#network-play) and row-specific adaptations in inventory. | 18 Radio |
| 16 Gate · 21 Dec 2026 · `4d8a474` | [Inventory and results](GatePorts.md) · CheckGatePorts, CheckBasicGates, CheckGateHelp, CheckTools · 25,689 editor checks passed | [Scripted Play](GatePorts.md#scripted-play) · H held 12 before the fix, now released at both ends. Retained A, B, bend and Out fan-out. Both help views, 33 examples, HUD, late join, remote edit and Undo checked. | [Pending](GatePorts.md#physical-play-still-open) | Percent uses Value and Max. | 17 Relay |

### Eleven initial failures

All 11 were reproduced before the respective fixes. Gate uses the existing report. Rows 17–23 use active editor circuits on the working tree immediately before each change. Each row has post-change editor and scripted host evidence above.

| Cases | Regression and observed result |
|---|---|
| 1 | Gate Add → Divide removes H. Returning to Average needs a new connection. |
| 2–3 | Relay removes 2A and all B receivers. Moved 1B retains its value and wire. |
| 4–5 | Radio removes input and output 4, neutralizes the dropped line and retains Channel and Memory. |
| 6–7 | Finder removes 2-HoldTarget and output 2, including the Beacon Sensor provider. |
| 8 | Panel removes Button2 while held and clears ownership. |
| 9 | Ranger removes Vel X and retains the trace. |
| 10 | Text Receiver removes Match 2 and its capture. |
| 11 | Value Bank retyping Value1 from number to vector drops both receivers and E2 sees the new type. |

Phase 3 can reuse BeforePortEdit for committed option and link changes, BeginConfiguration and EndConfiguration for tool edits with multiple properties, and ReconcileInputs and ReconcileOutputs for cable retirement. Per-name revisions protect pending selections. Timer and E2 retain their own paths.

After each row record the revision and working tree, before/after evidence for the affected cables, retained controls, tests, physical and scripted Play observations, unresolved checks and the next row. Finish with all 11 cases accounted for and the Phase 1 suite rerun. Identify the shared hooks for option and link changes needed by Phase 3.

After 23 Value Bank, follow the [shared phase exit and final review](ComponentPorts-Plan.md#finish-one-component-before-starting-the-next). For a full run, use the [shared fresh-session prompt](ComponentPorts-Plan.md#fresh-session-prompt-for-the-full-plan).
