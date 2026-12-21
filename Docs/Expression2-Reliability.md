# Expression 2 editor · Phase 1

## Context

Start from S&Wire `3fc290e` and [Garry’s Mod Wiremod d2535e0](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua). This phase protects documents, chip revisions, selections and undo while navigating tabs and search. Shortcuts for other editing commands, compiler diagnostics, completion and workspace redesign belong to later phases.

- [File browser](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/client/wire_expression2_browser.lua#L184-L242) operates on a specific file and recursively searches filenames. [Editor tabs](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/client/text_editor/wire_expression2_editor.lua#L516-L625) each own an editor and chosen file. Save As confirms replacement. S&Wire keeps the 128-file local library, 12 tabs, idle recovery and separate Save and Upload actions.
- [Text editing](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/client/text_editor/texteditor.lua#L1515-L1617) seeds Find from selected text, edits selected lines as one block, excludes a trailing selection ending at column one and restores the selection and scroll. S&Wire uses four spaces, native undo and a docked search bar.
- [Tool](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/stools/expression2.lua) right-click downloads current source and left-click sends the active program. The [chip](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/init.lua) owns the running source. S&Wire also checks ownership, range and revision. Keep host validation, placement, ports, wires, execution, restart, pause, effects, physics and sounds unchanged. Acknowledgements must identify the submitted tab and its source even if the player switches tabs.

## Regression checks specified before implementation

| Reproduction on the baseline | Required result |
| --- | --- |
| Save a custom Adder, open the Adder example and rename it. The original disappears. | Rename and Delete require a bound file. Confirm overwrites of other files even with identical text. Preserve displaced drafts. Repeat with copies, chip tabs, recovery and local saves. |
| Save Bus/Test and search for that name. Its button vanishes. | Show matching local names alongside examples. Open the bound tab including unsaved edits. |
| Place output 55, open its linked tab, left-click a replacement outputting 99 from a local tab, then reopen. The old 55 is stamped with revision 2 and can overwrite 99. | Retrieve 99. Keep unsent changes separately and reject stale uploads. Check edits, tab switching and closed tabs during a delayed reply. |
| Select two statements and press Tab. Both become four spaces. | Tab and Shift+Tab operate on whole selected lines, preserve direction, undo in one step and never truncate at the source limit. |
| Switch away and back, or close an unrelated tab. Undo becomes unavailable. | Preserve selection, scroll and independent undo/redo while the window is open. Remove inactive fields when tabs close and release all fields on editor close. |
| Select print, press Ctrl+F and Enter twice. Search starts empty and a subsequent Enter can replace the match. | Seed the query, keep Enter navigating matches and restore code focus on Escape. Replace all must remain undoable. |

Use the detached editor tests and scripted single-player Play. Verify native control focus, text, history, selection direction and visible feedback across frames. Record physical input, restart persistence and separate-client coverage independently.

## Result on s&box 26.12.18

- The isolated project passed `python3 Tools/check.py --editor` with 21,323 checks and zero failures. [Document tests](../Tests/e2editor.csx) cover filename collisions, overwrites, changed or missing bindings, legacy recovery, undo, delayed replies, overlapping submissions and disposal. [Tool tests](../Tests/e2.csx) place a chip outputting 55, upload 66, replace it with 99 from a local tab and reopen the same chip. The linked tab now loads 99 at revision 3.
- Each linked tab tracks the source it received from the chip separately from its saved file. The editor keeps up to eight submitted snapshots per tab for the current revision. Only a matching acknowledgement can advance the revision. An older or unrecognized reply leaves the tab unchanged. Right-clicking downloads the latest source.
- Scripted single-player Play used temporary filenames and real native controls. Saving a custom Adder and renaming an Adder example left the saved file intact. The saved tab displayed `Adder.cs` and the example displayed `Adder`. A fresh document store read six tabs and two files from disk, including the unsaved changes in `Bus/Test.cs` and an unbound Adder draft.
- Play confirmed forward and reverse selection, a selection ending at column one, single-line outdent, undo of a block edit, redo after closing another tab, and the same vertical offset of 456 after switching tabs. At 16,384 characters, Tab preserved the text and selection. Indenting and searching after an emoji selected the intended lines.
- Ctrl+F took the selected `print`. Two Enter presses advanced and wrapped without changing the source. Escape returned focus to the code. Replace all and replacement with an empty string each undid in one step. A Play capture showed line 86 scrolled into view and the match highlighted while the search field retained focus.

Verification used scripted actions. Physical keyboard and mouse input, a full application restart with saved drafts, a separate network client and a packaged build remain unverified. The recovery file contains text and file identities. Native undo history lasts only while the panel is open.

## Phase boundary

Phase 1 ends here. Phase 2 starts with code editing. Preserve the per-tab fields, whole-line selection rules and one-step undo when adding editing commands. The [player guide](Expression2.md#editor) describes the controls available at this checkpoint.
