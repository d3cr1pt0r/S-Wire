# Camera Controller

## Reference and acceptance checks

Baseline S&Wire 153373c. Compare [Wiremod 7d8a34522d78a290c43dc7dd3929e67682ecb65c](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c) in lua/wire/stools/cam.lua, lua/entities/gmod_wire_cameracontroller.lua, lua/entities/base_wire_entity.lua, lua/wire/tool_loader.lua, lua/wire/wireshared.lua, lua/wire/server/wirelib.lua, lua/wire/client/cl_modelplug.lua and lua/wire/flir.lua.

| Area | Wiremod behavior and check |
| --- | --- |
| Placement | Vehicle Control and Visuals, limit 20. Place the Siren on a prop and world, choose a different case, update, inspect, undo and paste. Check solid physics, weld and loose placement. No camera-specific sounds. Check seat links, controls and cables survive a copy without persisting viewers. |
| Settings | Parent-local, client movement, free movement, localized movement, zoom, auto unclip and ignore water off. Draw player and parent on. Personal smooth speed 18, range 4 to 30. Test each switch in tool and inspector, compare two controllers after changing personal speed. |
| Linking | Select controller then right-click a vehicle or attached prop. Choose nearest real chair. Shift repeats. Reload removes one or clears all on controller. Check yellow marks and red, orange, green states. Vehicles array replaces links. Test invalid entries, duplicates, deletion and two drivers. |
| View | Nonzero Activated takes the owner if unlinked or occupied seats only. Test -1, 0, entry, last exit, manual leave, retrigger, competing controllers and removal. On reflects actual viewers. Zero or unwired FOV leaves the player's view unchanged, clamp to 90 and restore on release. Toggle FLIR for one viewer, check heat and cleanup. |
| Pose | Position is world space unless local. Test translating, rotating, changing and disconnecting Parent. Angle or Direction supplies facing. Distance offsets a parented or mouse-orbit camera, not an unparented fixed one. Check free rotation, UnRoll toward parent or horizon, localized versus world orbit and wheel offset limited by MaxDistance (16000 default). |
| Aim | Check first viewer rotation in CamPos, CamAng, CamDir, HitPos and Trace at 0.1 s intervals. Zoom stays local. Test the 16-unit hull from controller, parent or orbit center against a thin wall and water. Ignore constrained assembly and FilterEntities for aim. On release zero all outputs. |
| Wirelink | Exercise writes 1–13 for activation, parent handle, Zoom/FOV, FLIR, XYZ, Distance, pitch/yaw/roll and UnRoll. Exercise 14–22 for the nine switches. Reject unknown addresses and unchanged switches. |
| Compatibility | Retain S&Wire Seat, native Camera feed, owner opt-out, XYZ, Pitch/Yaw/Roll, Magnitude and Vector angle cables. Verify typed Array and EntityList sources. Upstream XYZ scalars belong to old duplications. Zoom and XYZ are legacy aliases for FOV and HitPos. |

Before changes, scripted checks in a disposable scene during Play reproduced no default owner, negative activation ignored, On high without a driver, zero FOV clamped to 1, an unchanged world position when moving Parent and no wall correction for a fixed camera. The existing camera test expected a distance offset without a parent and used a controller with no owner.

## Implementation and compatibility

[Camera Controller](../Assets/swire/camera.csx) shares [seat search and array handling](../Assets/swire/views.csx) with EGP HUD. The host chooses viewers, grants one controller per connection and computes aim. Each viewer supplies their own rotation. The host accepts angle reports only from the first active viewer. Zoom and smoothing are private. Backspace and the tool's Leave camera view button suppress a viewer until a new activation or seat entry. The tool exposes the personal smooth speed independently of placement settings.

- Position, Direction and HitPos use Vector. Angle uses Angle and accepts existing Vector cables. CamAng supplies Angle. Vehicles and FilterEntities accept Advanced Marker lists and E2 Array outputs containing entities. A changed Vehicles list replaces direct links. Seat remains independent. Removing Vehicles clears the list.
- New placements show the owner when unlinked. Turn that option off for a video feed alone. A valid Sandbox Camera can keep On high without a player. Its lens retains Sandbox's 75° default and 1–150° range. Player FOV uses 0–90°. The first viewer supplies aim when a feed and a player share a controller.
- Wirelink writes use the existing E2 access checks. Cell 2 uses the numeric S&Wire entity handle shown in world tips. A wired Parent wins. The tool's Memory tab lists the registers. Saved cable aliases Zoom and XYZ map to FOV and HitPos. This does not import Garry's Mod duplications.
- Aim uses a 1,000,000-unit ray, a five-second assembly refresh and bounded walks of up to 128 bodies and 512 joints. Water uses tagged Sandbox triggers. Native collision, seat input, zoom increments, free movement and smoothing can differ from Source. The Siren is the default, with additional S&Wire housing choices.
- FLIR uses grayscale and local highlights. Draw Player off hides the body, which can still cast a shadow. Breen rejects direct scene object tag edits, so Draw Parent off hides the parent's visible model renderers locally. Other cameras on that client can also lose sight of the parent. Undo, changing parents and release restore the render objects. The player's normal Sandbox view resumes when the override ends.

## Verification

The full editor run SWireTeste89f93d56bcd passed 68,678 checks with zero failures. The generated-device check and source asset validation also passed.

[Editor checks](../Tests/camera.csx) include a fresh tool build, settings copy, live help, typed inputs, negative activation, view contention, FOV release, parenting, orbital math, gradual roll recovery, wall and water hulls, welded blockers, entity filters, empty seat cleanup, serialization and all 22 registers including a real E2 write and distance denial. [Vehicle checks](../Tests/vehicles.csx) cover a seated driver, ejection and native feed alignment.

[Scripted Play](../Tests/Play/camera.csx.in) in swire_testing on s&box 26.12.18 used the placement tool, a negative activation wire and the main camera. An initial active undo check exposed unavailable SceneObjectTags methods. With local renderer visibility the 400-frame rerun passed. The owner view moved up 160 units, then orbited 80 units. The measured vertical FOV changed from 58.72° to 24.37° for an input of 42 and returned to 58.72°. Manual release held while the input stayed high. Reactivation and undo while viewing restored the parent, normal camera and FOV and removed FLIR. Separate camera captures confirmed a bright player against a grayscale scene, the green active Siren, normal colors on FLIR release and the player body disappearing and returning.

Physical mouse, wheel and keyboard input, multiplayer handoff and remote visibility, exact thermal appearance, older saves and full duplicator workflows remain unverified. The scripted leave check invoked the same RPC as the button and key.
