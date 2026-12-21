# Wire Servo

Use **S&Wire → Physics / Force → Servo**. Click the pivot on the face of the arm that should touch the base. Click the base where the pivot should sit. The preview shows the axle in yellow, zero in orange and increasing angles in green. The tool leaves a one-unit gap. Unfreeze the arm to let it move.

Choose **Wiring Tool** and aim at the arm. Connect **A: Angle** to a switch with off value 0 and on value 90. Connect the arm’s **Angle** output to a screen. Toggle the switch to swing the arm a quarter turn and back. The target is relative to the base, so you can mount the assembly on a moving vehicle.

- **A: Angle** wraps in degrees. A new value redirects the arm from its measured pose. Disconnecting commands zero. Leaving A unwired at placement sends no command.
- **B: Direction** chooses the route. Zero chooses the shorter turn. Negative forces increasing angles, positive forces decreasing angles. An exact half turn defaults to increasing.
- **C: SpeedMod** adjusts torque as a percentage. Use −50 for half, 0 for normal, +100 for double or −100 to cut drive. Below −100 the arm follows the opposite route. Load and braking affect the actual speed.
- Set B and C before or in the same fixed tick as A. A steady A leaves the current move alone. **Angle** reports the actual pose immediately and then every 0.3 seconds, even when the arm stalls or gets pushed.

Right-click the arm to copy settings. Left-click to update them, Shift-click to start another placement or press R to cancel a selection. The **Entities** entry alone places an unmounted device. Use the two-click tool to build the axle.

## Settings

Torque starts at 3000, friction at 1 and force limit at 0 (unlimited). **No collision with base** starts on and applies only to this pair. **Wire Extras default** resets these four controls but sets friction to 0. Both lock choices stay as set.

**Start locked** holds the initial pose until the first turn. Changing this setting later leaves the mounted arm alone. **Lock at target** starts off. The arm brakes once when it arrives and can then be pushed. Enable the option before arrival to hold the reached position instead. Undo removes the attachment and its wires, preserving the props.

## Implementation and evidence

The [source inventory](ServoPlan.md) pins Wire Extras Servo 2 at `5cb91c2` and Wiremod at `7d8a345`. The two-click placement follows Motor. S&Wire uses the placed pose as zero, limits speed near the endpoint and tracks actual signed travel across zero, including inverted torque. One host hinge uses equal angular limits to hold a pose, so the same joint handles lock and breakage. The rotor carries the saved local frames, support reference and settings through its Servo child. The host collects one fixed tick of inputs before starting a turn. Clients use the networked props and host tip data.

On 22 December 2026 with s&box 26.12.18 the [editor checks](../Tests/servo.csx) exercised selection, rejection, limits, copy, editing, port order, command timing, angle sampling, loaded acceleration, stopping, pushing, breakage, disabling, undo, deletion, serialization and rotated cloning.

| Test | Result |
|---|---|
| Unloaded off-center lever at 90°, all four lock combinations | Free stops at 89.74°, locked stops at 89.75°. Zero final spin in all four cases. |
| Equal inertial loads at C of −150, −100, −50, 0 and +100 | After three scene ticks, signed spin was −0.5625, 0, 0.5625, 1.125 and 2.25 rad/s. The −150 case traveled the long route and stopped within 2°. |
| Local Play, two tool clicks and actual Wiring Tool connections | A 0/90 switch drove the lever to 89.82° and back to 0.25°. The screen matched the measurements. Both stops had zero spin. The preview, arm orientation, input list and world tip were inspected visually. |
| Local Play, Sandbox duplicator | The 65° rotated copy measured 89.85° and retained its lock, copied base and source. Omitting the base produced an engine warning for the cleared reference and left no extra Servo. |
| Local Play, physics gun with gravity | Mass changed from 10 to 45,678 while held and returned to 10 on release. The pivot gap settled below 0.00004 game units. |

The [Play procedure](../Tests/Play/Servo.md) lists the remaining comparisons. Remote clients, denied cross-owner edits, late joining, listening for effects, sustained changing loads, physical obstruction and release, and exact torque equivalence with Garry’s Mod remain unverified.
