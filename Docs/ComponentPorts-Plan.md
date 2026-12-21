# Mode-dependent wiring in S&Wire

**30 of 30 implemented · 21 December 2026.** Original baseline `8eede9b0c633c46592f7d5ef20209893886c0eb9`. The [final review](ModePortEvidence.md#final-review) compares the inventories, adaptations, tests and remaining gaps. Physical acceptance remains pending for all 30.

| Phase | Implemented | Evidence |
|---|---|---|
| [1 · Separate combined ports](ComponentPorts-Phase1.md) | 15 of 15 | [01–15 handoff](ComponentPorts-Phase1.md#handoff) |
| [2 · Remove stale connections](ComponentPorts-Phase2.md) | 8 of 8 | [16–23 handoff](ComponentPorts-Phase2.md#handoff) and [11 original failures](ComponentPorts-Phase2.md#eleven-initial-failures) |
| [3 · Add missing Wiremod options](ComponentPorts-Phase3.md) | 7 of 7 | [24–30 handoff](ComponentPorts-Phase3.md#handoff) |

Timer is the working input-only example and a regression control. Preserve the Expression 2 chip, optional Wirelink, screen settings and existing S&Wire adaptations. Groups 4 and 5, new gate families and changes to unrelated components are outside this plan. Adding an option includes the behavior that makes its ports work.

## Implementation and physical acceptance

**An unavailable physical keyboard and mouse session never blocks the next component, the next phase or the final review.** Keep two separate records for every row.

- **Implementation** uses the phase checklist. Mark `[x]` after completing the inventory, implementation, player guidance, automated checks and scripted in-game Play checks below, fixing functional failures and recording evidence. Continue immediately with the next unchecked row in scope. A checkpoint is a progress record. It requires no user confirmation.
- **Physical acceptance** uses the phase handoff. Record pending, passed or failed with a link to the manual steps or observations. Keep unavailable checks pending even after checking the implementation box. Scripted actions, screenshots and simulated input count as scripted evidence only. Report other untested environments separately. Never claim a manual check passed without direct evidence.

A functional failure found by **any** method must be fixed and retested before advancing. Reopen an affected row if a regression appears later. If an automated check or scripted Play cannot run, troubleshoot the environment and retry. A skipped run cannot pass. If a genuine blocker remains, keep the implementation unchecked, document the exact blocker and resume step, and complete any independent work on that component. Missing physical input alone is never such a blocker.

## Starting or resuming work

Read [AGENTS.md](../AGENTS.md), this page and the phase files in scope, including their handoffs. Check `git status --short --branch` and `git rev-parse HEAD`. Resume any unfinished implementation first, otherwise take the earliest unchecked row in scope. Use checked rows as regression controls. Open the current component's sources, tests and evidence before editing. No earlier chat, temporary checkout, editor process or external report is required.

For a full run, follow Phases 1 → 2 → 3 in checklist order. No implementation rows remain. Follow the [manual procedure](ModePortEvidence.md#physical-procedure) when physical input is available. Update the table and resume point after each row. If the user explicitly requests a single phase, finish all remaining rows of that phase and report its handoff.

Use the [original Wiremod revision d2535e0ae77755695079c32d7b75c7dba528f3ce](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua). Verify the revision and any local changes before using a checkout. Upstream paths start at `lua/` unless stated otherwise. The phase tables give starting points for investigation, with examples to test. Record a complete operation and port inventory for the current component before editing code.

## Connection rules shared by all three phases

The reference is [AdjustSpecialInputs, AdjustSpecialOutputs and DisconnectOutput](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/server/wirelib.lua#L371-L501), [Wire_Unlink](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/server/wirelib.lua#L747-L784) and [Link_Clear](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/server/wirelib.lua#L887-L890). Some entities recreate port lists. Use their actual names, types and defaults and apply the requested connection preservation rule throughout.

| Edit | Required result |
|---|---|
| Same direction, internal name and declared type, still compatible | Keep the original cable, live signal, routing, bends, colour and width. A new row index, caption or display label alone changes no connections. |
| Removed input or changed input type | Detach the incoming cable from both devices. Release the old input through its original binding, including held values and references. |
| Removed output or changed output type | Detach **every** receiver, including receivers on other objects. Leave other outputs and their consumers alone. |
| New port or switch back | Use the mode's documented default. Removed cables stay removed. Reject stale connection requests. |

Wiremod defers a retyped input's clear via `timer.Simple(0)`. Preserve the observable reset and unlink result within the host's edit. A changed declared type breaks the old link even if a fresh connection could use a conversion. Keep any deliberate legacy name mapping explicit, one-to-one and tested.

### Implementation boundaries

- **Device.** Derive ordered inputs and outputs from the committed configuration in [core.csx](../Assets/swire/core.csx) and [ports.csx](../Assets/swire/ports.csx). Publish a layout change for every relevant mode, count, type or link change. Keep enumeration side-effect free. Use the same definitions for delivery, HUD, help, debugger and E2 port access. Reset only the state that the operation change requires.
- **Host.** At an accepted edit, compare the previous binding with the final configuration once. Cover [placement updates](../Assets/swire/placement.csx), context edits and link changes. Avoid unlinking during previews, copying settings, partially applied presets or incomplete deserialization. Resolve existing saved connections after both endpoints are ready. Verify a rejected edit leaves the circuit untouched.
- **Cables.** Build on [SWCable](../Assets/swire/cable.csx) and [Timer](../Assets/swire/time.csx). Snapshot affected cables before mutating them. They live on receivers. Include outgoing typed references and indexed helpers that never enter numeric `SWOutput.Connections`. Deduplicate feedback cables. Use normal detach and release, clear line renderers and helpers, and refresh affected network objects. Avoid a blanket `Rebind()` that would momentarily zero unchanged inputs or generate edges. If a surviving port moves slots, update its binding without losing its value. Do work on edits, never scan the scene on each tick.
- **Scope.** Introduce shared code with the first component that needs it. Opt in only the current component. Preserve the old behavior for pending rows until each is tested. Keep [E2's separate rebind path](../Assets/swire/e2/chip.csx) intact.
- **Player UI.** Check [wiring.csx](../Assets/swire/wiring.csx), [porthud.csx](../Assets/swire/porthud.csx), [guide.csx](../Assets/swire/guide.csx) and [tab.csx](../Assets/swire/tab.csx). Update while still aimed and while help is open. Revalidate selected inputs, pending bends and output choices, including multi-select. Cancel an invalid selection safely. Keep both Q and inspector help in sync. Use named choices, describe defaults and explain which wires an update removes. Edit generator inputs in [build_devices.py](../Tools/build_devices.py) and the device sources, then regenerate affected assets.

## Mode-specific “How it works”

Every component in all three phases needs a guide for its selected mode. Include this work in each component's implementation and Play checks. The last column of each phase checklist gives one example to verify. Cover every supported operation and every configuration that changes the instructions, even when the ports stay identical.

- **Show the selected configuration.** In Q, use the placement tool's current choices and preset. In the context inspector, use the inspected device's effective settings and links. The same configuration should give the same guidance in both places. Previewing a different mode must leave the placed device and its cables untouched.
- **Explain what the player can do now.** Name the mode in the summary, explain its behavior and give a working “Try it” example with an expected result. Tailor Setup, Inputs, Outputs and Memory to that mode. Use the actual HUD names and explain applicable defaults, units, timing, types and effects. Omit inactive rows, empty tabs and instructions that require unavailable controls. Explain which connections survive an update and which need rewiring.
- **Refresh while open.** Extend [SWGuide.Build](../Assets/swire/guide.csx) and [SWHelp.Tick](../Assets/swire/tab.csx) to follow relevant operation, preset, option, count, label, type and link changes. A port list alone cannot distinguish Add from Multiply. Rebuild only when relevant guide content changes. Keep the current tab if available, otherwise return to Setup. Preserve the collapsed state.
- **Test the content.** Extend [Tests/guide.csx](../Tests/guide.csx) for each row. Check that every active pin is described once in the correct direction and that every listed pin is active. Assert mode-specific summaries, examples and result descriptions, including transitions with identical pins. Update [ComponentHelp.md](ComponentHelp.md) with the verified behavior.
- **Verify in Play.** Keep “How it works” open while switching modes and back in Q and on a placed device. Check the text and tabs without reopening, follow the example, and compare the actual result, HUD and cables with the guide. Include any automatic changes such as linking a Holo Grid. Record both views before checking off the component.

## Finish one component before starting the next

1. **Read and inventory.** Read the full tool and entity, client and server paths, base classes, helpers and effects. Record exact paths and revision, every mode's ordered port names, types, defaults and state transitions. Trace placement, presets, copy, update, interactions, timing, physics, effects, sound and cleanup. Mark intentional differences and inapplicable cases.
2. **Define tests first.** Map each inventory item to an expected result and an automated or Play check. Reproduce the current fault. Keep expected lists independent of production declarations. Assert exact membership, order, type and direction, including zero-port sides and absence of obsolete help rows.
3. **Implement and test.** Exercise fresh placement, same-mode updates and both directions of every distinct layout change. Test shared high and wired-zero signals, several receivers, type changes, held controls, rapid edits, copy, undo, removal and save/reload. Assert both endpoints, actual values, cable identity, no duplicate pulses or helpers, and no resurrection. Cover applicable cases in [Tests](../Tests) and register new checks in [Tools/check.py](../Tools/check.py).
4. **Verify in scripted Play.** Use an isolated copy with the exact current sources. Place the real prefab, wire a visible source and receiver using the Wiring Tool, and edit via tool and inspector. Cycle both HUD columns, compare help, watch the line disappear, operate the original source again and rewire the restored port. Check output fan-out and a surviving bent wire. Inspect relevant visuals, movement and audio. Test host, remote edits, replication and late join where applicable. Log scripted and physical checks separately.
5. **Record and checkpoint.** Append a short entry to the active phase file with evidence links or test names. Keep detailed matrices beside the tests or in a focused component report. Update [ComponentParity.md](ComponentParity.md) and player-facing docs where affected. Apply the [implementation and physical acceptance rules](#implementation-and-physical-acceptance). Update the checklist, status table and handoff after each component and before any break. Continue within the same session while work remains in scope.

Run the following checks after each component. Use the editor command with the tested project open and Play stopped. Repeat the full suite at phase end and check earlier phases for regressions.

```sh
python3 Tools/build_devices.py --check
python3 Tools/check.py
python3 Tools/check.py --editor "$HOME/drives/ssd1/SteamLibrary/steamapps/common/sbox"
git diff --check
```

**Phase exit.** Reconcile checked rows with their evidence. Record the current revision, pending files, shared API decisions, regression results and next implementation row. Continue into the next requested phase automatically.

**Final review.** After row 30 rerun the full suite across all three phases, including Timer and E2. Account for all 11 original Phase 2 faults and compare all 30 components with their inventories. Fix and retest regressions. Report implementation counts, verified matches, adaptations, known gaps, exact checks run, scripted Play evidence and untested environments. List pending physical checks separately with links to their steps. Report implementation completion and physical acceptance independently.

### Checkpoint format

Keep the latest resume point at the top of each phase handoff. Preserve one short entry per component and link to detailed reports. When a physical check is performed later, update its evidence and status.

| Row and revision | Inventory and automated checks | Scripted Play | Physical acceptance | Differences or blockers | Next implementation |
|---|---|---|---|---|---|
| ID, name, HEAD and pending files | Paths and test results | Transition, both endpoints, HUD, Q and inspector help, example result, host and client | Pending, passed or failed with evidence link | Adaptations, failures, unverified cases | Unfinished work or next row |

## Fresh-session prompt for the full plan

```text
Implement all remaining rows of Docs/ComponentPorts-Plan.md across Phases 1, 2 and 3. Read AGENTS.md, the shared plan and all three phase checklists and handoffs. Check the worktree and resume at the earliest unfinished implementation. Work one component at a time through row 30 and the final review.

Start with the earliest remaining unchecked row. Complete 02–15, 17–23 and 25–30 in order. Keep 01 Clock, 16 Gate and 24 Beacon Sensor as regression controls. If the checklists have advanced, use their latest status.

For each row, follow the pinned Wiremod source, inventory behavior and define tests before coding. Implement all modes, wiring, HUD and live “How it works” in Q and the inspector. Run the required automated checks and scripted Play, fix and retest failures, record evidence, update the checklist and handoff, then continue immediately. Do not pause for approval between components or phases.

Track physical keyboard and mouse acceptance separately. If unavailable, record the exact manual steps as pending and keep going. Never count skipped checks as passed. Finish with the full regression suite and a report covering all 30 rows, all 11 original Phase 2 faults and outstanding manual checks.
```
