# Expression 2 editor · Phase 4 handoff

**Status** — Phase 4 is complete. See the [implementation and verification report](Expression2-IntelliSense.md) and [player guide](Expression2.md#intellisense). The original handoff below records the starting point. Phase 5 remains pending.

## Original Phase 4 request

> Implement Phase 4 only for S&Wire’s Expression 2 editor. Read AGENTS.md, Docs/Expression2-Plan.md, the three completed phase reports and Docs/Expression2-IntelliSense-Handoff.md first. Inspect original Garry’s Mod Wiremod, inventory the affected workflows and define acceptance checks before coding. Cover completion accuracy, parameter hints, overloads, F1 context help and host-aware availability. Preserve S&Wire’s C#-style language, compiler and runtime behavior, host authority and Phases 1–3. Run the full suite and verify in Play. Document results in Docs/Expression2-IntelliSense.md and update the plan and player guide. Stop before Phase 5.

## Starting point

- [Reliability](Expression2-Reliability.md) · `db26d02` — One native field per open tab owns undo, selection and scroll. Preserve file identity, recovery and chip revision tracking. Local Save and host-authorized Upload stay separate.
- [Code editing](Expression2-Editing.md) · `c301ab6` — Preserve completion priority over indentation and Enter, search focus, context menus, bracket and occurrence marks, and one-step undo.
- [Diagnostics](Expression2-Diagnostics.md) · `4af42e6` — Preserve idle validation, Ctrl+B navigation, Problems rows, underlines and fixes. Editor-only `Analyze` can recover after errors. Host `Compile` and completion’s `InspectPrefix` remain separate. A recovered program can be incomplete.
- [Earlier Reference and completion checks](Expression2-Editor.md) describe 1,690 signatures, 925 distinct call names and 23 callbacks. Recount against the current registry. Keep the searchable tree, existing descriptions, examples, live inspector and HUD layering. File browsing, tab redesign, adjustable layout and preferences belong to Phase 5.

## Where to look

Start with [Wiremod d2535e0](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua). The local reference was at `/tmp/swire-review-d2535e0` during handoff. Verify its revision if it still exists. Record the revision actually used. Paths below start under `lua/`.

| Workflow | Upstream reading | S&Wire entry points |
| --- | --- | --- |
| Suggestions and replacement | `wire/client/text_editor/texteditor.lua` 2064–2677 and 2692–2965. Trace word boundaries, filters, replacement, controls and same-name alternatives. `wire_expression2_editor.lua` 1685–1711 collects user declarations. | [completion.csx](../Assets/swire/e2/completion.csx) builds topics and choices. [compiler.csx](../Assets/swire/e2/compiler.csx) supplies scope and receiver information. [editor.csx](../Assets/swire/e2/editor.csx) owns `Complete`, `ShowChoices`, `PositionPopup`, `Accept` and `Shortcut`. |
| Context help and signatures | `texteditor.lua` 1671–1699 and 1946–1947 prefer selected text, then the word at or just left of the caret. Follow `modes/e2.lua` 191–195 into `wire/client/e2helper.lua` and `e2descriptions.lua`. Distinguish Wiremod’s suggestion details from S&Wire’s requested in-call hints. | [api.csx](../Assets/swire/e2/api.csx) defines `Resolve`, `Label`, types, costs and events. [help.csx](../Assets/swire/e2/help.csx) supplies descriptions. Trace `Browse`, `AddCall` and `AddHandler` separately from popup acceptance. |
| Host availability | `entities/gmod_wire_expression2/core/extloader.lua`, `core/init.lua` around 377–393 and `cl_init.lua` 52–96 cover loading and receiving function data. | [limits.csx](../Assets/swire/limits.csx) owns host settings. Follow `SW2Signature.Extension` through [runtime.csx](../Assets/swire/e2/runtime.csx) and [world.csx](../Assets/swire/e2/world.csx). Review [tool.csx](../Assets/swire/e2/tool.csx) for existing owner and host checks. |

## Baseline risks and proposed acceptance checks

These are cases to reproduce and refine before implementation. They have not been run as Phase 4 tests. In the examples, `|` marks the caret.

1. **Coordinates and stale choices.** `Active.Caret` comes from a native grapheme index. `Collect` uses string offsets and `Accept` passes the range back to the label. Try `/* 😀 */ PRi|ZZ(1)` inside a method. Choosing `print` should produce `print(1)` in one undoable edit. Check `SourceOffset`, `NativeOffset` and `Apply`. Exercise the 16,384-unit limit, an existing selection, two tabs with identical text and a queued click after edits or tab changes.
2. **Scope and receivers.** `Collect` combines a prefix probe with the last validated program. Try a renamed field during the 250 ms validation delay, a declaration below the caret, nested locals, a closed block and an already declared event. Verify `owner().aimP|`, `Screen.writeP|` on a Wirelink, `MathF.Si|` and an unresolved receiver. An empty receiver tag matches every string prefix. Check for unrelated suggestions. Keep strings, comments and decimals quiet.
3. **Hints and overloads.** The current popup deduplicates by name and shows the first matching signature plus a count. Topics are grouped by category. Check names shared by categories such as `vec`, scalar and vector overloads, and user methods. Try `vec(1, round(2, |), 3)`, then move outside the inner call. Check the active argument, comma handling in strings and comments, multiline edits, incomplete calls, closing parentheses and Escape. Instance syntax hides the receiver. Static calls keep all explicit arguments. Verify results against `Resolve` and the compiler. Built-in signatures store type tags. Events and user methods also have parameter names.
4. **F1 and focus.** Test selected identifiers, a caret at either end of a word, a qualified call, a member, an event and blank space. Reveal relevant Reference help even when hidden. Inspecting help must leave the draft and history untouched. Check keyboard delivery in Play, including when a suggestion, Find, the name field or Problems has focus. Preserve Ctrl+Space, Tab, Enter, Escape and Ctrl+B.
5. **Host authority.** `SWLimits.Current()` loads saved rules only on the host. A remote client’s defaults cannot establish host policy. Trace how a client can learn and refresh the actual policy. Distinguish unknown availability from disabled. Check `ext_Find`, `ext_Wire`, and the separate `ext_Holo` and `ext_Spawn` switches. Internal operations such as Math bypass the world dispatcher. Do not assume every signature has a settings key. Check completion, hints and Reference together after changing a rule and reconnecting. Preserve runtime enforcement and independent host validation. Record separate-client evidence or the precise gap.

## Verification and handback

Extend [Tests/e2.csx](../Tests/e2.csx) around `CheckExpression2Help`, `CheckExpression2Browser` and `CheckExpression2Editor`. Reuse the in-memory rule isolation in [Tests/limits.csx](../Tests/limits.csx). Keep [editing](../Tests/e2editor.csx) and [diagnostics](../Tests/e2diagnostics.csx) regressions in the full run.

```bash
python3 Tools/check.py
# Run from the project open in the editor, with Play stopped.
python3 Tools/check.py --editor "$HOME/drives/ssd1/SteamLibrary/steamapps/common/sbox"
```

Phase 3 recorded 21,449 checks with zero failures on s&box 26.12.18. This is historical evidence. Confirm the editor project, version, Play state and active log before testing. The runner watches `logs/sbox-dev.log`. Another editor can rotate that log.

Use isolated drafts for Play. Load test scripts before opening the panel because hotloading can invalidate Breen callbacks. Inspect the popup near the viewport edges, with Problems expanded, both themes, zoom and scroll. Verify keyboard and mouse interaction separately from scripted actions. Restore temporary instrumentation before the final suite. Report measured results, adaptations and unverified cases in the Phase 4 report, [player guide](Expression2.md) and [plan](Expression2-Plan.md).
