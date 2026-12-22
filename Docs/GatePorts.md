# Gate · Phase 2, row 16

## Reference and acceptance inventory

Compared against [Wiremod d2535e0ae77755695079c32d7b75c7dba528f3ce](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua). Both local reference trees were at that commit with clean Lua sources. Paths below start at `lua/`.

- `wire/stools/gates.lua`, `wire/tool_loader.lua` and `wire/wiregates.lua` provide the searchable category tree, model preview, gate limit (100) and category bans. Starts on Add, gate model, 0°, NoCollide on, parent off. Left-click places or updates, right-click copies the action, reload rotates 45°, Shift+reload unparents. Unless parenting or walking, weld to the target or freeze against the world. Register undo and cleanup.
- `entities/gmod_wire_gate.lua` rejects unknown or banned actions, suppresses input triggers during setup, adjusts both lists, clears previous state and calculates once. All actions here calculate on input changes except Random, which requests another Think after 20 ms. No use action, persistent calculation state, memory, special motion, sound, particles or action-specific animation. Subtract declares red and blue input colours but setup uses the normal port definitions.
- `entities/base_wire_entity.lua`, `wire/client/cl_wirelib.lua` and `wire/server/wirelib.lua` supply physics, model, hover outline, expression overlay, wire paths, signal propagation, unlink, duplication and restore. Preserve compatible names and release removed inputs to zero at both ends. Restore only current names after loading. The output object survives every edit.
- S&Wire uses Gate in Chips, Gates with a named action picker, blank label, housing 43, **Weld** and **Allow Weld to World** on, angle 0°. Shift places another, R rotates, Shift+R changes the housing, right-click copies settings. Mount by fixed joint or freeze. The inspector edits the same operation. No extra presets. Sandbox checks access. Validate settings and category before mutating a live circuit. Host fixed steps emit floats, including Random. Nonfinite results become zero. S&Wire retains the ±7 rounding limit (Wiremod uses ±50), integer casts for bit operations, and optional **Wirelink** after **Out**. Multi Gate remains a separate device with A–H and Choice.

All 33 actions have one numeric **Out**. Each input is numeric and defaults to 0. **Eight** means A, B, C, D, E, F, G, H in order. **Pair** means A, B. Eight-input actions compact connected letters, count a wired zero and pad to two operands with zero. Percent also compacts to two, so either wire alone gives zero. Logic counts positive numbers. Comparisons and logic return 1 for true and 0 otherwise.

| Source under `wire/gates/` | Action and Wiremod key | Inputs | Rule and sample |
|---|---|---|---|
| arithmetic.lua | Add `+` | Eight | Sum, 2 and 3 give 5 |
| | Subtract `-` | Pair | A minus B, 2 and 3 give −1 |
| | Multiply `*` | Eight | Product, 2 and 3 give 6 |
| | Divide `/` | Pair | A / B, 6 and 3 give 2. Absolute divisor below 0.0001 gives 0 |
| | Modulo `%` | Pair | Remainder, 7 and 3 give 1. Zero divisor gives 0 |
| | Power `pow` | Pair | A raised to B, 2 and 3 give 8 |
| | Round `round` | Pair | Round A to B decimal places, 2.56 and 1 give 2.6 |
| | Percent `Percent` | Value, Max | 100 × Value / Max, 3 and 4 give 75. Same guard as Divide |
| | And Add `and/add` | Pair | Sum only if both positive, 2 and 3 give 5 |
| | Average `Average` | Eight | Mean, 2 and 3 give 2.5 |
| | Random `rand` | Pair | Uniform sample between endpoints, 2 and 3 bound the result |
| selection.lua | Min `min`, Max `max` | Eight | Smallest and largest, 2 and 3 give 2 and 3 respectively |
| logic.lua | AND `and`, NAND `nand` | Eight | All high and its inverse, 2 and 3 give 1 and 0 |
| | OR `or`, NOR `nor` | Eight | Any high and its inverse, 2 and 3 give 1 and 0 |
| | XOR `xor`, XNOR `xnor` | Eight | Odd and even high count, 2 and 3 give 0 and 1 |
| comparison.lua | Equal `=`, Not Equal `!=` | Pair | Absolute difference below 0.001 and its inverse, 2 and 3 give 0 and 1 |
| | Less `<`, Greater `>`, Less Or Equal `<=`, Greater Or Equal `>=` | Pair | Ordered comparison, 2 and 3 give 1, 0, 1, 0 |
| bitwise.lua | Bit And `band`, Bit Or `bor`, Bit Xor `bxor` | Pair | Intersection, union and differing bits, 2 and 3 give 2, 3, 1 |
| | Shift Left `bshl`, Shift Right `bshr` | Pair | Shift A by B bits, logical right. 6 and 1 give 12 and 3 |
| trig.lua | Atan2 `atan2` | Pair | Direction of (B,A), 1 and 0 give π/2 radians |
| | Angle Difference `angdiff`, Angle Difference Degrees `angdiff_d` | Pair | Shortest signed A minus B, 2 and 3 give −1 radian, 10 and 350 give 20 degrees |

## Checks defined before implementation

- Reproduce Add → Divide with B = 10 and H = 20 using the real prefab and tool. Drive H to 12 while hidden. Require immediate detach, Average = 5 and 11 only after explicit reconnection. Repeat via direct edits.
- Check every action's exact names, order, directions, types, example and result. Exercise all nine layout pairs, copy, rejected and rapid edits, feedback, bent high and wired zero, two Out receivers, source removal, saved links, Wirelink and Multi Gate. Percent uses distinct names with no A/B alias. Old A/B wires on saved Percent gates need rewiring.
- Check both open help views, including Add → Multiply, tabs, collapse, and both directions of the exact pin comparison. Check fixed aim, delayed requests, pending bends and multi-selection. Inspect real HUD, cables, results and undo in isolated Play via tool and inspector. Record scripted, physical, remote and late join evidence separately.

## Results · 21 December 2026

At `c2bdb88217ffd8a5cae7f536dd155842c55de392`, the isolated editor and host Play both reproduced the same failure on the Gate prefab. Add with B = 10 and H = 20 gave 30. After a Divide tool update, H still had a cable, its source still listed a receiver and changing the source to 12 set hidden H to 12. Average then gave 11. Percent still listed A and B.

The committed Operation setter now uses Clock’s `SWCable.ReconcileInputs` only when the layout changes. It clears direct writes to retired operands, preserves the existing Out object and tracks retired names for delayed requests. The placement path validates the whole settings payload and category before applying any property. UI previews and copying change only the tool. A missing input on an old saved Gate is discarded after the endpoints are active. No new output type or layout is needed for Gate.

- [CheckGatePorts](../Tests/gate.csx) covers all nine layout pairs, tool updates, copy, held values, bends, colour, width, wired zero, feedback, fan-out, direct writes, invalid settings, category restrictions, E2 port discovery, removal and in-memory serialization. [CheckBasicGates](../Tests/logic.csx) also exercises direct operation changes and the independent Multi Gate connection.
- [CheckGateHelp](../Tests/guide.csx) exercises the open Q and inspector views, examples and results across all 33 operations, exact input and output lists, collapse and optional Wirelink. [CheckTools](../Tests/tools.csx) checks the focused HUD, selection, stale multi-select, bends, delayed requests, new connections and placement.

With Play stopped, the final isolated editor run passed **25,689 checks, 0 failures** (`SWireTest6ffc8a8b4023`, 143 placement tools and 1,690 E2 signatures). This includes Timer, Clock, a held Out feeding a Counter without a second edge, and a live Wirelink surviving layout edits. Ran `python3 Tools/check.py --editor "$HOME/drives/ssd1/SteamLibrary/steamapps/common/sbox"`, `python3 Tools/build_devices.py --check`, `python3 Tools/check.py` and `git diff --check`.

### Scripted Play

The isolated Linux editor ran `swire_testing` on s&box 26.12.18. Scripts used the player’s toolgun, mounted Value, Gate, Screen and Indicator prefabs, Wiring Tool and the inspector’s Operation dropdown callback. Camera captures and both process logs supplied the evidence. Temporary menu probes needed new callbacks after hot reload. The screenshots predate the final receiver refresh on Undo.

| Check | Observation |
|---|---|
| Q and the placed Gate | [Q showed Multiply](gate-q.png). Previewing all 33 choices with Setup open left the placed Percent reading 75. In a separate Add → Multiply tool edit with 2 and 3, the Screen and Indicator inputs both changed from 5 to 6. Four cables remained, including the bent A. |
| Inspector and HUD | Cycled all 33 dropdown choices with Inputs open and drove the samples above. Both receivers matched Out, including 1.5707964 radians for Atan2 and a Random sample of 2.7367828. [Percent in the inspector](gate-inspector.png) shows Value and Max alongside the focused HUD. Switching from Divide removed both input wires and left two Out receivers. Wiring 3 and 4 gave 75. Cycled Out and optional Wirelink. The latter was marked incompatible with the numeric Screen input. |
| Tool and line removal | Add with A, B and H showed five lines. Divide removed H’s line and kept the bend, A, B and both Out cables. The separate B = 10 and H = 20 test dropped from four lines to three. With the old source changed to 12, H stayed zero and its source showed no receiver. Average gave 5. Reconnecting H restored 11 and four lines. |
| Two local processes | A late join after Add → Divide showed A, B, revision 1 for H, one bend and four lines on both peers. A remote Average edit restored no H wire. Rewiring H and remotely selecting Divide changed both peers from five lines to four and advanced the revision to 2. |
| Undo | Initial Undo left two invisible receiver cables on the client. The host now refreshes surviving receivers when a Gate endpoint disappears. On a fresh two-process run after that change, remote Divide left four cables and one bend on each peer. Undo left zero Gates, cables, lines and Value source connections on both peers. |

### Physical Play still open

No physical keyboard or mouse session was available. In Q, keep **How it works** open while selecting Add and Multiply. Wire 2 and 3 with a bend on A, display Out, and verify 5 then 6. Add H, update to Divide via the tool and watch H’s line disappear. Use the context dropdown for Percent, scroll both HUD columns, wire Value = 3 and Max = 4 and confirm 75. Return to Average, verify removed cables stay gone, reconnect H and undo. Record physical observations in the [Phase 2 handoff](ComponentPorts-Phase2.md#handoff) when available. Multiplayer used one machine. A full application restart with a saved world remains untested.
