# S&Wire server settings

As the host, hold **Q**, open **Utilities** and scroll to the **S&Wire** heading. The six pages contain 196 controls and are separate from Sandbox’s built-in Server Settings and player counts.

| Page | What the host can change |
| --- | --- |
| Expression 2 | Step and CPU budgets, timers, printing, storage, search, ownership queries, props, constraints, sounds and holograms |
| E2 Extensions | Which of 15 host API groups chips can use |
| Screen Limits | EGP placement, drawing limits, Multi-segment LCD design budgets, Digital Screen refill rate and oscilloscope history |
| Device Settings | Weapons, explosives, spawning, teleporting, clutch, pods, holo emitters, finding targets, forcers and sound |
| Gate Categories | The 17 categories in the S&Wire gate picker |
| Player Limits | 111 device counts and whether those counts apply to the host |

**Start at 16,384 weighted ops, 2,000 µs per owner and 5,000 µs across the scene.** The CPU limits defer subsequent chip steps. They cannot interrupt an expensive call already running. A step that runs out of ops faults with a source line. A deferred chip keeps its state. Test with your own scripts and player count before increasing these values. The upper ends of the sliders set configuration bounds. They can exceed a busy server’s capacity.

## Changing a server

The native sliders, number entries and switches require both local hosting and Sandbox administrator permission. Settings are enforced on the host. A remote administrator cannot edit these pages. Breen scripts cannot register static Sandbox GameSetting properties, so S&Wire supplies its own UtilityPage types and saves overrides in **swire-server-limits.json** in the host’s s&box Data filesystem. There is no client command to upload a settings file. Changes apply in memory immediately and are saved after a short pause in editing or on menu close. Keep a backup when editing the file directly.

A dedicated host can supply the JSON dictionary before startup. Use integer values, with 1 for on and 0 for off. For example, this caps each player at eight chips and disables multiple bullets per turret shot.

```json
{
  "max_expressions": 8,
  "turret_multi": 0
}
```

See the [schema](../Assets/swire/limits.csx) for each key, title, default and bounds. Each `Device` entry adds the prefix `max_` to its key. Unknown keys are ignored and values are clamped. Absent keys use defaults. An unreadable file falls back to defaults. Revert a control to its default to remove its override. To reset everything, stop the host and move the file out of the Data directory before starting again. Sandbox’s own limits still apply independently.

## Runtime behavior

- Existing chips read the current budget on their next step. `ops()`, `maxQuota()`, `hardQuota()`, `softQuota()`, `minQuota()` and `perf()` use the same units. The soft percentage defaults to 80 and is advisory. Calling a disabled host extension stops the chip. Enable the extension and restart the chip to resume. Indexed Wirelink reads and writes take the same permission path as named calls.
- Each executed instruction costs one op. Field stores restore full price on up to two instructions, fixed numeric array accesses on up to five and host calls, other indices, allocation and nonnumeric operators on up to 24. Full price is eight ops. An instruction can be repriced once per execution. Blocks are charged before execution. User functions share their caller’s accounting. Each event starts fresh discount accounting and keeps the step’s spent ops. Base native and variable work fees scale by eight except for the six direct sine and cosine signatures.
- The [E2 guide](Expression2.md#execution-and-world-access) covers fixed bounds. Use a persistent buffer and `WritePixels` for a full computed RGB frame. `WriteArray` still charges 48 weighted ops per numeric cell plus overhead. At default prices the tested 256 × 256 program filled 301 cells per step and submitted the completed frame on a fresh step. A separate tight fixed-buffer loop fits 302 iterations.
- **Servo** uses `max_servo` under Player limits. The default is 30 per player. Each placed controller costs one slot. A denied third click lets the player retry or cancel the pending axle with R. Undo removes the controller and axle and keeps the original props and their owners.
- Zero in Player Limits blocks new placements for that family. The host is exempt by default, matching Sandbox. Counts use current ownership and include disabled components, nested devices and whole spawn batches. Deleting a device frees a slot. Lowering a count leaves existing devices in place. Tool placement checks both the request and its final configured object before networking. The native Wheel tool has a separate check before creating or upgrading a wheel. For generic duplications the host checks the completed batch and removes the new objects if the batch exceeds a limit. This can briefly create objects.
- Gate settings govern new placements. For the unary and binary tools a settings update keeps the prior operation when the requested category is disabled. EGP placement switches apply independently of the player count exemption. Existing EGP frames, stored files and owned objects survive a lower creation limit. Cleanup and ownership checks stay active.

## Multi-segment LCD

**Player Limits** starts at 20 panels per player (`max_multisegmentlcd`). An entire duplicated batch must fit. **Screen Limits** controls design complexity for everyone, including the host. A lower budget applies to new designs, uploads, housing changes and duplicates. Existing accepted panels keep their displays. The independent memory store always has 4,096 numeric cells.

| Screen Limits key | Default and maximum | What counts |
| --- | ---: | --- |
| `lcd_bytes` | 65,536 | UTF-8 bytes of the layout |
| `lcd_nodes` | 512 | All tree entries including the root |
| `lcd_depth` | 16 | Levels below the root |
| `lcd_vertices` | 128 | Points on one polygon |
| `lcd_shapes` | 8,192 | Polygons plus all expanded matrix cells |
| `lcd_bits` | 32,768 | Bit range including padding and remapping |
| `lcd_triangles` | 32,768 | Front triangles before clipping |
| `lcd_overlap` | 64 | Sum of clipped shape bounding box areas divided by glass area |

For a busy server, lower the shape limit first if players build many fast-changing matrices. A matrix with 8 × 8 elements in each of three colors uses 192 shapes. Shared bits save addresses, but each shape still needs drawing.

## Wiremod comparison

The reference is [Garry’s Mod Wiremod d2535e0](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua). The host inventory covers its [device count panel](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/client/wiremenus.lua), [tool defaults](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/tool_loader.lua#L557), [extension manager](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/client/e2_extension_menu.lua), [quota definitions](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/shared.lua) and server variables in the corresponding tools and entities. Upstream names below are references. Use S&Wire’s keys in JSON.

| Wiremod owner controls and defaults | S&Wire implementation |
| --- | --- |
| `sbox_maxwire_*`, defaults in `lua/wire/stools` | 0–999 per family. Examples include 20 expressions, 20 Digital Screens, 100 gates, five shared EGP devices and 30 Wire Wheels. Constant Value shares a count with saved Value chips. Server gates still use the Server Info limit. S&Wire-only tools use a related family or a default of 20. Native TV and Camera remain Sandbox devices. |
| `wire_banned_gate_categories` empty, E2 extension enable/disable | Named switches matching the port’s gate picker and host dispatch groups. All start enabled. Core language features stay available. E2 prop and hologram creation have separate switches. |
| `wire_expression2_quotatick` 25,000, `quotasoft` 10,000, `quotahard` 100,000, `quotatime` and `quota_global` −1, `quota_average` 100, `unlimited` 0 | A bounded per-step quota from 2,048 to 65,536, a soft percentage and separate owner and scene CPU limits. S&Wire uses direct validated Breen and cooperative admission. It has no Lua rolling debt, worst-chip kill or unlimited mode. |
| E2 `timers_limit` 100, `print_max_length` 10,000, `file_max_size` 1,024 KiB, `file_max_queue` 5 | 32 timers, 240 characters per print and 16 private files up to 1,024 characters. Each chip queues one file request at a time. |
| E2 `find_rate` 0.05, `find_max` 10, `getowner` 1 | One saved search by default, adjustable to ten. One credit returns every 100 ms by default. S&Wire keeps its separate 64-result cap and existing meaning of `findMax()` and `findCount()`. The entity owner query switch never relaxes write checks. |
| `sbox_E2_PropCore` 2, `maxProps` −1, `maxPropsPerSecond` 4, E2 constraints cleanup 0 | Per chip, at most eight props and 12 joints, with 250 ms between prop spawns. The port’s ownership, safe model list and cleanup are mandatory. |
| `wire_holograms_max` 250, `size_max` 50, `spawn_amount` 15 and burst settings | Up to 32 per chip, scale 20, 50 ms default creation interval. Shared creation cooldown replaces burst controls. |
| E2 `maxsounds` 16, `sound_burst_max` 8, `sound_burst_rate` 0.1, `wire_sound_max_level` 255 | Four chip channels with a 200 ms interval. Sound emitters use a 0–140 level cap. Zero silences them. |
| `wire_egp_allow_screen`, `allow_emitter`, `allow_hud` all 1, 10,000 bytes/s, 300 objects, 1,024 vertices | Three switches and the port’s limits of 262,144 drawing credits/s, 128 object slots and 64 vertices. EGP charges are estimates. Digital Screens have a separate 524,288 encoded bytes/s refill rate and room for one full frame even at low rates. |
| `wire_oscilloscope_maxlength` 100, `wire_holoemitter_interval` 0.3 | 100 samples by default, configurable from 1 to 200. Holo Emitters send batches every 300 ms by default. Zero sends on the next simulation step. Each batch accepts 1,024 points and each viewer retains up to 2,048 per emitter. |
| `wire_explosive_delay` 0.2, `wire_explosive_range` 512, `sbox_wire_igniters_maxlen` 30, `allowtrgply` 1 | Same initial caps. Player ignition still requires device opt-in and permission. |
| `wire_turret_delay_minimum` 0.01, `numbullets_enabled` and `tracer_enabled` 1 | 10 ms minimum with multiple bullets and tracers allowed. |
| `wire_spawner_delay` 0.2 multiplayer, `wire_teleporter_cooldown` 1, `wire_clutch_maxlinks` 10, `maxrate` 40 | 200 ms spawner delay in all modes, 250 ms teleport cooldown, ten pairs and 40 friction changes per second. |
| `wire_pod_allowlockinsidevehicle` 0, `wire_pod_exit_distance` 1,000, `wire_forcer_permissions` 1 | Occupied pod locking off, exit distance capped at 1,000 and Sandbox edit permission required for force. The host can require same ownership too. |
| `wire_target_finders_maxtargets` 10 and `maxbogeys` 30 | Limits active targets and extra candidates. The wire port layout stays stable. |

Source paths under that revision include `lua/wire/wiregates.lua`, `lua/wire/server/wirelib.lua`, `lua/entities/gmod_wire_egp/lib/init.lua`, `lua/entities/gmod_wire_expression2/core` and the corresponding `lua/entities/gmod_wire_*.lua` files. For the native menu integration see the installed Sandbox files `Code/Game/UtilityFunctions/UtilityPage.cs`, `Code/UI/SpawnMenu/UtilityTab.razor`, `Code/UI/Widgets/UISheet.cs` and `Code/GameLoop/LimitsSystem.cs`.

**Remaining differences.** There are no matching controls for unsupported CPU, FPGA, GPU, SPU, custom convex prop, HTTP, clipboard, weapon grants, scripted entity spawning, statue or unbreakable prop, E2 damage creation, ignition, trail or particle creation, or hologram clipping and arbitrary models. Wiremod’s Workshop download, Lua extensions, unique sound and font caches, hologram owner labels and dynamic gate overlay labels have no equivalent here. Fixed allowlists, cleanup and access checks remain in force. Personal menu preferences stay client-side.

## Acceptance

- [Automated checks](../Tests/limits.csx) exercise schema bounds, page coverage, live quota changes, blocked calls, Wirelink indexing, timer, search and EGP limits, placement, ownership exemptions and removal. The [catalog](../Tests/catalog.csx) covers prefab mappings. [Breen checks](../Tests/breen.csx) compare generated execution with a test-only interpreter, including error ordering, quota boundaries and packed arrays.
- Scripted Play opened all six pages and verified the S&Wire group is separate from the built-in server group. Moving the native quota slider to 8,192 persisted that override. Restoring 16,384 removed it. A local non-host client saw zero editable pages and could not write the setting. The host verified admission of the client’s first chip, denial of a second and reuse after deletion.
- The computed screen test checked all 65,536 host pixels and three client samples. The [four-player test](../Tools/E2Benchmark/weighted/README.md) measured chip execution separately. Dedicated hosting, physical menu input, every individual device setting in multiplayer, saved-game loading and public-server CPU and bandwidth remain unverified.
