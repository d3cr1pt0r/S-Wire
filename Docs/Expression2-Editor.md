# Expression 2 editor checks

## Baseline and scope

The reference is [Wiremod d2535e0](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/client). In that tree, `e2helper.lua` lists signatures, costs, constants and events and shows help on selection. `e2descriptions.lua` supplies call help. In `text_editor/texteditor.lua`, completion examines the current word, skips comments and strings, includes program symbols, shows details and replaces the word without repeating existing parentheses. `text_editor/wire_expression2_editor.lua` integrates help and completion controls.

S&Wire uses its own typed chip language and host callbacks. The original sidebar paged through the registry in batches of 40. Ctrl+Space replaced the sidebar and Tab appended a suffix. The compiler recognized events separately. The editor ScreenPanel used layer 80 while the Sandbox HUD in `addons/sandbox/Assets/scenes/system.scene` uses 100. This change concerns local authoring and display only. Ports, tool actions, placement, physics, effects, host execution and the document format should stay the same.

## Acceptance checks

- Compare every registry key, argument list, return type and cost before and after the change. Every signature must be reachable in its category with a description, including generated typed families, overloaded names and object methods. Check that the alias shown for a static call compiles.
- Compile each event declaration with named parameters and with empty parentheses. Reject unknown events, incorrect parameters and calls to handlers. Check the first-step, tick and timer descriptions against the host dispatch order.
- In the editor, expand and collapse categories, inspect overloads, search by name, type and description, clear the filter and insert from help. Inspecting help should leave the draft alone.
- Type a partial call in an unfinished program. Exercise automatic and manual suggestions, member filtering, event declarations, keyboard navigation, acceptance, Escape, undo, tab changes and existing parentheses. Check comments, strings and normal indentation. Run the existing examples, validation, file and tool checks.
- In Play, open Expression 2 over the health and tool panels. Check the stacking, caret popup near the edges, click targets and focus. Close the editor and confirm that game controls return. Keep native input and visual evidence separate from detached panel tests.

## Verification on s&box 26.12.18

An isolated copy of the project passed `python3 Tools/check.py --editor` with 12,550 checks. The tree contained all 1,690 registered signatures across 925 distinct call names. Each displayed spelling compiled to its intended registry entry. All 23 callbacks compiled with their declared parameters and with empty parentheses. Comparing the registry before and after the edit showed the same call names, arguments, return types and costs. The generated guide reads its descriptions and event declarations from the same sources as the editor.

In local Play, a temporary test drove the Expression 2 tool, native text entry, shortcut handlers and panel actions. Typing `Display.egpBo` offered two matches. Down and Enter inserted `egpBoxOutline(`, undo restored the prefix and choosing a suggestion inside `PRiZZ(1)` produced `print(1)`. The popup moved above the caret near the bottom-right corner. Escape dismissed it. Closing released the tool's mouse capture and reopening worked. The [1522 × 902 Play capture](expression2-editor.png) shows the editor covering the Sandbox HUD, event help and a member completion with the receiver omitted.

The test used scripted input. Physical keyboard and mouse interaction, a second player and a packaged build were not verified. During development, hotloading a test script while the panel was open invalidated existing Breen button callbacks. Reopening the editor with the scripts loaded restored the buttons. The final Play run exercised the panel across frames without reloading scripts.
