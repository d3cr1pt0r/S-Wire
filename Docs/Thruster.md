# Thruster and Vector Thruster

21 December 2026 · s&box 26.12.18 · Linux editor · isolated copy of S&Wire

The [plan and baseline](ThrusterPlan.md) record the original behavior, regressions and acceptance criteria. The reference is [Wiremod d2535e0ae77755695079c32d7b75c7dba528f3ce](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua). The comparison covers both stools and entities, the tool loader, base entity, WireLib spawn and weld helpers, shared force clamp, client thruster library and `effects/thruster_ring.lua`. The named sound list comes from [Sandbox's Thruster tool](https://github.com/Facepunch/garrysmod/blob/master/garrysmod/gamemodes/sandbox/entities/weapons/gmod_tool/stools/thruster.lua). Garry's Mod behavior was read from source.

## Changes for existing builds

- New placements sit flush. On a wall at zero rotation, local X points down and Z points away from the surface. Existing saved roots and joints keep their poses. The small, medium and large industrial meshes turn independently so their bells face out.
- **Sideways vector loads can change or reverse steering torque.** The force now acts on the top face, above the local center of mass. Changing housing can change the lever arm. Check vehicle balance after upgrading.
- Each tool still defaults to the small thruster and a limit of 10. Both pickers contain Models, Suggested and Devices, with 40 distinct housings. Speed sensor is also in the vector Models tab. Existing chip bodies load. Retired tool selections and copies fall back to the small thruster.
- Force defaults to 1500 with range 1–10000. Minimum and maximum default to 0 and 10000 and each spans −10000 to 10000. Bidirectional and both water environments start enabled. The standard placement tool uses whole steps and vector uses hundredths.
- Standard restores those power and water settings with Fire, Same as above water and sound Off. Fine control sets force 150 and Plasma. Submarine sets underwater-only operation with Bubbles and Machine. All three leave the model, mounting options, direction settings and input layout alone.

## Thruster

**Matches.** One click places or edits. Right-click copies. Positive A pushes into the support. Magnitude must exceed both 0.01 and Force Min. Reverse requires Bidirectional. Force Max caps the signed input from above. Both signs act at local (0, 0, max Z). Reversing moves the emitter to the bottom and points it back. There are no normal outputs.

**S&Wire choices.** A takes priority over Mul, then Activate minus Reverse. Power defaults to 1 and spans 0–4. The load remains Force × capped input × 50 × Power with the existing safety bound. Housing height affects placement and the force point only. Wiremod's scalar height factor and Source response clamp have no direct equivalent here. Welded bodies disable solid contact and remain traceable. Removing their support removes them. Loose bodies stay independent.

**Placement welds.** [Wiremod 7d8a345](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/tool_loader.lua#L342-L363) calls the action Weld and the world option Allow Weld to World. Its [placement helper](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/server/wirelib.lua#L946-L961) creates a separate constraint. S&Wire keeps the per-tool Weld switch and starts with Allow Weld to World enabled. With Weld on, map placement creates a removable weld when allowed and freezes the thruster otherwise. Sandbox Weld reload destroys the object holding each matching joint. Shared placement gives the joint its own child so the device, its rigidbody and its cables survive. Older rigid placement joints on the device move to a child on load. The host tracks support deletion separately from unwelding.

**Regression check.** In `Tests/thruster.csx`, `CheckPlacementUnweld` uses simulated reload on the Sandbox Weld tool against a prop carrying a wired thruster and gate. Check that both devices keep their cables, the thruster receives a new value and regains solid collisions, and deleting the prop afterward leaves it alive. `CheckThrustRestore` checks both thruster types against a saved root joint and deletion of a still-welded support.

**Evidence.** The initial scalar regression fixture failed seven checks. [Editor tests](../Tests/thruster.csx) now check three preview and spawn axes at 0° and 45° on four normals, contact and joint coordinates within 0.001 units, a third solid prop crossing the housing, selection by trace, input priority, power release and support cleanup. The 40 swaps retain the joint. On four main housings at 1.25× scale, both signs and 50 choices are checked against the upper load point, outlet and particle motion, including absence for Off. Partial immersion switched to bubbles, disabling underwater stopped the device and returning to air restarted it. A custom large mesh used the large outlet.

A Play toolgun click on a rotated plate matched the selected point at printed precision. Under load the observed gap was about 0.0026 units or less. [Scalar Play](../Tests/Play/thrust.csx) passed wired forward, reverse, off and undo. Camera inspection covered the four main housings and comparison of flame textures. The final Fire treatment uses the continuous side flame.

**Open checks.** Listen for level and repeat gaps, inspect the final variants on walls and ceilings, and test partial immersion in irregular water. The host samples the center and eight corners when water settings differ. A thin volume between samples can be missed.

## Vector Thruster

**Matches.** Positive Mul pushes opposite the exhaust. Negative Mul reverses load at the same upper point, keeping the outlet and exhaust aim. A held device or support suspends drive. Local rotates with the mount, World stays fixed and mixed restores the original Z after rotation. Use Magnitude uses the resulting length. Pitch and Yaw are degrees with (cos P cos Y, sin P, cos P sin Y). No direction means idle. A wired zero angle is a command.

**S&Wire choices.** Quick placement stays the default. Rotate before welding stores a local contact frame in the player's tool and shows a non-driving preview. Move the mouse, hold Shift for 45° increments, then click again. R, right-click, changing tools or losing the target cancels. Only confirmation creates the device and undo entry. The arrows illustrate X = 1 and Mul = 1 during rotation and show the actual command when aiming at a running device.

Vector wins over Direction, then XYZ. Changing layouts keeps Mul and Entity, removes incompatible wires and waits for a new direction. Force × multiplier is limited to ±abs(Force Max) before multiplying by 50. At 1500 and −10 this gives −500000 versus upstream's −750000 before response clamping. A connected Entity redirects the single load to an authorized body at the same world point. Invalid targets stop drive. The extra ports and symmetric cap are intentional. See [mode tests](ModePortEvidence.md#25-vector-thruster).

**Evidence.** The editor tests cover an offset mass center, all 18 combinations of three spaces, two strength modes and Mul 2, −2 and 0 on a tilted mount, steering, the reverse cap, redirected load, lost target, snap and support loss. Each of four free housings matched an independent load at the upper face. Loading at the root gave opposite spin at equal linear speed. The welded plate also matched the upper reference. Unwelding restored contact.

[Staged Play](../Tests/Play/thruster-mount.csx.in) passed reload and holster cancellation, preview without spawn, a translated and rolled support between clicks, initial contact within 0.001, motion under load, pickup pause, release and support cleanup. The observed moving gap was 0.0124 units or less against a 0.05 test limit. [Vector Play](../Tests/Play/thruster.csx) covered 12 previews, a bent Mul wire, inspector and tool edits, zero Yaw, rewiring Z, acceleration and idle coast, then undo.

One replay in the crowded fixture moved sideways and failed both acceleration and coast checks. The final free-body phase explicitly disables solid contacts and lowers Force to 5. It measured velocity (0, 0, −10) at load 250 and (0, 0, 0) after clearing the command. A separate contact-free probe at Force 1500 measured (0, 0, −3000) at load 75000 and zero coast. These checks isolate the force response. The source of the earlier external motion was not independently identified.

**Open checks.** Hand-test mouse feel, Shift and preview readability. Verify remote ownership changes during staging and redirection, and repeat the water and visual matrix on a rotating vector assembly.

## Shared presentation and substitutes

Both devices use [local particle systems](../Assets/swire/plume.csx) with world-space emission. The host chooses the active effect and applies force once per fixed step. Each viewer follows the replicated state, maintains one local plume and one sound handle when selected, and clears both on stop or disable. The loop retries a finished sample. A disabled environment mutes sound too. Effect IDs 0–4 and sound IDs 0–4 keep their previous meanings.

The shipped Sandbox `entities/thruster/` prefabs provide the outlet offsets. Relative to the seated base, small, medium, large and can use approximately 32.8884, 35.9482, 55.9469 and 8.0777 local units. Other housings use the face center. Outlet correction stays independent of the physics point.

All 48 selectable Wiremod effects have named equivalents. Thruster and Sparks are retained as additional choices. Off maps to No Effects. Underwater adds Same as above water. The following are s&box substitutes for the original artwork, shaders, particle timing and motion.

| Choices | Local treatment |
|---|---|
| Thruster, Fire, Flamethrower, Jet Flame, housing color, blue, red and purple jet variants | Side or overhead flame sprites with different speed, size and tint |
| Smoke, random and housing color smoke, Exhaust and housing color exhaust | Expanding smoke sprites |
| Fire and Smoke, Fire and Smoke Huge | Smoke sprites fading from fire color to gray |
| Plasma, Colors, random and housing color variants, Color and Magic | Tinted glow particles with alternating colors or white sparks |
| Rings, growing, shrinking, Five Growing Rings, Bubbles | Soft ring or wave sprites with different growth and velocity |
| Magic, random and housing color magic, Sparks, More Sparks, Spark Fountain | Spark sprites with varying spread, rate and color |
| Blood, Water and Strider Blood in small, medium, big and huge sizes | Red, blue or amber droplet sprites |
| Money, Sperm, Feathers, Candy Cane, Gold Star, Souls, Comic Balls, random and fire-color balls | Locally drawn icon sprites |

Sound Off is silent. The four existing sound events supply pitched alternatives for all nine named Sandbox sounds. Steam uses Thruster, Dropship uses Rocket, Elevator and Machine use Buggy engine, and Zap, Beam, Energy, Ring and Resonance use Physics gun. The editor resolved every selected sound resource. Different pitches share recordings.

## Integration evidence and reproduction

- Regenerate with `python3 Tools/build_devices.py`, then run `python3 Tools/check.py`. In an isolated editor project run `python3 Tools/check.py --editor "$SBOX"`. Run `SWireTest17736dbcde50` passed 63,011 checks including 1,690 E2 signatures and 143 catalog devices. The focused set passed 1,432 checks.
- [Restore tests](../Tests/thruster.csx) clone both wired assemblies and deserialize simulated older records with new fields removed. They check independent joints, chip bodies, saved orientation, cables, default water settings, legacy Pitch, deletion in both directions and preservation of the original assembly.
- Start a fresh isolated `swire_testing` host for each Play case. Use `python3 Tools/play_modes.py thrust "$COPY" "$SBOX"` or replace `thrust` with `thruster` for vector. For the staged check copy the mount fixture as a temporary script into the isolated Assets directory after Play starts. Stop Play before removing each script.
- For [network Play](../Tests/Play/thruster-network.csx.in), inject the script in the isolated copy with STEP replaced by 0, join clients, then use 1, 2 and 3 in sequence. The first client check exposed a sound event ending early. After the retry fix the host and two local client processes each reported −75000 on both frozen devices, one correctly located effect and a playing handle per device. All three reported zero devices and zero plumes after removal. Host-only drive follows the fixed-step guard in [SWDevice](../Assets/swire/core.csx).
- **Remaining for both devices** include reconnecting the same client, a separate machine, a real older world across restart, packaged Workshop testing, manual listening and an independent count of audio voices after cleanup. The multiplayer sample checked replicated state under load. It did not measure a moving assembly across machines. The editor particle tests measure origins and motion. Full visual equivalence and Source acceleration remain unverified.
