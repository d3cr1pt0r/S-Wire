"""Convert the user-supplied Wiremod Source 1 models to s&box ModelDoc.
Run with Python 3 and Pillow. No external game installations are consulted.
"""
import hashlib
import io
import re
import sys
import uuid
from pathlib import Path
from struct import unpack_from as unpack
from zipfile import ZipFile

from PIL import Image

assets = Path(__file__).resolve().parents[1] / 'Assets'
out = assets / 'wiremodels'
out.mkdir(exist_ok=True)
lcd = sys.argv[1] == '--lcd'
optical = sys.argv[1] == '--optical'
rt = sys.argv[1] == '--rt'
if rt:
    out = out / 'rt'
    out.mkdir(exist_ok=True)
elif lcd or optical:
    checkout = Path(sys.argv[2])
    files = {p.relative_to(checkout).as_posix().lower(): p for p in checkout.rglob('*') if p.is_file()}
    out = out / ('optical' if optical else 'lcd')
    out.mkdir(exist_ok=True)
else:
    archive = ZipFile(sys.argv[1])
    files = {p.split("/", 1)[-1].lower(): p for p in archive.namelist()}


def get(path):
    return files[path].read_bytes() if lcd or optical else archive.read(files[path])


def string(data, offset):
    return data[offset:data.index(b'\0', offset)].decode()


def integer(data, offset):
    return unpack('<i', data, offset)[0]


def relative(data, offset, field):
    return offset + integer(data, offset + field)


def group(name):
    block = lua.split('ListAddModels("Wire_' + name + '_Models"')[1].split('})')[0]
    return re.findall(r'"models/(.*?)\.mdl"', block)


if not rt:
    lua = get('lua/wire/client/cl_modelplug.lua').decode()
    chips = group('chip')
    # Source groups by component, S&Wire groups by size. Never renumber saved IDs.
    sizes = [chips[i+j] for i in range(3) for j in range(0, 24, 3)]
    names = dict(enumerate(sizes + chips[24:] + group('expr2'), 1))
    for key, base in [('button_small', 150), ('dynamic_button', 250), ('dynamic_button_small', 254)]:
        names.update(enumerate(group(key), base))
    for i in range(48):
        names[100+i] = names[150+i].removesuffix('_small')
    for i, name in enumerate('arm clear enter fire minus muffin plus reset set start stop'.split()):
        names[200+i] = 'cheeze/buttons/button_' + name
    for i in range(10):
        names[220+i] = 'cheeze/buttons/button_' + str(i)
    for i, name in enumerate(['toggle', 'rocker', 'key']):
        names[230+i] = 'bull/buttons/' + name + '_switch'


def geometry(path):
    """Read LOD 0, first skin, one body part and triangle lists from this archive."""
    mdl = get(path + '.mdl')
    vvd = get(path + '.vvd')
    vtx = get(path + '.dx90.vtx')
    assert mdl[:4] == b'IDST' and integer(mdl, 4) in (44, 48)
    assert vvd[:4] == b'IDSV' and integer(vvd, 48) == 0  # no vertex fixups
    assert integer(vtx, 0) == 7
    assert integer(mdl, 8) == integer(vvd, 8) == integer(vtx, 16)
    ntex, textures_at, ndirs, dirs_at = unpack('<4i', mdl, 204)
    dirs = [string(mdl, integer(mdl, dirs_at + 4*i)).lower().replace('\\', '/') for i in range(ndirs)]
    materials = [string(mdl, relative(mdl, textures_at + 64*i, 0)).lower() for i in range(ntex)]
    skin = integer(mdl, 228)
    body = integer(mdl, 236)
    assert integer(mdl, 232) == 1 and integer(mdl, body + 4) == 1
    model = relative(mdl, body, 12)
    first = relative(mdl, model, 76)
    # VTX indices reference a strip group's vertex map, relative to each MDL mesh.
    lod = relative(vtx, relative(vtx, integer(vtx, 32), 4), 4)
    count, start = unpack('<ii', vtx, lod)
    assert count == integer(mdl, model + 72)
    for i in range(count):
        mesh = first + 116*i
        material = materials[unpack('<H', mdl, skin + 2*integer(mdl, mesh))[0]]
        vertex_count, offset = unpack('<ii', mdl, mesh + 8)
        entry = lod + start + i*9
        assert integer(vtx, entry) == 1
        strip = relative(vtx, entry, 4)
        nv, vo, ni, io, ns, so = unpack('<6i', vtx, strip)
        assert ni % 3 == 0 and ns == 1 and vtx[strip + so + 18] & 1
        vertices = []
        for j in range(nv):
            index = unpack('<H', vtx, strip + vo + j*9 + 4)[0]
            assert index < vertex_count
            pos = integer(vvd, 56) + (offset + index)*48
            vertices.append((*unpack('<8f', vvd, pos + 16), vvd[pos + 12]))
        indices = unpack(f'<{ni}H', vtx, strip + io)
        assert max(indices) < nv
        yield texture(dirs, material), material, vertices, indices


def resource(name):
    if rt and name in ('graphite.vmat', 'silver.vmat', 'amber.vmat'):
        return 'wiremodels/lcd/' + name
    # The Bull modules share the existing Beer material and texture.
    folder = out.parent if lcd and name.startswith('beer_') else out
    return (folder / name).relative_to(assets).as_posix()


def write(name, data):
    path = assets / resource(name)
    raw = data.encode() if isinstance(data, str) else data
    if path.parent != out:
        if path.read_bytes() != raw:
            raise ValueError(f'Cannot reuse different material or texture: {path}')
        return
    if not path.exists() or path.read_bytes() != raw:
        path.write_bytes(raw)
    meta = path.with_suffix(path.suffix + '.meta')
    if not meta.exists():
        guid = uuid.uuid5(uuid.NAMESPACE_URL, 'local.s_wire/' + resource(name))
        meta.write_text('{\n  "guid": "' + str(guid) + '"\n}\n')


textures = {}
def texture(dirs, mat):
    key = next('materials/'+d+mat+'.vmt' for d in dirs if 'materials/'+d+mat+'.vmt' in files)
    if key in textures:
        return textures[key]
    source = get(key).decode('latin1').lower()
    match = re.search(r'\$basetexture"?\s+(?:"([^"]+)"|(\S+))', source)
    path = (match[1] or match[2]).replace('\\','/')
    vtf = get('materials/'+path+'.vtf')
    w,h = unpack('<HH', vtf, 16)
    fmt_id = unpack('<i', vtf, 52)[0]
    assert fmt_id in (13,15) and unpack('<H',vtf,24)[0] == 1, path
    # In these single-frame VTFs the largest mip is last.
    size = w*h if fmt_id == 15 else w*h//2
    image = Image.frombytes('RGBA',(w,h),vtf[-size:],'bcn',(3 if fmt_id==15 else 1,))
    stem = re.sub('[^a-z0-9_]', '_', path.removeprefix('models/'))
    buf = io.BytesIO()
    image.save(buf,format="PNG")
    write(stem+'.png',buf.getvalue())
    image_path = resource(stem + '.png')
    alpha = ''
    if image.getextrema()[3][0] < 255:
        alpha = f' F_ALPHA_TEST 1\n TextureTranslucency "{image_path}"\n F_RENDER_BACKFACES 1'
    write(stem+'.vmat',f'''Layer0
{{
 shader "standard.vfx"
 TextureColor "{image_path}"
{alpha}
}}
''')
    textures[key] = stem
    return stem


def mesh(name, parts, origin, skins=()):
    lines = []
    remaps = []
    start = 1
    for j,(material,verts,indices) in enumerate(parts):
        slot = f'slot{j}'
        lines.extend(['o '+slot, 'usemtl '+slot])
        remaps.append('{ from = "'+slot+'.vmat" to = "'+resource(material+'.vmat')+'" }')
        # OBJ importer maps XYZ to ZXY. Source uses top-left UVs and clockwise faces.
        for x,y,z,nx,ny,nz,s,t,bone in verts:
            lines.append(f'v {y-origin[1]:.7g} {z-origin[2]:.7g} {x-origin[0]:.7g}')
            lines.append(f'vn {ny:.7g} {nz:.7g} {nx:.7g}')
            lines.append(f'vt {s:.7g} {1-t:.7g}')
        for k in range(0,len(indices),3):
            lines.append('f '+' '.join(f'{v}/{v}/{v}' for v in (start+i for i in indices[k:k+3][::-1])))
        start += len(verts)
    data = '\n'.join(lines)+'\n'
    obj = 'mesh_'+hashlib.sha256(data.encode()).hexdigest()[:16]+'.obj'
    write(obj,data)
    groups = ''.join(',\n    { _class = "MaterialGroup" name = "finish'+str(i)+'" remaps = [ { from = "'+
                     resource(skins[0]+'.vmat')+'" to = "'+resource(mat+'.vmat')+'" } ] }'
                     for i, mat in enumerate(skins) if i)
    write(name+'.vmdl',header+'''
{
 rootNode = {
  _class = "RootNode"
  children = [
   { _class = "MaterialGroupList" children = [
    { _class = "DefaultMaterialGroup" remaps = [
     '''+',\n     '.join(remaps)+'''
    ] use_global_default = false }'''+groups+'''
   ] },
   { _class = "RenderMeshList" children = [
    { _class = "RenderMeshFile" filename = "'''+resource(obj)+'''" import_scale = 1.0 }
   ] }
  ]
 }
}
''')

header='<!-- kv3 encoding:text:version{e21c7f3c-8a33-41c5-9977-a76d3a32aa0d} format:modeldoc29:version{3cec427c-1b0e-4d48-a90a-0436f33a6041} -->'
def convert(i, name):
    p='models/'+name
    fixed, moving = [], []
    points = []
    for material, mat, verts, indices in geometry(p):
        points.extend(verts)
        for mobile,parts in enumerate([fixed,moving]):
            ids=[]
            for j in range(0,len(indices),3):
                face=indices[j:j+3]
                if i in (230,231,232):
                    use=verts[face[0]][8]==1
                else:
                    use=100<=i<230 and mat not in ('rim','chz_button_base')
                if use==mobile:
                    ids.extend(face)
            if ids:
                keep=sorted(set(ids))
                remap={idx:k for k,idx in enumerate(keep)}
                parts.append((material,[verts[idx] for idx in keep],[remap[idx] for idx in ids]))
    bounds=[(min(a),max(a)) for a in list(zip(*points))[:3]]
    origin=[(lo+hi)/2 for lo,hi in bounds]
    origin[2]=bounds[2][0]
    mesh('wire_'+str(i),fixed,origin)
    if moving:
        mesh('cap_'+str(i),moving,origin)
    return [hi-lo for lo,hi in bounds]

if rt:
    from rt_models import build
    build(mesh)
    sys.exit()

if optical:
    from optical_models import build
    build(get, geometry, texture, mesh)
    sys.exit()

if lcd:
    from lcd_models import build
    build(geometry, mesh, write, out)
    sys.exit()

# ID 253 is the external MaxOfS2D button, absent from Wiremod.
del names[253]
# Modern and legacy E2 size variants are registered in the E2 tool itself.
names[52] = "expression 2/cpu_interface"
names[53] = "expression 2/cpu_processor"
names[54] = "beer/wiremod/gate_e2"
for index in range(6):
    names[55+index] = names[49+index]+"_mini"
    names[61+index] = names[49+index]+"_nano"
for index, path in enumerate(["cheeze/wires/mini_cpu2","cheeze/wires/nano_cpu",
                             "cheeze/wires/nano_value","kobilica/value","kobilica/relay"],67):
    names[index] = path
assert len(names)==197
for i,name in sorted(names.items()):
    convert(i,name)
print(f"Converted {len(names)} models and {len(textures)} materials")
