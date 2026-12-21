# Debugging Tool HUD

## Reference and scope

Wiremod revision `d2535e0ae77755695079c32d7b75c7dba528f3ce`

- The [tool](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/weapons/gmod_tool/stools/wire_debugger.lua) enables both aimed ports and vertical watches by default. Aiming shows input names and types on the left, with connected inputs in red, and outputs on the right. [Shared port tables](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/wireshared.lua) supply the two lists.
- Left-click adds a device once to the player's watch list, right-click removes it and reload clears the list. Wiremod also offers context menu actions and [single-player click forwarding](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/tool_loader.lua). Watches survive tool switches. The server prunes stale entries and sends changes every 50 ms in single-player or 100 ms in multiplayer. Each device has a name, index and separate input and output groups in [port order](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/server/wirelib.lua) with [type-specific values](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/server/debuggerlib.lua). Vertical mode gives each port a line. Watches clear the tool hints and use 14-pixel line spacing.
- S&Wire shows live values while aiming, a dash for disconnected inputs, numbered pins and optional owner-only [Trigger zones](TriggerPreview.md). Keep the 150 ms local poll, host access checks, 4096-unit range, eight-pin limit, short values and Shift + F shortcut. No placement, copying, wiring changes, sounds or physics are involved. Context menu actions and additional type formatters are outside this HUD fix.

## Regression and acceptance checks

Before the fix, a valid gate trace with the saved **Show ports while aiming** preference off produced two empty labels. A left-click placed the entire eight-input Add gate on one line over the tool instructions. The previous tool test checked for a value only after pinning, so a watch could satisfy the check even with both aimed panels empty.

| Workflow | Expected result |
|---|---|
| Aim at a connected gate before clicking | Show the device, the wired value, a dash for a free input and the output on their respective sides. Looking away clears both. |
| Disable aimed ports, pin a Trigger, switch tools and return | Keep pinning and zone previews independent of aimed labels. Tests restore local preferences before switching tools. |
| Pin twice, then add a second device | Use one compact card per device in pin order, separate inputs and outputs, and omit empty groups. Keep the tool instructions and crosshair clear. |
| Change a wired value and switch to wiring | Update both displays without another click. Keep only the live watches after switching. |
| Unpin, press R or delete a device | Remove the appropriate cards and zones. Leave unrelated watches intact on a single removal. |
| Inspect in Play | Check both layout choices, long port lists, several pins, tool hints and label readability. With two players, verify that each sees only their own selections. |

## Settings and verification

Sandbox loads tool properties when enabling a mode and saves them when disabling it. The old Trigger test switched tools with aimed ports off and restored the preference later. A separate Play probe also left the setting off. During reproduction, the legacy values on disk reverted to off while the test editor still had both on. The updated tool uses new property names for just these two preferences. **Show ports while aiming** and **One port per line in watches** start on after the update. Players who prefer pinned values only or compact rows can turn the corresponding option off again.

- [Tool checks](../Tests/tools.csx) use a traced gate before the first click, then exercise pinning, duplicate suppression, unpinning, clearing, range, an 81-input relay, tool switching and Trigger zone independence. The tests restore temporary debugger and Trigger settings before disabling the tools.
- Scripted single-player Play on s&box editor 26.12.18 showed the gate input and output at 49 before pinning. With the same source driving A and B at 21, the aimed gate and its pinned card showed 42. The source had its own output-only card. Camera captures also covered compact rows and eight watches. Deleting watched relays left the other cards updating with the Wiring Tool selected.
- Physical mouse and keyboard interaction, remote clients and a published Workshop build remain unverified. Long lists are shortened with an ellipsis. Very long individual values can still wrap.
