# Mode-dependent wiring in S&Wire

**In progress · 21 December 2026.** Starting point `8eede9b0c633c46592f7d5ef20209893886c0eb9`. Keep the three reviewed groups intact. Implement one component at a time and stop at the end of the requested phase.

| Phase | Scope | First component | Status |
|---|---|---|---|
| [1 · Separate combined ports](ComponentPorts-Phase1.md) | 15 components with a combined set of ports | Clock | [01 implemented, physical Play pending](ComponentPorts-Phase1.md#handoff) |
| [2 · Remove stale connections](ComponentPorts-Phase2.md) | 8 components whose ports already change | Gate | [16 implemented, physical Play pending](ComponentPorts-Phase2.md#handoff) |
| [3 · Add missing Wiremod options](ComponentPorts-Phase3.md) | 7 components with configuration or link-dependent ports | Beacon Sensor | [24 implemented, physical Play pending](ComponentPorts-Phase3.md#handoff) |

Timer is the working input-only example and a regression control. Preserve the Expression 2 chip, optional Wirelink, screen settings and existing S&Wire adaptations. Groups 4 and 5, new gate families and changes to unrelated components are outside this plan. Adding an option includes the behavior that makes its ports work.

## Starting or resuming a phase

Read [AGENTS.md](../AGENTS.md), this page and the requested phase file. Check `git status --short --branch` and `git rev-parse HEAD`. Read the previous phase's handoff, then open only the current component's sources, tests and evidence. The first unchecked row is the next task unless a handoff records work in progress. No earlier chat, temporary checkout, editor process or external report is required.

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
4. **Verify in Play.** Use an isolated copy with the exact current sources. Place the real prefab, wire a visible source and receiver using the Wiring Tool, and edit via tool and inspector. Cycle both HUD columns, compare help, watch the line disappear, operate the original source again and rewire the restored port. Check output fan-out and a surviving bent wire. Inspect relevant visuals, movement and audio. Test host, remote edits, replication and late join where applicable. Log scripted and physical checks separately.
5. **Record and checkpoint.** Append a short entry to the active phase file with evidence links or test names. Keep detailed matrices beside the tests or in a focused component report. Update [ComponentParity.md](ComponentParity.md) and player-facing docs where affected. Fix failures before proceeding. Keep blocked checks explicit and leave incomplete rows open. Update the handoff after each component and before any break.

Run the following checks after each component. Use the editor command with the tested project open and Play stopped. Repeat the full suite at phase end and check earlier phases for regressions.

```sh
python3 Tools/build_devices.py --check
python3 Tools/check.py
python3 Tools/check.py --editor "$HOME/drives/ssd1/SteamLibrary/steamapps/common/sbox"
git diff --check
```

**Phase exit.** Reconcile checked rows with the evidence. Report verified matches, adaptations, remaining gaps, exact checks run and unverified environments separately. Update the status table above. Record the current revision, any uncommitted changes, shared API decisions and the next row in the phase handoff. Stop before starting another phase.

### Checkpoint format

Use one short entry per component. Keep the latest resume point at the top of the phase handoff. If Play is blocked, record the exact missing check and leave the row open. Resume there before starting another component.

| Row and revision | Inventory and automated checks | Play evidence | Differences or blockers | Next action |
|---|---|---|---|---|
| ID, name, HEAD and pending files | Paths and test results | Transition, cables at both ends, HUD, “How it works” in Q and inspector, example result, host and client | Adaptations, failures, unverified cases | First unfinished check or next row |
