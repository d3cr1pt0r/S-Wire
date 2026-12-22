# Optical Disk · stage 1

## Reference inventory and checks specified before implementation

Use [the plan](OpticalDiskPlan.md#reference-and-scope) for the full source manifest and formulas. Read the disk and ray tools, all three entities, the base entity and the placement, welding and duplication helpers at Wiremod `7d8a34522d78a290c43dc7dd3929e67682ecb65c`. The extracted archive and bundled license match. On S&Wire `5aba7012` a fresh editor clone reported RAM, address 0 at its center, 976 at local (0,13) and rejected a write at 11264.

| Source behavior | Acceptance |
|---|---|
| Memory tool, 20 per player. Initialize creates moving VPhysics, empty memory, spacing 1 and radius 12. The tool immediately sets Medium, skin 0, spacing 4 and radius 10. | Catalog, tool defaults, four sizes × nine skin mappings, named Q and inspector controls. Use the tool defaults directly on a fresh prefab. |
| Left click creates along surface normal with OBB minimum offset, limit, attachment, undo and cleanup. Existing disk gets Setup only. Right click samples a physics prop's model and skin. | Check ghost against placed pivot on floors and walls, loose and explicit weld, sampled mounted prop and bad paths. Copy disk settings without contents, edit without changing size or losing cables. Inspect every finish on both sides, roll, lift, undo and delete in Play. |
| Source PHY contains one convex ledge per disk, closing the visible center. Mesh Z starts above the spindle origin. Source hull includes Z zero. | Keep MDL coordinates for storage and seating on a spindle. Fit compound collision to the visible ring, offset mounts separately by the lower face. Trace hole, annulus and beyond rim, including rotation. Compare with Garry’s Mod separately. Listen for normal physics audio. No disk-specific animation, sound, effect, motor, use action or periodic job. |
| Setup computes prefix counts and overlay without clearing memory. Clamps precision to 1–64 and radius to nonnegative. Tool ranges are narrower. No ordinary disk ports. Ray owns transfers. | Check all four layout totals in the plan, first/last and excluded tracks, zero capacity, dense stacks, transformed hits, sparse reads and whole block replacement. Exercise S&Wire Memory, AddrRead and Out with linear slots including bus and E2. Verify preview and tip update on edits. |
| BuildDupeInfo and ApplyDupeInfo copy numeric block entries, skin and layout independently alongside base wire metadata. No lock reference. | Test offsets 0 and 511, negative and fractional values, changing and restoring layouts, independent paste after deletion, invalid indices, nonfinite values and oversized payload rejection. Separate host, multiplayer and packaged evidence. |

The existing head needs the disk's new coordinate mapping to remain usable. Its command registers, buffer, defaults and beam belong to stage 3. Lock behavior belongs to stage 2.

## Implementation and measurements · 22 December 2026

The [importer](../Tools/optical_models.py) preserves the spindle origin. Each MDL hull starts at Z zero. The visible faces sit above it. Placement offsets the lower face to the target, while storage uses the MDL dimensions in the plan. These are source file measurements. Garry’s Mod runtime OBB and trace comparisons remain open.

| Disk | Key | Mesh inner / outer radius | Mesh Z range | PHY mass | Tracks / sectors per stack at defaults |
|---|---:|---:|---:|---:|---:|
| Small | 440 | 6.161 / 20.159 | 2.046–2.807 | 6 | 5 / 58 |
| Medium | 441 | 6.163 / 35.071 | 1.475–2.799 | 14 | 8 / 172 |
| Large | 442 | 6.187 / 50.000 | 0.932–2.820 | 20 | 12 / 413 |
| Huge | 443 | 6.047 / 100.133 | 0.931–2.821 | 38 | 25 / 1,889 |

At spacing 4 and inner radius 10, all four start on track 2 with one stack. Medium holds 88,064 numeric slots. Local (0, 13, 2) falls on track 3, local sector 9, global sector 22, address 11,264. The UI follows Wiremod’s convention of calling 512 slots a block of 512 bytes. At spacing 1, Huge has 100 tracks, 30,864 sectors per stack and four stacks for 63,209,472 slots. Wire float addresses distinguish every integer through 16,777,216. Beyond that some adjacent slots share an address, though every sector start remains exact.

### S&Wire differences

- Each stock disk uses 32 convex wedges to leave the center open. Standard s&box shading replaces Source material effects. The [fronts](optical-finishes.png) and [backs](optical-undersides.png) show all nine Medium finishes in Play. The backs are mostly plain and the two stripe variants look similar.
- Q and the tool inspector share the size and finish picker. Size applies to new placements. Editing an existing disk preserves its model, contents and connections. Fresh tools start loose. The local profile had **Weld** saved on, which overrides this default. Turn it off before placing a disk for a lock.
- Right-click on a disk copies settings only. Tool controls and copied settings use spacing 1–16 and radius 1–48. Imported layouts accept spacing 1–64 and nonnegative radius. Right-click on a prop samples a mounted model and material group. The host requires one physics part and supported bounds and address ranges. Missing models, bad paths, invalid groups and unsupported geometry are rejected. Instance scale and material overrides are outside the sample.
- The [host storage](../Assets/swire/disklayout.csx) stores only nonzero values by stack, track, local sector and slot. Changing the layout can hide recorded sectors. Restoring it recovers them. S&Wire keeps the linear AddrRead, Out and Memory ports. The old fixed layout has no migration. The existing head handles slot zero and the E2 example uses disk Memory directly until stage 3.
- Each serialized disk supports **4,096 nonzero slots**. Each record stores a packed coordinate, slot and float in 12 bytes, or 16 Base64 characters. This budget applies to saved copies, with no matching cap on live writes. Oversize disks show a warning and serialize an invalid marker. The host rejects the whole paste and requests a notice to the player. Invalid indices, duplicate slots, malformed data and nonfinite numbers also fail validation. Coordinates are checked against the densest possible layout to preserve hidden data.

## Verification

**Automation.** On s&box 26.12.18, the [disk checks](../Tests/disk.csx) passed 164 assertions. The full editor suite passed 65,516 assertions with zero failures. Coverage includes 36 model and finish combinations, picker controls, rotated hole and rim traces, preview transforms, mounted prop validation, layout boundaries, whole block replacement, copy limits, wiring, bus access and E2. The initial run loaded a stale compiled box prefab. Recompiling the disk prefab restored the suite. The disk spawn entry also compiled successfully. Two passes of the optical import, device generation and E2 example generation produced identical source assets. `python3 Tools/check.py` verified 129 spawn entries, 145 tools, 1,130 asset IDs and 792 object IDs.

**Scripted Play.** The [single-host fixture](../Tests/Play/optical-disk.csx.in) finished with 19 disks and zero failures. It drove the placement request with floor and wall normals for every size, updated a Medium disk, copied settings, undid the original and pasted it through the Sandbox duplicator. Finish and values −2.5 and 3.75 at addresses 11,264 and 11,775 survived. A loose Small disk given linear and angular velocity moved 26.87 units along the test platform. An inspector finish selection retained its stored value of 23. To repeat, load the fixture once as a temporary `.csx` under Assets during a fresh single-player swire_testing session. Stop Play before removing it.

**Cost sample.** The [stopped-editor benchmark](../Tests/Play/optical-benchmark.csx.in) used 20 fixed Huge disks at spacing 1, five warmup ticks and 100 ticks per condition in an isolated scene. Mean scene tick time was 0.283 ms idle and 0.494 ms with one write and AddrRead change per disk per tick. The first disk grew from zero blocks to 100 blocks with one nonzero entry each. Its encoded payload grew from 0 to 1,600 characters and serialized object JSON from 17,172 to 18,772 characters. These timings include script overhead and exclude a working head, multiplayer and rendering.

**Open checks.** Physical tool clicks, pickup, live aiming and ghost alignment, audible contact, the actual oversized-paste notification, a clean packaged mount and Garry’s Mod comparison still need verification. Two-client permissions, ownership changes, late join and deletion during lock or transfer also remain open. The scripted fixture supplies target transforms and invokes UI actions directly.
