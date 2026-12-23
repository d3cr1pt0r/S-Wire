# RT Camera and RT Screen review

Updated S&Wire from the d4dd276 baseline using [Wiremod 7d8a34522d78a290c43dc7dd3929e67682ecb65c](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c). Upstream has RT Camera, RT Screen and Cam Controller. The standalone Camera and Camera Monitor entries were Sandbox aliases. S&Wire no longer lists or places those aliases. Native Camera and TV wiring remains available for existing builds, Camera Controller and Display Switcher.

## RT Camera

See upstream [tool](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/stools/rt_camera.lua) and [entity](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/entities/gmod_wire_rt_camera.lua). Compare [placement](../Assets/swire/media/tools.csx) and [rendering](../Assets/swire/views.csx).

| Check | Wiremod | S&Wire |
|---|---|---|
| Place and drive Active with −1, 0, 1 | Initially off. Any nonzero value enables | Off by default. Nonzero enables. Start Active remains an optional unwired override |
| Drive FOV below and above bounds | Initial 80°, integer 10–120° | Initial 80°, whole degrees 10–120° |
| Connect a screen | Camera entity reference, no output | Video output and optional direct link |
| Change settings and duplicate | Initial FOV belongs to the camera. Each viewer chooses resolution, filtering, HDR and slowdown | FOV and Start Active travel with the device. Personal preferences live in swire-rt.json outside placement settings |
| Resolution and HDR | 512 × 512, sliders 128–2048, HDR on | 512 × 512, 128–2048, HDR on |
| Filtering and timing | Pixelized, trilinear or anisotropic, default anisotropic. Skip factor 0.8 times rendered camera count, rounded up | Point, trilinear or anisotropic samplers, default anisotropic. Same ceiling rule using the preceding frame’s distinct requests. A new target gets an immediate frame |
| Two screens, then remove both | Renders active observed cameras. Drops target reference when unobserved | RT screens share one requested target. After a missed request or deactivation the lens stops submitting work. A six-update grace period protects queued Vulkan draws before disposal. Native TV uses a separate Sandbox feed |

## RT Screen

See upstream [tool](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire/stools/rt_screen.lua), [entity](https://github.com/wiremod/wire/blob/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/entities/gmod_wire_rt_screen.lua), lua/wire/wiremonitors.lua and materials/improvedrt_screen/monitor_*.vmt. Compare [shader](../Assets/shaders/swire_monitor.shader).

| Check | Wiremod | S&Wire |
|---|---|---|
| Place, switch Active, lose camera | Big monitor, Normal, initially off, nonzero enables, black on loss | Large housing, Normal, starts off, same wired Active rule and black fallback |
| Choose source | Camera accepts only gmod_wire_rt_camera | Camera accepts Video including Sandbox feeds. Direct link wins |
| Move away | 512 per viewer, player eye position. Server adds camera origin to visibility | 512 per viewer, scene camera position. Remote visibility needs verification |
| Frame image | Scroll X/Y zero, Scale X/Y one, raw values with vertical aspect correction | Same defaults. Finite signed values including zero, with vertical span multiplied by glass height divided by width |
| Change effects | Six common inputs, no outputs. Eleven bundled materials | Eleven named effects. Procedural masks, noise and animation approximate Source materials |
| Change parameterized effects | Projector NoiseScale 8. Combine display and hologram Color1 (0.99 each), Color2 white, ColorPeriod 0.1 | Same parameter names with Param prefix, types and defaults. Shared cables survive. Removed inputs need rewiring on return |

Both upstream tools use lua/wire/tool_loader.lua for create, update, weld and undo, and lua/entities/base_wire_entity.lua for wiring duplication. Both have a default limit of 20 in each project. Upstream offers two camera models and WireScreenModels. S&Wire uses its own housings. Upstream initializes solid physics without shadows and uses the weapon collision group on the camera. Check player collision, placement, model choices, attachment, update, copy, duplication, undo and shadow behavior in Play. Neither upstream device defines dedicated sounds.

## Evidence and remaining checks

The final editor suite passed 68,406 checks (SWireTesta2666c41408d). [Editor regression checks](../Tests/parity.csx) cover unwired defaults, nonzero inputs, angle limits, direct links, signed and zero framing, aspect, disconnect, target sharing and rebuilding, personal defaults and slowdown. [Mode tests](../Tests/modeports.csx) cover all eleven layouts and changing live wires. [Native compatibility tests](../Tests/vehicles.csx) cover the removed catalog entries and existing Sandbox wiring.

Scripted single-player Play on s&box 26.12.18 used freshly compiled prefabs in swire_testing. Both started off. A −1 signal drove both inputs. Two screens shared one lens. A 64 × 64 camera readback of a white card was white with each sampler, black at range 1, white after restoring range and black on deactivation. This verifies signal delivery, not visual differences between filters. An initial shutdown exposed a render-thread exception. After deferring disposal, ten additional on/off cycles completed without that exception. The delay is a grace period, not a GPU fence.

With two distinct active cameras, both lenses were enabled together in 20 of 40 update samples at slowdown 0.8 and 40 of 40 at zero. No mismatched frames or remaining lenses after deletion. These counts measure lens scheduling. [Earlier GPU evidence](ModePortEvidence.md#30-rt-screen) covers effect changes. Physical input, remote visibility, independent client settings, saved build migration, high-load memory use and exact visual correspondence to Source remain unverified. Old per-device resolution, HDR, FPS and range values are superseded by viewer preferences. Existing Video connections, direct links, explicit Start Active settings and named effects remain supported.
