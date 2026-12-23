# GPULib Switcher

Compared with [Wiremod 7d8a345](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua). The inventory and acceptance checks use the following files under lua.

| Reference | Behavior and check |
|---|---|
| wire/stools/gpulib_switcher.lua, wire/tool_loader.lua | Visuals, siren model, model picker, limit 20. Place a solid physics controller, try left-click on it (no update), right-click controller then screen, reload to unlink. Check model copy and weld. No dedicated effects or sounds. |
| entities/gmod_wire_gpulib_controller.lua, entities/base_wire_entity.lua | One Target entity input. Check Screen and Target entities, LocalPosition vector, LocalAngle angle and Resolution number. Start empty, link and check self, change target while wired, disconnect, remove target, relink, unlink and check null and zero outputs. Duplicate controller, screen and marker together and check references stay inside copy. |
| wire/gpulib.lua, wire/wiremonitors.lua | Check the live image follows a moving and rotated target and leaves the original case and wires in place. Compare measured opening and height / 1024. Try a flat prop, another screen and a resized display. Remove controller and verify recovery. Repeat with a joining client and check denied access. |
| entities/gmod_wire_{screen,textscreen,digitalscreen,consolescreen,characterlcd,oscilloscope,egp,graphics_tablet} | Check both rows, wrapped text, pixels, console characters, LCD rows, trace, EGP projection and tablet input at destination. Check state survives switching. |

S&Wire uses the housing's local X up, negative Y right and Z normal. For props it fits the largest face of local bounds. The host resolves links and permissions on fixed steps. Each peer positions the live face. Reload and removal release the route explicitly. The source must have a supported drawing surface. RT Screen, EGP HUD and EGP Emitter are separate tools.

## Adaptations and evidence

The picker uses Siren and Range sensor from the upstream miscellaneous models list in `wire/client/cl_modelplug.lua`. Wide junction substitutes for the Half-Life 2 power box. S&Wire uses its normal placement, weld, label, model-copy and access controls. Missing or inaccessible targets and objects without a usable opening or bounds fall back to the source. When controllers share a screen, the first active route drives the picture and the others report its destination until that route releases. Wiremod lets later target writes replace the current destination.

- `python3 Tools/check.py --editor` passed 71,082 assertions including 62 in `Tests/gpulib.csx`. The focused checks cover the port list, model, help, limit family, eight moving surfaces, EGP projection, tablet coordinates, disconnect, deletion, shared screen reporting and controller cleanup.
- `Tests/Play/gpulib.csx.in` passed in a single-player swire_testing host. Scripted placement and link requests created a Digital Screen, numeric Screen, marker and switcher. A camera sampled red at the destination, green after rotation and a live memory change, green on the original screen after disconnect and green on the target after reconnect. The reload request cleared the screen and resolution.
- Physical tool input, full duplication, player tablet interaction, multiplayer ownership and late joins, and visual inspection of all model and screen combinations remain unverified. The old camera selector and its wires have no migration.
