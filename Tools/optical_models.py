"""Read VenomPapa's disks and lock without moving the spindle origin."""
import math
import re
from struct import unpack_from as unpack


def build(get, geometry, texture, mesh):
    for key in ('small', 'medium', 'large', 'huge', 'lock'):
        base = 'models/venompapa/wirecd' + (key if key == 'lock' else '_' + key)
        mdl, phy = get(base + '.mdl'), get(base + '.phy')
        (material, _, vertices, indices), = geometry(base)
        count, start, _, _, refs, families, table = unpack('<7i', mdl, 204)
        assert count == refs == families == (1 if key == 'lock' else 9)
        skins = []
        for i in range(families):
            slot = unpack('<H', mdl, table + i*refs*2)[0]
            entry = start + slot*64
            name = entry + unpack('<i', mdl, entry)[0]
            skins.append(texture(['venompapa/wirecd/'], mdl[name:mdl.index(b'\0', name)].decode().lower()))
        assert skins[0] == material and len(set(skins)) == families
        mesh(key, [(material, vertices, indices)], (0, 0, 0), skins)
        # One IVP compact ledge. Its vertices follow the triangle list in metres.
        assert phy[20:24] == b'VPHY' and phy[92:96] == b'IVPS' and phy[12:16] == mdl[8:12]
        points = 96 + unpack('<i', phy, 96)[0]
        end = 48 + unpack('<i', phy, 80)[0]
        assert points == 112 + 16 * unpack('<H', phy, 108)[0]
        hull = [(x/.0254, z/.0254, -y/.0254) for x, y, z in
                (unpack('<3f', phy, pos) for pos in range(points, end, 16))]
        mass = float(re.search(rb'"mass" "([.0-9]+)"', phy)[1])
        radius = [math.hypot(v[0], v[1]) for v in vertices]
        def bounds(points):
            return [(round(min(axis), 5), round(max(axis), 5)) for axis in list(zip(*points))[:3]]
        print(key, 'MDL', unpack('<6f', mdl, 104), 'PHY', bounds(hull), 'mass', mass,
              'mesh', bounds(vertices), 'radii', min(radius), max(radius))
