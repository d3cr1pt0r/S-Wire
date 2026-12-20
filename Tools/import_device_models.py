"""Copy selected Wiremod Port assets and their compiled resource dependencies."""
from pathlib import Path
import re
import struct
import sys

# IDs are stored on placed tools. Append new models instead of reordering.
MODELS = """
jaanus/wiretool/wiretool_range
jaanus/wiretool/wiretool_grabber_forcer
jaanus/wiretool/wiretool_beamcaster
jaanus/wiretool/wiretool_speed
jaanus/wiretool/wiretool_siren
jaanus/wiretool/wiretool_input
jaanus/wiretool/wiretool_output
jaanus/wiretool/wiretool_detonator
beer/wiremod/gps
beer/wiremod/hydraulic
beer/wiremod/targetfinder
beer/wiremod/watersensor
beer/wiremod/keyboard
beer/wiremod/numpad
bull/various/gyroscope
cheeze/wires/gyroscope
cheeze/wires/router
cheeze/wires/wireless_card
fasteroid/pointer
fasteroid/computerfan
bull/various/speaker
bull/various/subwoofer
cheeze/wires/speaker
killa-x/speakers/speaker_medium
killa-x/speakers/speaker_small
jaanus/wiretool/wiretool_pixel_sml
jaanus/wiretool/wiretool_pixel_med
jaanus/wiretool/wiretool_pixel_lrg
fasteroid/led_mini
fasteroid/led_nano
led
led2
""".split()


def resources(root, importing=False):
    # Only the model entry points move. Keep all compiled material and texture
    # references at their original paths.
    models = "models/wiremod/" if importing else "models/swire/"
    pending = [models + name + ".vmdl_c" for name in MODELS]
    seen = set()
    while pending:
        path = pending.pop()
        if path in seen:
            continue
        seen.add(path)
        data = (root / path).read_bytes()
        output = "models/swire/" + path[len(models):] if path.startswith(models) else path
        # The RERL block stores resource-relative names. Engine defaults stay mounted.
        if path.endswith('.vtex_c'):
            yield output, data
            continue
        i = data.index(b'RERL') + 4
        offset, size = struct.unpack_from('<II', data, i)
        references = data[i+offset:i+offset+size]
        if b".vmdl" in references:
            raise ValueError(f"{path} depends on another model, review relocation")
        yield output, data
        for ref in re.findall(rb'materials/wiremod/[a-zA-Z0-9_./-]+\.(?:vmat|vtex)\x00', references):
            if b'..' in ref:
                raise ValueError(ref)
            pending.append(ref[:-1].decode() + '_c')


if __name__ == '__main__':
    assets = Path(__file__).resolve().parents[1] / 'Assets'
    for name, data in resources(Path(sys.argv[1]), importing=True):
        out = assets / name
        out.parent.mkdir(parents=True, exist_ok=True)
        if not out.exists() or out.read_bytes() != data:
            out.write_bytes(data)
