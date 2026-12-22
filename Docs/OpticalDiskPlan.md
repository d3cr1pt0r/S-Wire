# Optical Disk, Disk Lock and Optical Head

22 December 2026 · Stages 1–3 implemented · Manual and client visual checks open · Starting revision `5aba70127ab4087d779021ee349684450ca8231a`

## Handoff after stage 3

- **Stage 1 implemented.** Four disk sizes, nine finishes, movable ring collision, placement and settings, sparse 512-slot blocks and duplication are in place. See [disk geometry and placement](../Assets/swire/disk.csx), [layout and storage](../Assets/swire/disklayout.csx) and [the verification report](OpticalDisk.md#verification). The editor suite passed 65,516 assertions. Scripted single-host Play passed with 19 disks.
- **Stage 2 implemented.** The original spindle model, both placement routes, host capture, paired signals, release and cleanup are in place. [Stage 2 verification](OpticalDiskLock.md) covers 65,557 editor assertions, single-host Play and a second local client. The local disk profile now has Weld off.
- **Stage 3 implemented.** [Head verification and differences](OpticalDiskHead.md) covers the four housings, host tracing, full block transfers, command cells and [E2 example](Expression2-Examples.md#disk-sector). The suite passed 65,653 assertions. Scripted Play recovered both values after moving the disk to another lock. The staged package passed local optical checks. Both peers passed the state and permission checks.
- **Still open.** The additional client mounted the older Workshop item without the Medium and spindle meshes. Recheck client visuals with a current package. Physical placement, pickup, live preview, contact audio, the oversize paste notice and Garry’s Mod comparison remain open. No publication was performed.

**Player goal.** Place a recognizable, removable optical disk on a spindle. Aim a head at the recording surface, write a number, move to another track, then return and read it back. Move the disk to a second reader and recover the same data. An E2 controller should also be able to transfer a whole block when a requested sector passes the head.

**Evidence at planning time.** Source and asset inspection only. [Earlier scripted Play](ComponentParity.md#evidence-and-limits) covered capture and release. It does not settle alignment, disk capacity, transfer semantics or manual use. Work through the phases in order. For each, reproduce the current gaps first, add the checks below, implement, run automated checks and Play, then record results and remaining gaps before advancing.

## Reference and scope

Use the inspected [Wiremod archive at 7d8a345](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c). Paths below are relative to that revision.

| Source | What it establishes |
|---|---|
| `lua/wire/stools/cd_disk.lua`, `lua/entities/gmod_wire_cd_disk.lua` | Model and skin selection, prop sampling, setup, capacity, overlay and duplication |
| `lua/wire/stools/cd_ray.lua`, `lua/entities/gmod_wire_cd_lock.lua`, `lua/entities/gmod_wire_cd_ray.lua` | Both placement actions, capture and release, tracing, buffer, registers and outputs |
| `lua/wire/client/cl_modelplug.lua`, `lua/wire/tool_loader.lua`, `lua/wire/server/wirelib.lua` | Laser model list, create versus update, surface offset, attachment, limits, undo, cleanup and wire restoration |
| `lua/entities/base_wire_entity.lua`, `lua/wire/client/cl_wirelib.lua` | World tips, duplication hooks and the entity-colored tracer clipped at the first hit |
| `models/venompapa/`, `materials/venompapa/wirecd/` | Four disk models and one lock, each with MDL, VVD, DX90 VTX and PHY files. Nine disk finishes and a lock material. Archive LICENSE matches the bundled text byte for byte. |

Keep all three Memory menu entries, tool IDs, prefab paths, existing server controls (20 of each by default), host permissions, labels and ordinary S&Wire settings copy. Neither the disk nor lock supplies a motor. No component-specific sounds or ejection effects appear in these sources. Test normal physics audio separately.

## 1. Optical Disk

**Stage 1 checkpoint.** [Implementation, evidence and open checks](OpticalDisk.md). The following gap describes the pre-implementation baseline.

**Original gap.** [Tool defaults](../Assets/swire/memory/tools.csx) and [model names](../Assets/swire/models.csx) identify housing 38 as RAM for both disk and lock. The [disk prefab](../Assets/swire/memory/cd_disk.prefab) starts with a rectangular box. [SWDisk](../Assets/swire/storage.csx) clamps radius to 16 tracks within seven units, assigns 64 sectors per track and stores 1,024 floats. The center is readable. There is no density, hole, stack geometry or disk-specific data copy. Upstream the disk itself has no ordinary Wire ports.

### Physical model and settings

- Extend [the existing importer](../Tools/import_wire_models.py) with a scoped optical conversion and document provenance in [model credits](../ThirdParty/Wiremod-models.md). Its normal first-skin, bottom-aligned box approach loses skin choices, original coordinates and the center opening. Preserve the source basis and pivot separately from the mounting offset. Inspect PHY hulls and compare against visible meshes. Use compound convex ring sections for movable disks where needed. A single convex hull fills the hole.
- Add stable model keys without renumbering other housings. Update [the generator](../Tools/build_devices.py), picker, prefabs, ghost, mounted renderers, collision and physical bounds together. Use named **Small, Medium (default), Large, Huge** choices and nine finish thumbnails named after inspecting the artwork. Use identical choices in Q and inspector. No raw asset paths or skin indices.
- Left-click places or updates. Upstream update calls Setup on the existing model. Keep model choice for new placements, preserve data on settings updates and explain when a layout change makes old sectors unreachable. Right-click a disk to copy settings only. Upstream right-click on a physics prop samples its model and skin. Support validated mounted prop models with usable bounds, preview and server validation. Record rejected or unavailable assets as differences.
- Show **Block spacing** (1–16 units, default 4, smaller means denser) and **Inner radius** (1–48, default 10). Upstream Setup accepts integer spacing 1–64 and nonnegative radius. Distinguish tool limits from valid imported values. Show tracks, first usable track, sectors per stack, stacks and bytes per stack in preview and world tip. Warn on zero usable tracks. The logical exclusion radius is quantized and does not resize the mesh hole.
- Make loose placement obvious. The [shared placement tool](../Assets/swire/placement.csx) defaults to Weld on and the current lock rejects fixed disks. Recommend Weld off for new disks only, as for plugs. Retain explicit weld placement. Check saved preferences and show a useful hint when a disk cannot seat.

### Storage and acceptance

Derive geometry once per setup from source-space bounds. Call spacing `p`. Tracks end before `floor(min(width, depth)/(2p))`, start at `floor(innerRadius/p)` and contain `floor(2 × 3.1415926 × track) + 1` sectors each. Cache prefix sums. Stacks count is `max(1, floor(height/p) + 1)`. Use sparse blocks keyed by stack, track and local sector. A block holds 512 numeric slots. Wiremod calls the stride 512 bytes but stores Lua numbers. Preserve numeric values. Replace the whole block on transfer and never share mutable buffers.

| Model | MDL hull width × depth × height, rounded | Expected tracks / sectors per stack at defaults if hull equals runtime bounds |
|---|---|---|
| Small | 40.81 × 40.98 × 3.08 | 5 / 58 |
| Medium | 70.62 × 70.92 × 3.09 | 8 / 172 |
| Large | 100.47 × 100.90 × 3.13 | 12 / 413 |
| Huge | 200.71 × 201.57 × 3.13 | 25 / 1,889 |

- **Automated.** Check every model and skin mapping, default Medium first track 2, one stack, 88,064 bytes per stack under the stated bounds. Cover empty layouts, spacing 1 with multiple stacks, rotated transforms and sparse reads. Test setup, save and paste with negative and fractional values at offsets 0 and 511. A pasted disk owns an independent copy. Validate payload size, indices and finite values on the host. Reject oversize copies visibly without truncation. Test settings copy leaves contents alone.
- **Play.** Compare actual bounds and traces against Garry’s Mod before treating the estimates as reference measurements. Place every size on floors and walls, inspect all finishes on both faces, roll and pick up a loose disk, check rim, hole and ghost alignment. Verify copy, update, undo and paste after deleting the original. Use direct memory fixtures until the new head is available.

## 2. Optical Disk Lock

**Stage 2 checkpoint.** [Implementation, evidence and open checks](OpticalDiskLock.md).

**Original baseline.** [SWDiskLock](../Assets/swire/storage.csx) already has an initial 0.25 s delay, distance 16, fixed joint with collisions disabled, break force 5,000, two-second release delay, and ownership checks. It compares origins and waits one second between empty scans. Wiremod searches a sphere when empty, with the explicit one-second schedule on the occupied or disabled branch. Verify effective capture timing and candidate distance in motion. Do not equate the engines’ force scales.

- Import `wirecdlock.mdl` with its original spindle origin. Source hull Z spans about −0.47 to 5.83. Offset the mount from the support and snap disk origin and rotation to the spindle in source coordinates. Keep the beam clear of the hub outside the actual lock geometry. Validate seating before moving a disk and roll back failed joint creation.
- Retain the standalone tool. Restore right-click lock placement from Optical Head on a valid surface, with normal preview, limit, permission, weld, undo and cleanup handling. Avoid duplicates on an existing lock. Keep right-click copy on an existing head and show both actions in context.
- Host owns one joint per pair. Keep loose, editable, locally simulated candidates only. Resolve competing disks deterministically. Treat this as a deliberate safety adaptation. Publish `Locked` and `DiskEntity` together, retain `Out` as a numeric alias. `Disable >= 1` releases and prevents capture. Clear both references, collision suppression and outputs on release, break, deletion, permission loss and shutdown. Wait two seconds after release or break before reacquiring. Do not serialize a live joint as disk contents.
- **Automated.** Extend [CheckDiskLock](../Tests/original.csx) with boundary and moving candidates, two disks, two locks, blocked ownership, frozen and welded disks, failed attachment, disable threshold, break, cleanup in both deletion orders and reacquisition timing. Verify actual downstream entity and numeric signals.
- **Play.** Use both placement routes, rotate the support, seat all four sizes, pull the joint apart, release via a Button, undo and paste the assembly. Check for vibration, clipping, stale collisions, duplicate joints and lost data. Confirm a fixed lock holds the disk still and a driven mount moves both together.

## 3. Optical Head

**Stage 3 checkpoint.** [Implementation, evidence and open checks](OpticalDiskHead.md).

**Original baseline.** The default Beam Caster (302) already exists. Offer Wiremod’s four named choices of Range Sensor, Siren, Beam Caster and Mini LED. [SWDiskHead](../Assets/swire/storage.csx) starts with Read on. Stage 1 updated its stack, sector and linear address reporting. It transfers only slot zero and lacks the head’s memory interface. [Shared tracing](../Assets/swire/core.csx) caps length at 8,192 and draws a fixed orange-red line.

### Trace and signals

- Start Read and Write off. Trace from the source origin along local up, ignoring self, stopping at first obstruction. Use Range 64, tool range 1–512 and wired clamp 0–32,000. Scope the extended trace to this device. Wiremod requests 0.01 s Think intervals. Sample on host simulation ticks, measure actual cadence and document skipped sectors at speed. Avoid repeating a stale physics sample.
- Transform the hit back into the original disk axes. Compute `track = floor(radius/p)`, `angle = fmod(3.1415926 + atan2(x,y), 2 × 3.1415926)`, `LocalSector = floor(angle × track)`. Use `Stack = floor((z - (-minZ))/p)`, forced to zero for a single stack. Wiremod subtracts the stored start height. Check both faces and the angle seam with source fixtures.
- `Sector = Stack × sectorsPerStack + prefix[track] + LocalSector`. `Address = Sector × 512`. Report these plus `Track` and `Stack` even while idle. `Data` reports buffer slot zero, also mirrored to S&Wire `Out`. On miss, zero coordinates and disk telemetry, retain the buffer. Upstream stores DefaultZero but never reads it in Think. Keep S&Wire’s explicit **Default Zero** option to clear displayed data on miss without erasing the buffer.
- Match head and beam color together. Idle white, Write exactly 1 blue, other active states red. Nonzero Write takes precedence over Read even for nonbinary values. Keep **Show laser** as a visual-only switch. Verify clipping, zero range, state changes and cleanup on both clients.

### Head memory contract and checks

Expose the existing typed Memory connection through a compatible endpoint. Resolve the name conflict between the numeric Read input and the memory Read method without changing external port names. Enforce host write permissions on every transfer, including immediate commands. Replicate visible state only.

| Head cells | Behavior |
|---|---|
| 0–1 | Write and Read enables |
| 2–7 | Global sector, local sector, track, stack, global address, address within stack |
| 8–9 | Ready and continuous. Writing 8 attempts an immediate job. Clear ready only after a successful one-shot transfer. |
| 10–14 | Wait for in-stack address, target address, wait for track and local sector, target local sector, target track. Both enabled filters must match. |
| 21–24 | Angular velocity Z, angle, radius and relative height |
| 25–32 | Spacing, sectors per stack, tracks, first track, 512, bytes per stack, total block count and disk entity ID. Cell 31 stores blocks despite its upstream comment. |
| 0–511 generally | Upstream allows reads and writes across the command area. Unset cells read zero. Refresh computed telemetry from actual hits. |
| 512–1023 | Shared read/write buffer. Floor addresses, return zero for empty slots, remove zero entries and reject out-of-range writes. |

Wire changes to Write, Read or Value arm continuous mode. Value sets slot zero. Avoid rearming every evaluation when a wire is unchanged. Read loads a full independent block, including zeroes for absent entries. Write replaces it. Never write via an old hit after a miss, invalid track, disk swap or permission change. Upstream leaves the outer track check commented out and can retain an old job target on an invalid hit. Reject out-of-layout transfers and document this deliberate difference.

- **Automated.** At default spacing, source XY (0, 13) on stack zero yields track 3, local sector 9, global sector 22 and address 11,264. Check quadrants, seam, first/last tracks, stacks, occlusion, disk swap and miss while armed. Test all register groups, one-shot waits, both enables, continuous overwrite, slot 511, zero clearing, stale targets and forbidden writes. Verify idle telemetry never edits a disk.
- **Play.** Place a head facing the annulus. Set Value to 42, pulse Write, move away, then enable Read on another head over the same spot. Confirm 42 there and zero on an untouched track. Check the first head’s buffer alone cannot produce a false pass. Rotate the mount under a stationary head and use E2 to write a second slot only at the requested sector. Release and reseat at a second lock, read both slots and compare indicators with the beam and world tip.

## Storage format and release checks

- **One format for all optical components.** Replace the fixed 16 × 64 layout outright. No backwards compatibility, migration, format detection or alternate behavior for existing builds. Older saves, duplications and scripts that rely on the previous layout or head defaults may break.
- Use linear slot addresses for the S&Wire disk extensions `AddrRead`, `Out` and `Memory`. The head’s Address plus offset accesses the same data. Replace the [Disk sector example](../Assets/swire/e2/examples.csx) with one wired to **Head ← Optical Head.Memory** with setup, activation and register explanations. Verify precision at the largest addresses supported by S&Wire floats and test bus access.
- Update Q and inspector **How it works**, world tips, [Guide](Guide.md), [E2 examples](Expression2-Examples.md) and [parity record](ComponentParity.md). Show valid targets, actual capacity and which settings affect existing data. Verify changing a skin or copying settings preserves cables. No existing port needs removal.
- Run `python3 Tools/check.py`, regenerate twice to check stable assets, compile in the editor and run the full addon suite. Extend [storage](../Tests/storage.csx), [original](../Tests/original.csx) and [E2](../Tests/breen.csx) checks. Replace center-hit and track × 64 assertions with checks for an excluded center, variable sector counts and buffered transfers. Validate a clean packaged mount for missing meshes, collision and materials.
- Record automated results, scripted Play, physical input, screenshots, audible checks, Garry’s Mod comparison and two-client evidence separately. Test late join during transfer, ownership changes, unauthorized edits and deletion while locked. Measure idle and active simulation cost, sparse storage growth and paste size on Huge at spacing 1. Keep unavailable checks open and list intentional differences alongside verified matches.
