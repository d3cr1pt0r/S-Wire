# Expression 2 for S&Wire

**Wire Expression 2** runs player programs on the host using a constrained C# subset compiled to [Breen](https://sbox.game/dev/doc/code/scripting/). Use the [API reference](Expression2-API.md) to check a call or the [Wiremod comparison](Expression2-Wiremod.csv) to look up an upstream help entry. For a working gauge, try the [Dial example](Guide.md#drawing-on-a-graphics-screen).

## Build a circuit

1. Open the S&Wire tab and select **Chips, Gates → Expression 2**. Right-click away from a chip to open the editor.
2. Select **Start here → Adder** in Examples and click **Validate**. Close the editor and left-click a surface to place it. Aim at it with **S&Wire → Tools → Debugging Tool** to see its status and live ports.
3. Place two Constant Value devices and one Wire Screen. Set the values to 2 and 3. Use **Wiring Tool** to select input `A` on the chip and then `Out` on the first Constant Value. Connect `B` to the second Value. Select `A` on the screen and connect it to `Out` on the chip. Expect 5.
4. Right-click the chip with the Expression 2 tool. Replace `+` with `*` and click **Upload**. The screen should show 6. The inspector shows the host revision, operation count, fields and console.
5. Change `A` to `Missing` inside the method. Click **Validate** to select `Missing`. Open **Problems** below the code to see all reported errors. The last uploaded program keeps running.

```csharp
[Input] float A;
[Input] float B;
[Output] float Out;

void OnTick()
{
    Out = A + B;
}
```

### Tool controls

| Action | Result |
| --- | --- |
| Right-click your chip | Open its program in a linked tab or resume edits to that revision |
| Right-click elsewhere | Open your last session |
| Left-click a surface | Place the active tab |
| Left-click your chip | Upload the active tab to that chip |
| Hold Run and left-click | Place another chip even when aiming at a chip |
| Reload | Restart the targeted chip or rotate placement by 45° |
| Shift + Reload | Apply the model selected in the tool settings to the aimed chip without uploading or restarting. |
| Pause / Run | Toggle the host program while keeping its last output |
| Restart | Clear locals, timers and working memory, restart with the same connections |

The host validates uploaded source again, checks caller, ownership, range and revision, then replaces the running program. Compatible wires with matching names survive a change. Removing a port or changing it to an incompatible type disconnects its cables. Uploading the same program also resets state.

Right-click a changed chip to fetch its latest revision. The editor refreshes a clean tab in place. If you have local changes or edits waiting for upload, it keeps that tab at its original revision and opens the new source separately. The host rejects uploads from the older revision. Copy the edits you want to keep into the latest tab before uploading.

### Editor

![Expression 2 editor with OnTick help and member suggestions](expression2-editor.png)

- Expand a category in **Library** or search by saved path, device, call or event. **Clear** restores your open categories. **Collapse** closes them all. Try `Sound Emitter`, `WritePixels(` or `OnUse`. An example opens in a separate draft. Opening a saved file returns to its existing tab, including unsaved edits. The [project guide](Expression2-Examples.md) includes setup, source and a Wirelink index.
- **Save** or **Ctrl+S** writes the draft to your local library. A **.cs** tab is linked to a saved file. Use **Ctrl+Shift+S** for Save as. See [Workspace](#workspace) for folders, tab actions, layout and recovery.
- **Reference** opens a searchable tree. Expand **Events** for `OnStart`, `OnTick` and the other host callbacks. Expand a function to read its description, overloads, return type and base operation cost. Click a signature to insert a call or an event declaration. **View examples** filters the Library to projects using that name. The tree shows the receiver as the first argument, so `writeCell(Wirelink, float, float)` can be written as `Screen.writeCell(address, value)`.
- Search by name, category, type or words in the description. **Collapse** closes the branches. Clearing a search restores the branches you had open.
- Suggestions appear by the caret as you type. Try `void OnSta` at file scope, or type `Screen.` inside a method after declaring `[Input] Wirelink Screen;`. **Ctrl+Space** opens the list manually. Use **↑** and **↓** to choose, **Tab** or **Enter** to accept, or click a suggestion. The [IntelliSense popup](#intellisense) works with the Reference pane hidden.
- Right-click in the code to open the editing menu. Double-click a word or select it to highlight other whole-word matches in green. Matching braces, brackets and parentheses turn orange next to the caret. Strings and comments are skipped for bracket matching.
- **Tab** indents the selected lines by four spaces. **Shift+Tab** removes one indent from the selection or current line. **Enter** continues indentation. Type `}` on a whitespace-only line to move it back one level. Undo restores the whole edit in one step.
- **Ctrl+F** opens literal search with the current single-line selection. **Ctrl+H** opens Find and Replace. Press **Enter** repeatedly to advance and wrap. **Replace all** is undoable. **Esc** returns to the code.
- **Ctrl+Enter** uploads to the linked chip. A dot marks a changed document. Linked tabs show the chip revision and an **↑** for changes waiting to upload. Saving locally leaves those changes pending. Uploading leaves any unsaved file edits intact.
- **A−**, **A+** and **Theme** control the code area. Hide Library or Reference to gain editing space. **Esc** dismisses completion, closes search, or closes the editor. The close button and tool switching also close the panel.

### Workspace

**Organize local files** in Library. Use **+ Folder** to create an empty folder and **+ File** for an empty saved file. **+ New** starts an unsaved program with an OnTick method. Save to a path like `Vehicles/Cruise` to create the parent folder automatically. Names are case-sensitive. Use letters, digits, spaces, underscores, hyphens and `/` between folders, up to 60 characters before the optional `.cs` extension.

- Click a folder to expand it. Search finds saved paths inside collapsed folders too. Right-click a row or choose **…** for actions. Move or rename by entering the full destination. Moving a folder updates its open files and keeps unsaved edits separate. A folder created implicitly disappears when its last entry moves away. Explicit folders can be deleted when empty.
- **Copy file** copies the last local save. **Open saved copy in new tab** creates an independent draft from that save. **Duplicate** copies current edits. **Save active tab here** lets you write the active draft to another location.
- The **Rename** and **Delete** buttons under the name field apply to the active tab’s linked file. Rename also saves current edits. The file browser’s **Move / rename file** preserves the saved version. Confirm deletion or replacement before it takes effect. An open tab that loses its file keeps its text as a draft.

**Manage tabs** from [**Tabs**](expression2-workspace.png) or right-click a tab. The list shows full paths and tab numbers. Use **Move left** or **Move right** to reorder. **Reload saved file** replaces local edits after confirmation and supports Undo. Copy one or all saved paths to the E2 clipboard. Click **×**, middle-click a tab or press **Ctrl+W** to close. Repeat within four seconds to discard edits or pending uploads. **Close others** asks before discarding changes in other tabs.

**Adjust the layout** by dragging the dividers beside Library and Reference, above the expanded Problems panel and above Inspector. Click **Maximize** or **Restore** to switch window size. A narrow window shows one side pane at a time. Select the one you need from the top bar.

**Preferences** controls the code theme, font size, line numbers, automatic suggestions, parameter hints, selected-word highlights, automatic indentation and whether validation jumps to warnings. **Ctrl+Space** still works with automatic suggestions off. **Reset preferences and layout** restores dark code, 18 px text, both side panes, collapsed Problems and all six switches on. Your files and tabs stay open.

**Recovery** keeps up to 12 tabs, 128 files and 128 explicit folders. Each open field keeps its selection, scroll and undo history until the editor closes. Idle recovery and closing save the text, tab order and active tab. A file reconnects only when its saved version matches. Reconnect to a chip explicitly after recovery.

Local data uses `swire-programs-v1.json` for the library, `swire-recovery-v2.json` for drafts, theme and font size, and `swire-workspace-v1.json` for the other preferences. Older v1 drafts reopen without file links. Player programs have no API to access these files.

### IntelliSense

[See parameter hints and F1 help in Play](expression2-intellisense.png)

- **Complete a name** with **Ctrl+Space** or keep typing to narrow the suggestions. Completion uses the current tab’s fields, parameters, in-scope locals and methods. It replaces the whole word, keeps existing parentheses and takes one Undo. Clear any selection first. An unknown receiver after a dot gives no member suggestions.
- **Check the active argument** inside a call. In `vec(1, round(2, 1), 3)`, move the caret from the second argument of `round` to the final `3`. The hint switches back to the third argument of `vec`. A member such as `Screen.writeCell(address, value)` shows only the two arguments you supply. Hints use the declared parameter names for your own methods.
- **Browse overloads** with **Ctrl+Shift+↑ / ↓** or the popup’s **‹ / ›** buttons. The editor picks a likely signature from the arguments it can resolve. Browsing alternatives leaves your code alone. **Esc** dismisses the popup. **Ctrl+B** still validates the draft.
- **Press F1 in the code** to open Reference for the selected name, highlighted suggestion or word at the caret. Try `OnInput`, `MathF.Sin` or `Screen.writePixels`. F1 leaves the selection and text in place. Clear the Reference search to return to the tree.
- **Check the host label** on extension calls and events. Disabled entries remain available for local editing. A disabled call can still compile and then fault the chip when it runs. A disabled event will not be delivered. **Host status unknown** means the editor is waiting for current settings. Enabled extensions still enforce their normal permissions and limits.

### Problems

[See the Problems panel in Play](expression2-diagnostics.png)

Open **Problems** below the code to see the active tab’s diagnostics. The count on the button updates after a short typing pause. **Validate**, **Ctrl+B** or a click on the status message takes you to the first issue. Click any row’s message to select that range and scroll it into view. The numbers give the line and column, starting at 1.

- **Red underlines** mark compile errors. A short mark between characters shows where something is missing. You can save the draft locally while you fix errors. The host checks uploads independently.
- **Amber underlines** mark warnings. You can still upload. An unused variable has no recorded read. Assigning a value alone does not count as a read. Outputs and the name `_` are exempt. Unreachable code follows a path that always returns, breaks or continues.
- **Insert ;** adds a missing semicolon before trailing comments. **Remove unreachable** deletes the indicated statement, which may span several lines. Each fix checks the draft again and takes one Undo to reverse. Review the range first, especially if later statements refer to a declaration.
- **Copy** puts the severity, location and message on the E2 clipboard. Use **Shift+Insert** to paste in E2. For the system clipboard, press **Ctrl+C** in the code with nothing selected.

The editor shows up to 64 problems per check. Fix the earliest error first if later messages look unexpected. An unfinished declaration or string can prevent checking the method bodies. Warnings appear after compilation succeeds.

### Editing shortcuts

| Keys in the code field | Action |
| --- | --- |
| Ctrl+K / Ctrl+Shift+K | Comment or uncomment whole lines with `/* … */`. A selection ending at column one excludes that last row. With no selection, use the current line. |
| Ctrl+D | Duplicate the current line or repeat the exact selection. |
| Ctrl+L / Ctrl+Shift+L | Cut or delete a nonempty line. With a selection, use the line where the selection began. |
| Ctrl+I / Ctrl+O | Indent or outdent. Backspace and Delete also remove four leading spaces at an indent boundary. |
| Ctrl+G | Go to a line by number, starting at 1. |
| Home / Ctrl+↑ or ↓ | Toggle between the first code character and column one, or scroll by one line. |
| Ctrl+B | Validate and jump to the first error or warning. |
| Ctrl+T / Ctrl+W | Open a new draft or close the active tab. Repeat Ctrl+W to confirm discarding changes. |
| Ctrl+Page Up / Ctrl+Page Down | Switch to the previous or next tab, wrapping at either end. |
| Ctrl+Q | Close the editor with draft recovery. |

Use **Comment selection** in the right-click menu to wrap just the selected characters. **Uncomment selection** expects the delimiters to be selected too. For code already containing `*/`, choose **Comment lines** to prefix each line with `//`. **Uncomment lines** removes one prefix.

**Ctrl+C**, **Ctrl+X** and **Ctrl+V** use the system clipboard. The code menu, **Ctrl+Insert** (copy), **Shift+Delete** (cut), **Ctrl+L** and **Shift+Insert** (paste) share a clipboard across E2 tabs. To transfer an E2 copy or cut to the system clipboard, press **Ctrl+C** in the code with nothing selected. This also works after **Copy with BBCode colors**.

## Language

Write fields and methods directly at file scope. Use `//` or `/* ... */` comments, semicolons and braces. Variable, method and event names are case sensitive. API calls ignore case except for static qualifiers such as `Math` and `MathF`. There is no class wrapper, CLR member lookup, namespace import, reflection, general allocation, tasks, dynamic evaluation or Lua execution. Existing Garry’s Mod E2 source needs rewriting.

| Declaration | Behavior |
| --- | --- |
| `[Input]` | A named wire input. Numeric edges trigger `OnInput`. Reference contents are sampled on the host. |
| `[Output]` | A named output published after a successful host step |
| `[Local]`, `[Persist]` or a plain field | Chip state until replacement, restart or disable |
| A method-local variable | Local to a call. Use an explicit type or `var` with an initializer. |

Fields accept literal initializers. Use `OnStart` for computed values. Inputs cannot be reassigned. `Restart`, `Pause`, `Fault` and `Wirelink` are reserved built-in sockets. A positive Pause level takes precedence over the toolbar. A rising Restart input restarts the program. Fault is high after a runtime failure and the chip clears its outputs.

The numeric type is a single-precision float. `int`, `double` and `bool` are numeric spellings. Nonzero is true, integer casts truncate and `/` uses numeric division. Numbers pass through the addon's finite-value handling. Large integers such as Unix timestamps can lose precision. Keep Steam IDs as strings. Bare trig functions use degrees and the `Math` and `MathF` trig functions use radians.

Other types are `string`, `Vector2`, `Vector3`, `Vector4`, `Angles`, `Complex`, `Quaternion`, `Matrix` (3×3), `Entity`, `Ranger`, `Wirelink`, `Array` and `Table`. `Graphics` connects to the EGP output on a Graphics Screen, EGP HUD or EGP Emitter. `Memory` is an alias for Wirelink. `Vector` and `Rotation` name Vector3 and Quaternion. Angle and Vector2 sockets use the existing vector transport. Arrays on legacy array devices carry numeric cells. An E2-to-E2 wire can carry a typed array or table snapshot.

- Statements include `if`/`else`, `while`, `for`, `break`, `continue`, `return`, assignments, arithmetic compound assignments and statement-level `++` and `--`. Use an ordinary method for reusable logic. Functions support forward calls and bounded recursion.
- Expressions include arithmetic, bit operations, comparisons, short-circuit logic, ternaries, calls, indexing, numeric casts and registered members. `a.Length`, `a.Length()` and `Length(a)` use the same registry. Vector setters such as `SetX` return a value.
- Array and string brackets are zero-based. Table brackets use a string key or the decimal representation of an integer. Bracket reads of collections return numbers. Use `GetString`, `GetVector`, `GetEntity` and similar typed functions for other values. Collections are flat. Array growth is contiguous. EGP IDs, `FindResult`, matrix rows and the legacy string `Sub` use one-based indices.
- `Wirelink` brackets access numeric memory. Chips expose cells 0 through 255. Linked legacy devices use their own address conventions. `ReadCell` and `WriteCell` also work. Wiring and world mutations require host permission.

### Fixed buffers and Wirelink examples

Declare `int[] pixels = new int[256 * 256];` at file scope for reusable storage. Local declarations allocate on execution. Use positive integer literals or products for sizes. Fixed buffers hold up to 262,144 cells across fields and 65,536 temporary cells per host step. Use `pixels.Length` and zero-based subscripts. Out-of-range access faults the chip. Fixed buffers are internal state. Use `Array` for wired collections.

Open **Pixels and text → [RGB noise](Expression2-Examples.md#rgb-noise)**. Set a Digital Screen to 256 × 256 with RGB enabled. Connect the chip’s `Screen` input to the screen’s `Memory` output. Watch `Frames`, `Rejected` and `Status`. [Pixel garden](Expression2-Examples.md#pixel-garden) shows how to compute an image over several steps.

`WritePixels` accepts one complete row-major frame in packed RGB mode 2 per publication interval. Each value is 0xRRGGBB. It returns 1 for an accepted frame and 0 on rejection. Ordinary frames are limited to 65,536 pixels. Above 1,024 pixels the display sends changed blocks with a default 512 KiB/s allowance for encoded data per screen. If a submission would exceed that allowance, the previous image stays intact. Retry on a later interval. An untouched full-range randomized buffer can use the screen’s full 512 × 512 capacity. The host retains the cells and sends a seed for clients to reconstruct the image. Edits to the screen then send changed tiles. `WriteArray` performs individual memory writes and charges per cell. A loop over 65,536 cells will exceed the operation limit.

The [Wirelink index](Expression2-Examples.md#wirelink-index) lists the projects for each device. Try [Port Inspector](Expression2-Examples.md#port-inspector) to check a mounted device, then [Reaction Lights](Expression2-Examples.md#reaction-lights) to control a free numeric input by name.

## Events

Declare at least one event. An event returns `void` and may omit its whole parameter list by using empty parentheses. Only the host dispatches events. All events during one fixed step share an operation budget.

| Event | When it runs |
| --- | --- |
| `OnStart()` | First running step |
| `OnInput(string name)` | A field changed since the preceding running step. Use `Rising`, `Falling`, `Changed` or `Delta`. |
| `OnInterval()` | After the requested `Interval(milliseconds)` delay |
| `OnTimer(string name)` | Named timer expires. Two arguments create a one-shot timer. With three, zero repetitions means repeat. |
| `OnUse(Entity player)` | A nearby player uses the chip and the host confirms the eye trace |
| `OnTouch(Entity other)` | A collider enters a thin trigger around the chip. Up to eight enter events per step. No collision impulse data. |
| `OnKey(string action)` | A supported creator input action becomes pressed |
| `OnDamage(float amount)` | Health on the supporting Prop decreases between samples |
| `OnPlayerConnect(Entity player)`, `OnPlayerDisconnect(Entity player)` | Connections enter or leave a half-second sample. A removed player object may already be invalid. |
| `OnSpawn(Entity player)`, `OnDeath(Entity player)` | A global Sandbox spawn or death callback was queued. Use the last-death getters inside the handler. |
| `OnPlayerDamage(Entity player, float amount)` | The player took damage |
| `OnJump(Entity player)`, `OnLand(Entity player, float distance)` | A player jumped or landed |
| `OnSignal(string name, float value)` | A queued numeric signal arrives |
| `OnDataSignal(string name)` | A queued typed message arrives. Read the payload with `dsGetVector()` or another matching getter. |
| `OnRemote(Entity sender)` | A remote table arrives. Read it with `dsGetTable()`. |
| `OnFile(string name, float status)`, `OnFileList(string prefix, float status)` | A chip storage request completes |
| `OnEgpHudConnect(Wirelink screen, Entity player, float connected)` | An [EGP HUD](EGPHud.md) viewer joined (1) or left (0). Filter by screen. |
| `OnEgpQueue()` | A screen registered with `Display.egpRunOnQueue(1)` published a batch. Check `egpQueueClk(Display)`. |
| `OnTick()` | End of each running fixed step unless disabled with `RunOnTick(0)` |
| `OnStop()` | A healthy running program is replaced, restarted or disabled. Cleanup also runs after faults. |

### Counter

```csharp
[Input] float Button;
[Input] float Reset;
[Output] float Count;

void OnInput(string name)
{
    if (name == "Button" && Rising(name)) Count++;
    if (Rising("Reset")) Count = 0;
}
```

### Range display

Connect `Display` to the Graphics Screen's `EGP` output. The trace runs along the chip's up axis. The retained circle moves according to distance.

```csharp
[Input] Graphics Display;
[Output] float Range;

void OnTick()
{
    Ranger hit = Ranger(1024);
    Range = hit.Distance();
    Display.egpCircle(1, vec2(256, 256), vec2(230, 230));
    Display.egpColor(1, vec(10, 45, 38));
    Display.egpCircle(2, vec2(256, 256 - Range * 0.2f), vec2(10, 10));
    Display.egpColor(2, vec(70, 255, 140));
}
```

## Finding attached entities

Weld the chip to a prop and use this program to inspect the mount. The **Mount** field shows the prop. Removing the weld with the Sandbox Weld tool clears the field unless the chip has another weld.

```csharp
Entity Mount;
[Output] float Welds;
[Output] float Parts;

void OnTick()
{
    Mount = entity().isWeldedTo();
    Welds = entity().hasConstraints("Weld");
    Parts = entity().getConnectedEntities("Weld").count();
}
```

With only the chip and its prop, expect one weld and two parts. For a chip placed alone on the floor, the [Wiremod placement helper](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/server/wirelib.lua#L945-L961) gives these results.

| Weld | Allow Weld to World | Welds | Mount.isWorld() | entity().isFrozen() | Parts |
|---|---|---:|---:|---:|---:|
| On | On | 1 | 1 | 0 | 1 |
| On | Off | 0 | 0 | 1 | 1 |
| Off | Either | 0 | 0 | 0 | 1 |

Use `Mount.isWorld()` to distinguish a world weld from a missing weld. Both return 0 from [`isValid()`](https://wiki.facepunch.com/gmod/Entity:IsValid). Direct queries can identify the map. Group searches stop there, so two devices welded to the same floor stay separate. Removing the weld restores solid contact and leaves the chip free to move.

| Query | What it returns |
|---|---|
| `parent()`, `children()` | The immediate parent or direct children. A weld leaves these relationships unchanged. The scene root, hidden helpers and constraint anchors are excluded. |
| `isConstrained()`, `hasConstraints()` | Whether any direct joint exists, or how many there are. The count accepts a type such as `"Axis"`. |
| `isWeldedTo(2)`, `isConstrainedTo("Axis", 1)` | The second welded neighbour or first hinged neighbour. Constraint indices start at 1. Omit the index for the first match. A missing match gives an invalid entity. |
| `isConstrainedTo(other)` | S&Wire's existing numeric check for a direct joint between two entities. |
| `getConstraints()` | The physical group reachable through joints, excluding the starting entity. |
| `getConnectedEntities()` | The starting entity and its group through physical joints, parenting and Wire cables in either direction. Each entity appears once. |

Pass up to 11 case-insensitive filter strings or one Array of strings. Use `"Constraints"`, `"Parented"`, `"Wires"`, or joint types such as `"Weld"`, `"Axis"`, `"Ballsocket"`, `"Slider"`, `"Wheel"`, `"Rope"` and `"Elastic"`. For example, `entity().getConnectedEntities("All", "-Wires", "-Axis")` skips cables and hinges. Another permitted route can still reach the same entity. Results use the usual 128-entry Array limit and cost ops as the search visits connections. Use `GetEntity(0)` to read the first array entry.

The reference is [Wiremod 7d8a345, core/constraint.lua](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/entities/gmod_wire_expression2/core/constraint.lua). S&Wire uses s&box joint types and returns entities in discovery order. A frozen map mount has no joint. Finding an entity grants no permission to edit it. `constraintBreak` can remove only the calling chip's own joint.

## Execution and world access

- The host validates each upload and binds it before retiring the working program. It generates Breen from fixed templates, validated operators and numeric offsets. Player identifiers, literals and source text stay in host data.
- Every event and user function compiles to a Breen function. Calls, branches, short-circuit conditions, ternaries, loops, `break` and `continue` execute directly. Numeric locals use floats. Other values use the chip's typed value representation. Fixed numeric arrays use checked direct indexing. Wirelink access, game actions and general API calls go through the host. A failed binding leaves the previous chip running.
- The compiler charges blocks of up to 32 operations before they execute. **Each chip gets 16,384 weighted ops per host step by default**, shared across all events. Arithmetic, branches and user calls use the low instruction rate. Field stores, fixed-buffer accesses and calls into host code cost more. The [API reference](Expression2-API.md) shows base fees. Variable work adds further charges. Quota exhaustion stops execution and reports a line number. Even `while (true) {}` consumes operations. By default the host defers subsequent chips after 2 ms per owner or 5 ms in the scene for that step. It checks elapsed time between chips, so compilation and individual expensive calls can still cause a hitch.
- Read `maxQuota()`, `ops()` and `minQuota()` for the step budget, spent ops and remainder. `perf()` uses the host’s soft percentage, initially 80%. Reserve enough for the final call. For a computed 256 × 256 RGB frame, fill a persistent buffer over several steps and use `WritePixels` on a fresh step. A full `WriteArray` still exceeds the limit. [Server settings](ServerLimits.md) apply to existing chips on their next step.
- Upload limits are 16,384 source characters, 4,096 tokens, 3,072 instructions, 48 declared ports, 96 fields, 64 methods, 12 parameters per method, 24 levels of nesting and 24 nested calls. At runtime a call chain can use up to 384 local slots and 256 intermediate values, including the space reserved for the next block. See the [direct compiler measurements](../Tools/E2Benchmark/Direct.md).
- Each string holds up to 1,024 characters. Each array or table holds up to 128 flat entries. Timers are limited to 32. JSON handles flat arrays and objects with strings and numbers. Boolean input maps to numbers. Check `JsonError()`. Nested containers and nulls are unsupported.
- `FileWrite`, `FileAppend`, `FileLoad` and `FileList` schedule operations in a private store attached to the chip. These are virtual names with up to 16 entries of 1,024 characters each. Check `FileCanWrite` or `FileCanLoad` before queuing. Status 1 means success, −1 means missing and −2 means full. Use `FileRead()` in `OnFile`. The store survives program replacement. Deleting the chip removes its store.
- Signals, shared variables and remote events are scoped to chips with the same owner. Up to 16 queued messages per chip, 16 data groups and 256 shared variables are supported. Data groups use `dsJoinGroup("team")` then `dsSend("position", "team", Entity().Pos())`. Messages are delivered from a queue. Shared variables live in memory while the group of chips is running.
- Find queries examine up to 512 rigid bodies and NPCs plus players, return up to 64 objects, have a 0.1 second cooldown and use an 8,192 unit radius limit. Player keys are restricted to creator actions. The finder uses Sandbox names and model paths. Class and player metadata differ from Garry’s Mod.
- Scripts can apply forces and torque, move, freeze, tint and control gravity on eligible same-owner objects within range. `NpcGoWalk`, `NpcGoRun`, `NpcFace` and `NpcStop` send movement and look requests to eligible NPCs. Actual navigation depends on the NPC schedule and map. Scripts can spawn up to 8 props, 32 holograms, 12 joints and use four sound slots. Spawn models are limited to cube and sphere. The sound allowlist is in [effects.csx](../Assets/swire/e2/effects.csx). Effects and owned spawned objects are cleaned up on replacement, disable or fault.
- Graphics supports `EgpObject` handles and a [retained 512 × 512 display](GraphicsScreen.md).

## Compatibility and verification

The tool follows the [Wiremod tool](https://github.com/wiremod/wire/blob/master/lua/wire/stools/expression2.lua) and [editor workflow](https://github.com/wiremod/wire/blob/master/lua/wire/client/text_editor/wire_expression2_editor.lua). The UI uses native s&box panels. The [comparison table](Expression2-Wiremod.csv) records actual name and argument differences against a snapshot of literal help keys. A matching row cannot establish equivalent behavior or full extension coverage.

Missing features include upstream language support, includes and the Lua extension system, collaborative editing, debugger breakpoints, general HTTP and OS file access, server console commands, full chat interception, unrestricted weapon and NPC control, most damage and ragdoll operations, arbitrary models, full sound and particle control, and many legacy overloads. Server policies, engine identifiers and units can differ. The editor supports local files and host-owned uploads. It has no remote code execution API for other players' chips.

See the [editor plan](Expression2-Plan.md), [workspace checks](Expression2-Workspace.md), [code editing checks](Expression2-Editing.md) and [editor checks](Expression2-Editor.md) for the help and autocomplete workflows. Run `python3 Tools/check.py` for asset checks. With this project open and Play stopped, run `python3 Tools/check.py --editor "/path/to/sbox"` for detached runtime tests. The suite dispatches every registered signature with neutral arguments and checks specific behaviors separately. When a new prefab is mounted but missing from the open editor's resource list, the placement tool clones its source in a temporary scene and logs this path. Packaged games use the registered prefab.

In live Play, check that the pointer reaches the panel, typing W and Q edits code, text selects and scrolls, and Escape or switching tools restores movement and the menu. Reopen after restarting the game to check draft recovery. In a two-player session verify ownership rejection, revision conflicts, input isolation, cable updates and cleanup. Check spawning from the Tools and Entities tabs in a freshly loaded package.
