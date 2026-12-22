# Wire Servo

Use **S&Wire → Physics / Force → Servo** to swing an arm to a chosen angle. **Enable Lock at target before moving a load that must stay up.** With the lock off, the arm can fall back under gravity once the turn finishes.

## Build a lifting arm

1. Click the pivot on the face of the arm that should touch the base.
2. Click the base or map where the pivot should sit. Yellow shows the axle, orange marks zero and green shows increasing angles. The tool leaves a one-unit gap. The hinge now exists and you can switch to the physics gun to unfreeze the arm.
3. Return to Servo and click where you want the controller. It can sit on a separate panel. Use the model picker, **Spawn angle**, **Weld** and **Allow Weld to World** just as you would with Motor.

Aim the **Wiring Tool** at the controller. Connect **A: Angle** to a switch with off value 0 and on value 90. Connect the controller’s **Angle** output to a screen. Toggle the switch to turn a quarter turn and back. The target is relative to the base, so the assembly can move.

Left-click the controller to update its settings, right-click to copy them or Shift-click to start another placement. **R** cancels a selection or removes the pending axle. After placement, R on the controller removes it and its axle. R on a prop removes the Servos attached to it that you can edit. Undo keeps the original props. The Entities entry alone creates an unmounted device.

Older two-click Servos keep their original wiring and zero. Aim at the rotating prop to wire or edit those builds. Their saved Torque value becomes Acceleration and their Max Speed defaults to 360°/s.

## Movement and wiring

- **Acceleration** controls how quickly the arm speeds up and slows down. The default is 3000°/s², adjustable from 10 to 10000.
- **Max Speed** sets the cruising speed from 1 to 1440°/s. The default is 360°/s. Short turns may finish before reaching that speed.
- **A: Angle** wraps in degrees. A new value redirects the arm from its measured pose. Disconnecting commands zero. Leaving A unwired at placement sends no command.
- **B: Direction** chooses the route. Zero chooses the shorter turn. Negative forces increasing angles, positive forces decreasing angles. A half turn defaults to increasing.
- **C: SpeedMod** adjusts the speed limit for the next command. At the default speed, −50 gives 180°/s, 0 gives 360°/s and +100 gives 720°/s. The final limit is 1440°/s. −100 cuts drive. Below −100 the arm takes the opposite route, so −150 gives half speed in the opposite direction. Acceleration stays the same.
- Set B and C before or in the same fixed tick as A. A steady A leaves the current move alone. **Angle** reports the actual pose immediately and then every 0.3 seconds, even if the arm stalls or gets pushed.

## Holding and joint settings

**Start locked** defaults on and holds the initial pose from click two until a move. Changing it later leaves the mounted arm alone. **Lock at target** defaults off. With it on, a powered move engages the hinge stop within 0.25° of the target. With it off, the motor brakes before releasing the arm. Set **Friction** to 0 for free coasting or increase it to resist pushing once the motor releases. Friction starts at 1 and goes up to 100.

**Force limit** starts at 0, which disables breakage from this limit. Positive values up to 50000 allow the axle to break even when locked. **No collision with base** starts on and applies only to the mounted pair. **Wire Extras default** resets acceleration, speed, force limit and collision, sets friction to 0 and keeps both lock selections.

## Implementation and evidence

The [source inventory](ServoPlan.md) pins Wire Extras Servo 2 at `5cb91c2` and Wiremod at `7d8a345`. Wire Extras drives a spawned wheel and stops or welds at a crossing. S&Wire uses [Motor’s controller workflow](Motor.md), the placed pose as zero, a speed limit and an acceleration ramp. It uses the original Torque storage key for compatibility. SpeedMod now scales speed.

One host hinge handles motion, braking, locking and breakage. The controller measures relative angle and spin each physics step. It calculates the driven body’s inertia about the pivot and budgets extra torque to overcome gravity. A movable base still receives reaction torque. Separate welded payloads, other constraints and collisions can change the motion. A blocked arm keeps trying until released.

On 22 December 2026 with s&box 26.12.18, [editor checks](../Tests/servo.csx) and [scripted local Play](../Tests/Play/Servo.md) gave these results.

| Check | Result |
|---|---|
| Horizontal axle, gravity, 10 kg and 1000 kg arms | Before the change the heavy arm measured 3.85° and remained unlocked. Both now measured 43.48° during the lift and locked at 89.95°. Both held and returned after doubling the mass. |
| Max Speed 90°/s with C at −150, −100, −50, 0 and +100 | Measured −45, 0, 45, 90 and 180°/s. The inverted turn followed the long route. |
| Movable base, obstruction and release | Equal bodies spun at +0.471 and −0.471 rad/s. A blocked lever stopped at 17.56° and reached 89.78° after release. |
| Placement and lifetime | Checked both cancellations, holstering, retry, limits, controller weld and ports, copy, update, undo, removal and endpoint cleanup. The earlier mounted-arm path still passed wiring, save and clone checks. |
| Scripted three-click Play with a separate controller | A wired 1000 kg arm under gravity reached 89.997° and returned to 359.954° with zero spin. Screen readings matched. The controller and turned arm were inspected visually. |
| Sandbox duplicator and physics gun | A copy rotated 65° retained its lock, controller, remapped pivots and wire. Omitting the base produced cleared GameObject warnings and no extra Servo. The grab changed mass to 45,678 and release restored 1000. The pivot gap settled below 0.03 game units. |

Remote multiplayer, denied cross-owner edits, late joining, physical mouse input, audio and exact Garry’s Mod motion equivalence remain unverified.
