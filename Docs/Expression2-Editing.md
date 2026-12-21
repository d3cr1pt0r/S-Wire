# Expression 2 editor · Phase 2

See the [five-phase plan](Expression2-Plan.md) and [Phase 1 contract](Expression2-Reliability.md). The starting tree was clean at db26d02. Use [Garry’s Mod Wiremod d2535e0ae77755695079c32d7b75c7dba528f3ce](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/client/text_editor). Paths below are relative to that directory.

## Behavior inventory and acceptance checks before implementation

| Reference | Expected behavior and test |
| --- | --- |
| `texteditor.lua` 1579–1669 and `modes/e2.lua` 120–189 | Ctrl+K wraps whole selected lines, Ctrl+Shift+K removes the wrapper. The selection commands wrap exactly the selected characters. Use S&Wire block delimiters in place of Wiremod’s default inline `#[…]#` and offer line prefixes using `//`. Test reversed and partial selections, trailing column one, no selection, existing comments and undo. Avoid introducing nested terminators. |
| `texteditor.lua` 1710–1810 | Ctrl+D repeats selected text exactly or inserts another copy of the current line. Keep the original selection or column. Ctrl+L cuts a line including its following newline, Ctrl+Shift+L deletes without copying. Exercise first, last, only and empty lines. Wiremod keeps a trailing empty row. S&Wire must handle an unterminated last line. |
| `texteditor.lua` 879–915, 1853–1987 | Enter carries indentation and adds four spaces for an open brace. Typing a closing brace on a whitespace line removes one indent in the same edit. Check typing versus paste, inline braces, comments, strings, indentation deletion, Tab, Shift+Tab and Ctrl+I/O. |
| `texteditor.lua` 267–304, 475–609, 1163–1180 | Match balanced parentheses, brackets and braces next to the caret, preferring left then right. Skip strings and comments. Double-click selects a word and marks other case-sensitive whole words including underscores. Test nested, escaped, incomplete and multiline source. In Play inspect clipping, scrolling, theme, zoom, clearing, switching tabs and the Find highlight. |
| `texteditor.lua` 148–265 | Right-click hides suggestions and keeps selection. Check available undo/redo, cut, copy, paste, delete, select all, indentation and both comment scopes. Check menu fit, dismissal, focus and copying with BBCode colors. Compare command results with keyboard use. |
| `texteditor.lua` 1515–1546, 1760–1852 and `wire_expression2_editor.lua` 592–625 | Check Ctrl+H, Ctrl+G, Ctrl+B, Ctrl+T/W, Ctrl+Page Up/Down and Ctrl+Q. Preserve dirty confirmation, native navigation, Ctrl+F/S/Space/Enter and completion priority. Editing commands must leave other fields alone. |
| [Phase 1](Expression2-Reliability.md) | Check the 16,384-unit limit, an emoji before the edit, one-step undo/redo, selection direction and scroll after tab changes. Run the detached suite and scripted single-player Play. Keep chip behavior, tool actions, files, diagnostics, completion and workspace design unchanged. |

## Results on s&box 26.12.18

The isolated project ran `python3 Tools/check.py --editor <sbox installation>` with Play stopped and the original tool and document scripts restored after instrumentation. **21,362 checks passed with zero failures**, including 39 new checks in [e2editor.csx](../Tests/e2editor.csx). The workspace also passed `python3 Tools/check.py` with 127 spawn entries, 143 placement tools, 993 asset IDs and 791 object IDs.

| Workflow | Evidence |
| --- | --- |
| Comment and uncomment | Automated range tests covered both directions, column one, partial words, line prefixes and nested terminators. In Play, the reverse block selection went from offsets 47 to 16 after wrapping and 43 to 16 after unwrapping. Exact selection wrapped `print` after an emoji and restored the source. Both line menu commands round-tripped. |
| Duplicate, cut and delete | Automated tests covered empty, first, last and only lines. Play repeated a reverse selection and kept it selected across a tab change. Undo restored the source in one step. Duplicating the line kept column 6. Cutting copied its newline, deletion kept that copy and Paste restored the program. Duplication at 16,384 characters preserved the selection and left Undo unavailable. |
| Indentation and navigation | In Play, typing `}` removed four spaces, undo restored them without leaving them selected and pasting `}` then kept all four spaces. Ctrl+I and Ctrl+O round-tripped two reverse-selected lines. Menu Undo and Redo restored the corresponding text. Home moved to the first code character and then column one. Ctrl+G moved to line 68. Returning to that tab restored the selected word and vertical offset 481. |
| Highlighting | Automated tests covered nested pairs, escaped quotes, incomplete code, comments and identifier boundaries. Play showed two orange cells around a matching pair after zoom. Native word selection marked the two other occurrences of `print`. A long document showed 39 other visible matches. The light theme showed two green occurrences and a separate blue Find match with Replace focused. |
| Context menu and focus | A scripted native right-click event opened the menu. Escape returned to the selected code. Ctrl+Insert, Shift+Delete and Shift+Insert round-tripped the selection. BBCode copy contained color tags and kept the source intact. Ctrl+Q closed the editor. Detached tests also checked dirty Ctrl+W confirmation, inactive menu actions, code shortcuts in the name field and pasting across tabs. |

[Play capture of the code menu and occurrence highlights](expression2-editing.png)

## Adaptations and limits

- S&Wire keeps its C#-style language. The default block operation uses `/*…*/` and also works on the current line without a selection. The menu exposes `//` line prefixes separately. S&Wire rejects a block containing `*/`. Wiremod’s optional separate-line delimiter style and configurable comment preferences are absent.
- Cut and Delete Line ignore empty rows. On an unterminated last row the edit removes the preceding separator and the clipboard contains just the row text. Whole-word selection by keyboard or mouse shows the same occurrences as double-click. The native field owns undo and redo. Expanded replacement ranges retain the original selection and scroll alongside the corresponding native undo state.
- The script runtime rejected direct system clipboard writes in Play. Menu copy, cut, BBCode and line cuts therefore use the E2 session clipboard. Shift+Insert pastes that text. Ctrl+C without a selection returns the E2 copy through the native copy event. The test read that event value. Normal selected Ctrl+C/X and Ctrl+V use native system events. See the [shortcut guide](Expression2.md#editing-shortcuts).
- Play used a temporary project, temporary recovery names, scripted keyboard handlers, native text fields, panel events and visual captures. Physical keyboard and mouse delivery, OS clipboard transfer to another application, multiplayer and a packaged build remain unverified. The changes are local to authoring. No chip, host validation, upload, placement, physics, effects or sound behavior changed.

Phase 2 ends here. Diagnostics, IntelliSense and workspace changes remain pending in the [plan](Expression2-Plan.md).
