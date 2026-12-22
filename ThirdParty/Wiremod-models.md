# Wiremod model conversion

The models and artwork in `Assets/wiremodels` come from the supplied `wire-master.zip` archive of [Wiremod](https://github.com/wiremod/wire). Credit belongs to the original Wiremod contributors, including the Beer, Bull, Cheeze, CyborgMatt, Fasteroid, Jaanus and Kobilica asset collections. The archive's [Apache 2.0 license](Wiremod-LICENSE.txt) is included unchanged.

S&Wire converts LOD 0 and the first skin from the MDL, VVD and DX90 VTX files, retaining the original vertices, normals, UVs and triangles. The converter changes coordinate conventions, centers the footprint and aligns the bottom to the mounting surface. Identical meshes share an OBJ file. ModelDoc files map each material slot to a converted VMT base texture. The PNGs contain the largest mip of the supplied VTFs. Source shader effects and alternate skins may differ.

Button caps and switch parts are separated for scripted motion. Dynamic buttons move by changing their height. S&Wire builds box colliders from the model bounds and uses its own interaction code. Original physics hulls and animation sequences are excluded. The 17 external button references and the external MaxOfS2D dynamic button reference have no models in the archive and are omitted. Their previous picker IDs remain reserved.

To rebuild, run `python3 Tools/import_wire_models.py /path/to/wire-master.zip` with Pillow installed. Reopen S&Wire in the editor to compile the generated sources. Run `python3 Tools/check.py` to validate the model references and metadata.

## Character LCD font and symbols

[Wiremod 7d8a345](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c) supplies `resource/fonts/alphalcd.ttf` and the special character polygons in `lua/entities/gmod_wire_characterlcd/cl_init.lua`. S&Wire converts these to monochrome masks in [characterfont.csx](../Assets/swire/lcd/characterfont.csx). Credit belongs to the Wiremod contributors. See the [included license](Wiremod-LICENSE.txt). To regenerate with Pillow and fontTools run `python3 Tools/character_lcd.py /path/to/wire`.

## Character LCD and Multi-segment LCD housings

The LCD conversion uses the [Wiremod tree at 3c19825](https://github.com/whatsavalue3/wire/tree/3c19825b9c0e38ce258daadbbabe01b402dfbff7/models), the revision of PR 3621 used for the display. Its LICENSE matches the included [Apache 2.0 text](Wiremod-LICENSE.txt). Credit for the converted assets belongs to the Wiremod contributors, including Fasteroid, Bull and Beer (five LCD modules), Kobilica (two framed monitors) and Cheeze (17 boards in the PCB and PCB2 families).

Run `python3 Tools/import_wire_models.py --lcd /path/to/checkout` from the project root with Pillow installed. [The housing generator](../Tools/lcd_models.py) maps XYZ to Y, −X, Z for modules and boards and to Z, −X, −Y for framed monitors. It centers the bottom on the mount and places the glass separately to preserve the modules’ pins and logos. The generated ModelDoc, OBJ, material and texture sources live in `Assets/wiremodels/lcd`. The converter verifies and reuses matching Beer resources in the parent directory. Stable case keys and face geometry live in [cases.csx](../Assets/swire/lcd/cases.csx).

The three flat panels and seven interactive housings are original S&Wire meshes generated from simple solids. They use native colors and the interactive profiles of the external models. The [source inventory](../Docs/MultiSegmentLCDModels.csv) lists missing external models, the Blacknecro plasma’s unavailable CS Office material and seven optional device faces omitted from this release.

## Device models

The supplied local copy of [Wiremod Port, Workshop item 3856907985](https://steamcommunity.com/sharedfiles/filedetails/?id=3856907985) provides 32 compiled device models and 91 referenced materials and textures. These include work from the Jaanus, Beer, Bull, Cheeze, Fasteroid and Killa-X collections. The files retain their original bytes. S&Wire loads the models from `Assets/models/swire` to keep model and thumbnail paths separate. Their compiled references still require `Assets/materials/wiremod`. Check that shared files remain identical with `python3 Tools/check.py --against /path/to/steamapps/workshop/content/590830/3856907985` before updating either set of assets.

Run `python3 Tools/import_device_models.py /path/to/steamapps/workshop/content/590830/3856907985` to repeat the import. The importer follows compiled resource references from an explicit list of models. The original Wiremod archive license above describes the archive. Redistribution rights for the compiled Workshop resources have not been independently verified.

Sandbox supplies the modular pipe plug, socket base, valve lever, two junction boxes and small thruster through mounted `models/sbox/industrial` paths. S&Wire references those resources directly.

## Optical disks and lock

VenomPapa's four disk models, nine finishes and disk lock come from [Wiremod 7d8a345](https://github.com/wiremod/wire/tree/7d8a34522d78a290c43dc7dd3929e67682ecb65c), under `models/venompapa/wirecd_*.mdl`, `models/venompapa/wirecdlock.mdl` and `materials/venompapa/wirecd/`. The archive LICENSE matches [Wiremod-LICENSE.txt](Wiremod-LICENSE.txt).

Run `python3 Tools/import_wire_models.py --optical /path/to/checkout` with Pillow. The [optical importer](../Tools/optical_models.py) preserves the source spindle pivot, converts LOD 0 at unit scale, maps the MDL skin table to ModelDoc material groups and prints hull, mesh and mass measurements. It uses the original base textures with s&box standard shading. Original Phong and reflection settings may differ. The single solid PHY ledge would obstruct the center. S&Wire uses 32 convex wedges fitted to each visible ring. See [measurements and checks](../Docs/OpticalDisk.md).

The lock uses the original `wirecdlock` texture and spindle coordinates. Its collision radius is reduced for clearance on release. See [lock measurements](../Docs/OpticalDiskLock.md#implementation-and-differences).
