# Expression 2 editor plan

Read [AGENTS.md](../AGENTS.md), this plan and the completed phase reports when resuming in a fresh session. Work on the requested phase only. Before editing, compare the affected workflows with Garry’s Mod Wiremod, record the revision and acceptance checks, then run the suite and verify in Play. Update the phase report, player guide and this handoff with results and outstanding checks.

| Phase | Approved scope | Checkpoint |
| --- | --- | --- |
| 1. Reliability | File identity, chip synchronization, independent undo history, selection handling and search focus | [Completed at db26d02](Expression2-Reliability.md) |
| 2. Code editing | Indentation and automatic outdent, comments, duplication, line cutting and deletion, bracket and occurrence highlighting, editing shortcuts, navigation and code context menu | [Completed at c301ab6](Expression2-Editing.md) |
| 3. Diagnostics | Accurate source ranges, Problems panel, warnings, navigation, quick fixes and copying | [Completed at 4af42e6](Expression2-Diagnostics.md) |
| 4. IntelliSense | Completion accuracy, parameter hints, overloads, F1 context help and host-aware availability | [Completed at 5032bd3](Expression2-IntelliSense.md) |
| 5. Workspace | File browser, improved tabs, adjustable layout and preferences | [Completed · Phase 5 report](Expression2-Workspace.md) |

The approved plan ends at Phase 5. The final detached suite passed 24,176 checks. Scripted Play covered native controls, pane resizing, both themes, reopening and a full editor application restart. Physical input, packaged builds and a new multiplayer session remain unverified for Phase 5. See the [workspace report](Expression2-Workspace.md) for the limits of these checks.

Preserve the S&Wire chip language, registered calls and events, examples, searchable Reference, live inspection, idle recovery, separate local Save and host-authorized Upload, and Ctrl+Space completion. Keep each open tab’s native field, undo history, selection and scroll state. Earlier [help and completion checks](Expression2-Editor.md) describe the starting editor.
