# RGB Pixel

Wiremod [7d8a345](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c/lua) defines the tool in `wire/stools/pixel.lua`, the models in `wire/client/cl_modelplug.lua` and the input behavior in `entities/gmod_wire_pixel.lua`. Shared placement and signal delivery come from `wire/tool_loader.lua` and `wire/server/wirelib.lua`.

Choose **Visuals → Indicators → RGB Pixel**. The default is Siren, with 12 model choices including the s&box Cola can. The default limit is 20. Left-click a surface to place a physical pixel. Clicking an existing pixel with the same tool does nothing. S&Wire retains right-click copying, Shift+R model changes and labels. Copying an older medium pixel keeps its model.

The pixel starts black, has no outputs and makes no sound. Each changed input updates its channels. Red, Green and Blue change one channel each. Color sets all three from a vector. PackedRGB uses 24-bit RGB. Decimal RGB uses three color digits worth 24 per step plus three gray digits. Channels round down and display within 0–255. Disconnecting a wire sends zero, so disconnecting Color clears all three channels.

Wiremod uses lit materials for Siren and the medium Pixel. S&Wire keeps the housing lit and adds 35% self-illumination so the signal stays visible in shadow. The remaining 65% responds to scene lighting. This affects the model only. The shared Indicator material defaults to zero emission, and each RGB Pixel sets its own renderer attribute. The host samples vector changes on fixed updates and before numeric writes. Intermediate vector changes between samples may be missed.

## Verification

[Editor checks](../Tests/pixel.csx) cover defaults, copying, blocked placement, decimal and packed values, fractional channels, mixed inputs and disconnects. In single-player scripted Play on `swire_testing`, six Sirens and six medium pixels received PackedRGB values 16711680, 65280, 255, 16744448, 16777215 and 0. An angled camera showed highlights on the Sirens and shading across the colored faces of the medium pixels. The white medium pixel lost detail in direct sunlight. With the directional light disabled, the colors stayed visible under ambient lighting and black stayed near black.

To repeat, capture the same camera with the sun enabled and disabled. Check for changes in shading across the orange model and for visible color in shadow. Scene lighting affects the final image, so screenshot RGB values can differ from the wire input.

Physical tool input, other models in shadow, duplication with live wiring and late-joining clients remain unverified.
