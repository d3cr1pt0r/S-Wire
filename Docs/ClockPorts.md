# Clock · Phase 1, row 01

## Inventory and acceptance criteria

Compared with [wiremod/wire d2535e0](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua) at d2535e0ae77755695079c32d7b75c7dba528f3ce. The checkout had no tracked changes. Two untracked root files, `plan.txt` and `review.py`, were outside Lua.

- `wire/stools/gates.lua`, `wire/tool_loader.lua` and `wire/wiregates.lua` provide the searchable gate tree, category bans, preview, model picker, placement and copy. The generic tool starts on Add, gate model, 100 gate limit, NoCollide on, parent off, angle 0°. Left-click places or updates, right-click copies the action, reload rotates 45°, Shift+reload unparents. Unless parenting or walking, the tool welds or freezes on world. Spawn registers undo and cleanup.
- `entities/gmod_wire_gate.lua` and `wire/gates/time.lua` define the three timed actions below. Setup rejects unknown or banned actions, adjusts ports, resets time and calculates once. Think schedules another evaluation after 0.02 s, using elapsed game time. Input changes alone do not emit. Run > 0 advances, otherwise pause at the low output without losing elapsed time. Reset > 0 wins, clears elapsed and holds low. No memory, use action, special physics, waveform animation, sound or particle effect.
- `entities/base_wire_entity.lua`, `wire/client/cl_wirelib.lua` and `wire/server/wirelib.lua` supply the model, hover outline and tip, beams, normal numeric zero defaults, change propagation, detach, dupe paths and restore. Removing an input clears the beam, source membership and signal. Surviving wires follow names across reordered rows. The Saw overlay label has fewer arguments than its operation. Use the actual operation for timing.

All rows take numbers in this order and produce one numeric **Out**. S&Wire optionally appends the **Wirelink** reference. All durations use seconds.

| S&Wire wave | Input order | Behaviour and expected samples |
|---|---|---|
| Square · squarepulse | Run, Reset, PulseTime, GapTime, Min, Max | Max through the high endpoint, Min afterwards. Reset elapsed at the gap endpoint. With both times 0.25, steps of 0.125 give high, high, low, low. |
| Pulse · pulser | Run, Reset, TickTime | High for one update when elapsed reaches TickTime. Subtract one interval. At 0.5 with steps of 0.125 the fourth sample is high. A wired zero fires every update. Upstream levels are 0 and 1. |
| Saw · sawpulse | Run, Reset, SlopeRaiseTime, PulseTime, SlopeDescendTime, GapTime, Min, Max | Clamp durations to nonnegative, wrap their sum, interpolate rise, hold high, interpolate fall, hold low. At 0.25 each with steps of 0.125 expect 0.5, 1, 1, 1, 0.5, 0, 0, 0. |
| Triangle · local | Run, Reset, Period, Min, Max | Linear up and down. With Period 1 expect 0.5, 1, 0.5, 0 at quarter cycles. |
| Sine · local | Run, Reset, Period, Min, Max | Start at midpoint rising. With Period 1 expect 1, 0.5, 0, 0.5 at quarter cycles. |

### S&Wire choices

`catalog.csx`, `time/tools.csx`, `time.csx`, `placement.csx` and `Tools/build_devices.py` give Clock a separate Chips, Gates entry with five named Wave choices and no separate presets. Start on Square, blank label, default time housing (3), **Weld** and **Allow Weld to World** on, angle 0°. The standard tool attaches by fixed joint or freezes the case, Shift places another, R rotates, Shift+R changes the model and right-click copies all settings. The Counting Board uses the same Clock. Sandbox checks tool access before placement and inspector access before changing a property.

Keep Free Running on unless Run is driven, Seconds 1, Duty 0.5 (Square only), configured Min 0 and Max 1 including Pulse. The three upstream waves lose the old combined Period input. Without explicit timing use Seconds for the cycle, Duty for the high fraction of Square, one high update on Pulse wrap and a rising ramp for Saw. Triangle and Sine accept positive Period over Seconds. Bound fallback periods to two fixed steps through 86400 s. Explicit stage wires replace the fallback even when zero. Missing stages default to zero and zero total time stays low. Preserve the local nonnegative stage clamp. S&Wire emits on host fixed steps. Restart phase on wave changes only, keep compatible signals and preserve phase on same-wave settings edits.

### Tests to run

- `CheckClock` verifies prefab defaults, tool updates, copy and preview isolation, invalid edits, exact active names/types/order, all directed transitions, actual samples above, high Run, held and wired-zero Reset, fallback values, same-mode continuity, feedback, two Out receivers, bend appearance and both ends of removed cables. Check rapid edits, restoration without resurrection, explicit rewiring, loaded connections and removal. Retest `CheckTimer` and `CheckCountingBoard`.
- Wiring Tool tests keep focus through edits, cancel an invalid multi-selection including bends, keep a compatible choice and reject stale requests. Help tests compare Q and inspector against each independent list, including Triangle → Sine, examples, result, current tab, collapsed state and Wirelink.
- In isolated Play use the real tool and prefab, visible sources and receivers. Watch the HUD, help, lines, signals and cadence through Saw → Square → Pulse and back, try every example and edit both ways. Check undo, reloading, remote edits, replication and late join. Separate scripted from physical observations.

## Results · 21 December 2026

At `8eede9b0c633c46592f7d5ef20209893886c0eb9` the real prefab exposed all ten inputs on Saw, Square and Pulse. The slope cable stayed registered on the source through both edits. The initial regression run reported 271 failures (`SWireTest4b2011e9f206`). A malformed Seconds value could also leave a partially applied Wave change. Clock now checks settings before applying them.

The isolated Linux editor run with Play stopped passed **24,929 checks, 0 failures** (`SWireTestdbce8a5e16f3`). The generator check, static checks and `git diff --check` passed. The suite exercised 143 placement tools and 1,690 E2 signatures, including the Timer, Counting Board, generic Gate and E2 controls.

- [Clock tests](../Tests/clock.csx) cover all 25 wave pairs, both cable ends, bent Run, zero Reset, two receivers, phase, feedback, invalid settings, sample values and explicit zero writes. The Port Inspector example rescans on Use after changing the same device. The serialization test clones, serializes, destroys and deserializes a circuit in memory. Period reconnects to Sine and the previously removed Saw slope stays gone. A full application restart with a saved world was not tested.
- [Wiring Tool tests](../Tests/tools.csx) check the fixed-aim HUD, a delayed connection request after switching back and a fresh request to the same input. [Help tests](../Tests/guide.csx) compare both views and check settings, examples, result text, updates with identical ports and optional Wirelink.
- The host reconciles only incoming Clock cables on a wave edit. It keeps matching cables and the existing Out object. No Clock wave changes a pin's declared type or removes an output. Output cleanup and other components remain outside this row.

### Scripted Play

In an isolated `swire_testing` session on s&box 26.12.18, scripts drove the placement tool, Wiring Tool and inspector. The editor camera and host/client logs supplied the observations below. The screenshots record the UI during development. A later change added the stale request check and was exercised in the two-client run.

| Check | Observation |
|---|---|
| Q and inspector | Cycled all five choices with Inputs open. [Q showed Saw](clock-q.png) and preview changes left the placed Saw alone. [Inspector and HUD showed Pulse together](clock-inspector.png). The inspector originally left the HUD stale and showed a numeric housing field. After correction the columns followed the edit and housing selection stayed in Q. Cycled Out and optional Wirelink. |
| Saw → Square by tool | One-second rise and fall drove Indicator and Screen. Adding high and gap times and switching to Square removed both slopes and their lines, leaving six cables. Driving the old source again had no effect. Bent Run, wired-zero Reset, both holds and two Out consumers stayed connected. |
| Square → Pulse by inspector | At 50 Hz the 0.25/0.75 example initially took 1.02 s. After correcting accumulation the cycle took 50 steps, 12 high and 38 low. Pulse removed both holds and left four cables. TickTime 0.5 produced 0.02 s highs every 0.5 s, with Counter connected. |
| Triangle and Sine | With Period 2, Triangle gave 0.8 at 0.8 s, 0.7 at 1.3 s and 0.2 at 1.8 s. With Period 4, Sine gave 0.9455 at 1.3 s and 0.0245 at 2.8 s. A separate [Oscilloscope run](clock-scope.png) showed the curve and matching Y and Out values. |
| Restore and undo | Returning to Saw required fresh slope wires. Undo removed the Clock and left zero cables, wire lines and source connections in the test circuit. |
| Second local client | Joined after Saw → Square. Both peers showed six inputs, six lines, six cables, one Run bend and slope revision 1. Host Pulse left four lines. Remote Saw restored no links. Rewiring both slopes brought the count to six. Remote Square left Run, Reset and both receiver A cables on both peers, with slope revision 2. |

### Physical Play still open

The session allowed scripted interactions only. On a keyboard and mouse, keep **How it works** open in Q and change Wave, place Saw and wire the example with a bend on Run. Use the tool for Square and the context inspector for Pulse. Check scrolling through both HUD columns, line removal and the live example results without reopening help. Switch back, rewire a slope and undo. Record physical observations in the [Phase 1 handoff](ComponentPorts-Phase1.md#handoff) when available. Multiplayer evidence is from two processes on one machine.
