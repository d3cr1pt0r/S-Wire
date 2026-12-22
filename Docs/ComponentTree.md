# Component tree

The reference is [Wiremod 7d8a345](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua/wire). In that tree, `client/wiremenus.lua` orders the categories, `tool_loader.lua` records primary and extra locations, and `client/customspawnmenu.lua` creates one node per slash-delimited path before adding tools. See `stools/cam.lua`, `stools/keyboard.lua` and `stools/weight.lua` for dual locations. A folder opens or closes independently. A leaf activates a tool and its settings. Wiremod starts collapsed, remembers branches, supports expanding all and omits aliases from name search.

The scope here is browsing the S&Wire catalog in Q and the context menu. Keep the native search button and show matches in their branches. Keep the current tool visible when it changes. Preserve open folders while the menu lives. Wiremod's cookie storage, favourites, context actions, menu preferences and search ranking are outside this change. Server controls remain in Utilities. No changes to device behavior or the separate gate operation picker.

## Acceptance checks

- Compare every path with the generated catalog and guide. Check all ten root categories, nested folders before direct tools and all three alternate locations. Both locations must select the same tool.
- Open Physics and Force, close and reopen Physics. The tool must stay equipped and Force must retain its state. Expand all and collapse all should also affect nested folders.
- Search for a component, a folder and an unknown name. Check that results open automatically, names appear once and clearing restores the previous view. A selection made in search should be visible after clearing.
- Select a nested device, switch to Gate, pick an operation and inspect a device. Verify selection, help and settings, including recycled rows.
- In Play, inspect the sidebar and settings together, check scrolling, search, folder and leaf clicks and compare light and dark themes.

## Verification

[CheckMenuCategories](../Tests/original.csx) checks the hierarchy and aliases. [CheckWireTab](../Tests/devices.csx) exercises the real Sandbox tab, selection, nested expansion, filtering and the gate picker. [Tools/check.py](../Tools/check.py) compares the generated menu with the spawn assets and the guide.

In the local `swire_testing` Play scene, scripted UI events selected Multi-segment LCD, Servo through the native search field, Keyboard, Wiring Tool, Gate, Thruster in the context menu and Digital Screen. Expand all, scrolling to the last row, Collapse all and both themes were exercised. After a label was clipped in the first light-theme capture, the nested folder icons were removed and Keyboard Interaction was checked again in both themes. Physical keyboard and mouse input and multiplayer were not exercised.

Close the pinned menu before stopping Play for the editor suite. Stopping while pinned left `SpawnMenuHost.IsOpen` true in this session and blocked the E2 keyboard tests. After closing the menu and confirming the flag had cleared, the full editor suite passed all 65,930 assertions.

![Digital Screen selected under Visuals and Screens in Play](component-tree.png)
