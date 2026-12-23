"""Check source assets and optionally run a disposable script in the open editor."""
import argparse
import filecmp
import json
from pathlib import Path
import re
import subprocess
import sys
import time
import uuid
from build_devices import EXTRA_GROUPS, GATE_MODES, LEGACY_TOOLS, FOLDERS
from import_device_models import MODELS, resources

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
WIRE = ASSETS / "swire"
TESTS = ROOT / "Tests"
SCREEN_ASSETS = ("swire/outputs/indicator_solid.vmat", "swire/outputs/indicator_blend.vmat", "shaders/swire_indicator.shader",
                 "swire/effects/holo.vmat", "shaders/swire_holo.shader",
                 "swire/lcd/glass.vmat", "shaders/swire_lcd.shader",
                 "swire/outputs/digital_screen.vmat", "shaders/swire_digital.shader",
                 "swire/outputs/graphics.vmat", "shaders/swire_graphics.shader",
                 "swire/outputs/scope.vmat", "shaders/swire_scope.shader",
                 "swire/media/monitor.vmat", "shaders/swire_monitor.shader")
EMITTER_ASSETS = [p.relative_to(ASSETS).as_posix() for p in sorted(WIRE.rglob("*.semit"))]
STARTUP_SCENE = "scenes/swire_testing.scene"


def check_overlap(root, other):
    """Compare mount paths and public script names without running another addon's code."""
    def files(folder):
        if not folder.is_dir():
            raise FileNotFoundError(folder)
        return {p.relative_to(folder).as_posix().casefold(): p for p in folder.rglob("*")
                if p.is_file() and p.name != "metadata.json" and not p.name.endswith((".meta", "_d"))}

    def types(paths):
        declaration = re.compile(r"^(?:(?:public|sealed|abstract|static|partial|internal)\s+)*"
                                 r"(?:class|enum|struct|interface|record)\s+(\w+)", re.M)
        return {name.casefold() for key, path in paths.items() if key.endswith(".csx")
                for name in declaration.findall(path.read_text(encoding="utf-8-sig"))}

    ours, theirs = files(root), files(other)
    shared = ours.keys() & theirs.keys()
    conflicts = {key for key in shared if key.endswith(".csx") or
                 not filecmp.cmp(ours[key], theirs[key], shallow=False)}
    names = types(ours) & types(theirs)
    if conflicts or names:
        raise ValueError(f"Possible conflicts with {other}: paths {sorted(conflicts)}, types {sorted(names)}")
    print(f"Compared with {other}: {len(shared)} identical shared assets, no shared script paths or type names")

def check_ui(assets):
    for script, selector in (("lcd/editor.csx", ".swglass"), ("e2/editor.csx", ".sw2"), ("porthud.csx", ".swire-ports"),
                             ("worldtip.csx", ".swire-tip"), ("tab.csx", ".swhelp"),
                             ("componenttree.csx", ".swcomponents")):
        path = assets / "swire" / script
        source = path.read_text()
        if "StyleSheet.AddInline(" not in source or selector not in source or "StyleSheet.Load(" in source:
            raise ValueError(f"{path} must ship its UI styles inside the script")

def check_model_sources():
    folder = ASSETS / "wiremodels"
    buttons = set(range(100, 148)) | set(range(150, 198)) | set(range(200, 211)) | set(range(220, 233))
    devices = buttons | set(range(1, 72)) | {250, 251, 252, 254, 255, 256}
    models = {folder / f"wire_{i}.vmdl" for i in devices} | {folder / f"cap_{i}.vmdl" for i in buttons}
    if set(folder.glob("*.vmdl")) != models:
        raise ValueError("Wiremod model files differ from picker IDs")
    lcd = folder / "lcd"
    keys = re.findall(r'new SWLcdCase\("([a-z0-9_]+)"', (WIRE / "lcd/cases.csx").read_text())
    cases = {lcd / f"{key}.vmdl" for key in keys}
    if len(cases) != 34 or len(keys) != 34 or cases != set(lcd.glob("*.vmdl")):
        raise ValueError("Check LCD housing keys and resources")
    models.update(cases)
    rt = folder / "rt"
    frames = {rt / f"{key}.vmdl" for key in ("window", "plate", "crt", "plasma", "rack", "console", "sign", "tray")}
    if frames != set(rt.glob("*.vmdl")):
        raise ValueError("Check RT housing templates")
    models.update(frames)
    optical = folder / "optical"
    disks = {optical / f"{size}.vmdl" for size in ("small", "medium", "large", "huge")}
    lock = optical / "lock.vmdl"
    if disks | {lock} != set(optical.glob("*.vmdl")) or "venompapa_wirecd_wirecdlock.vmat" not in lock.read_text():
        raise ValueError("Check optical disk housings")
    for disk in disks:
        finishes = re.findall(r'to = "wiremodels/optical/venompapa_wirecd_(\w+).vmat"', disk.read_text())
        if finishes != ["wirecd", "wirecd_blank", "wirecd_blank2"] + [f"wirecd{i}" for i in range(2, 8)]:
            raise ValueError(f"Check Wiremod skin order in {disk}")
    models.update(disks)
    models.add(lock)
    sources = set(models)
    sources.update({WIRE / "gates/segment.vmdl", WIRE / "gates/segment.obj"})
    sources.update({WIRE / "outputs/gravestone.vmdl", WIRE / "outputs/gravestone.obj"})
    sources.update({WIRE / "sensors/beacon_housing.vmdl", WIRE / "sensors/beacon_housing.obj"})
    for model in models:
        refs = re.findall(r'(?:filename|to) = "(wiremodels/[^"]+)"', model.read_text())
        if len(refs) < 2:
            raise ValueError(f"Missing mesh or material in {model}")
        sources.update(ASSETS / ref for ref in refs)
    for material in [p for p in sources if p.suffix == ".vmat"]:
        image = re.search(r'TextureColor "(wiremodels/[^"]+)"', material.read_text())
        if material.parent == lcd and material.stem in {"graphite", "silver", "amber"}:
            if 'TextureColor "materials/default/default_color.tga"' not in material.read_text():
                raise ValueError(f"Native panel color missing in {material}")
            continue
        if not image:
            raise ValueError(f"No diffuse texture in {material}")
        sources.add(ASSETS / image[1])
    # Equipment IDs are persisted on props. Keep the picker in import order.
    source = (WIRE / "models.csx").read_text()
    paths = re.search(r'string\[\] equipmentPaths = "([^"]+)"', source)[1].split("|")
    if [p for p in paths if p.startswith("models/swire/")] != ["models/swire/" + name for name in MODELS]:
        raise ValueError("Imported device models differ from the equipment picker")
    for name, data in resources(ASSETS):
        if not data:
            raise ValueError(f"Empty device resource {name}")
    return sources


def check_workshop(item):
    check_ui(item)
    # Workshop should contain neither developer fixtures nor local drafts.
    for path in item.rglob("*"):
        if not path.is_file():
            continue
        rel = path.relative_to(item)
        if (path.suffix.lower() == ".md" or rel.parts[0].lower() in {"tests", "docs"}
                or path.name.startswith(("swire-lcd-tabs-", "swire-lcd-library-"))
                or (path.suffix == ".csx" and rel.parts[0] != "swire")):
            raise ValueError(f"Unexpected development or local file in Workshop item: {rel}")
    if not (item / (STARTUP_SCENE + "_c")).is_file() or (item / "scenes/testing_scene.scene_c").exists():
        raise ValueError("Check the Workshop test scene path")
    if (item / "models/wiremod").exists():
        raise ValueError("Workshop still contains the old shared model paths")
    # Compare source scripts only. Workshop compiles prefabs and spawn entries.
    expected = {p.relative_to(ASSETS) for p in WIRE.rglob("*.csx")}
    installed = {p.relative_to(item) for p in (item / "swire").rglob("*.csx")}
    changed = {p for p in expected & installed if (item / p).read_text() != (ASSETS / p).read_text()}
    mismatches = (expected ^ installed) | changed
    if mismatches:
        raise ValueError("Workshop script differences: " + ", ".join(map(str, sorted(mismatches))))
    for path in check_model_sources():
        if path.suffix in {".vmdl", ".vmat"}:
            compiled = item / (str(path.relative_to(ASSETS)) + "_c")
            if not compiled.is_file() or not compiled.stat().st_size:
                raise ValueError(f"Missing model or material in Workshop item: {compiled}")
    for name, data in resources(ASSETS):
        if (item / name).read_bytes() != data:
            raise ValueError(f"Workshop device asset differs: {name}")
    for source in ("swire/outputs/multisegmentlcd.prefab", "swire/outputs/multisegmentlcd.sent", *SCREEN_ASSETS, *EMITTER_ASSETS):
        compiled = item / (source + "_c")
        if not compiled.is_file() or not compiled.stat().st_size:
            raise ValueError(f"Missing compiled asset in Workshop item: {compiled}")
    print(f"Verified {len(expected)} Workshop scripts, embedded UI styles, LCD, Digital and RT Screen assets and emitter definitions")

def check_tool_inputs():
    """Only player-written content and search filters belong in plain text boxes."""
    free_text = {
        "Caption", "HudDescription", "Combination", "Literal", "Matches", "Message", "Names",
        "EntityClasses", "NpcNames", "OutputNames", "PlayerNames", "Prefix", "SecondLabel", "SteamIds",
        *(f"Value{i}" for i in range(1, 21)), "Values",
    }
    for path in WIRE.rglob("*.csx"):
        for attrs, name in re.findall(r"\[Property([^\]]*)\] public (?:override )?string (\w+)", path.read_text()):
            if "Hide" in attrs or "ResourceSelect(" in attrs or "RopeMaterials(" in attrs:
                continue
            if name not in free_text:
                raise ValueError(f"{path}: review plain text setting {name}. Use a picker for predefined choices.")


def check_files(game):
    subprocess.run([sys.executable, ROOT / "Tools/build_devices.py", "--check"], check=True)
    subprocess.run([sys.executable, ROOT / "Tools/e2_examples.py", "--check"], check=True)
    check_ui(ASSETS)
    check_tool_inputs()
    scene = json.loads((ROOT / "s_wire.sbproj").read_text())["Metadata"]["StartupScene"]
    if scene != STARTUP_SCENE or any((ASSETS / "scenes").glob("testing_scene.scene*")):
        raise ValueError("Keep the Sandbox template scene out of the addon mount")
    if (ASSETS / "models/wiremod").exists():
        raise ValueError("Remove stale shared model paths before packaging")
    ids = set()
    sources = [p for p in WIRE.rglob("*") if p.suffix in {".prefab", ".sent", ".semit", ".csx", ".sound", ".wav"}]
    sources.append(ASSETS / scene)
    sources.extend(ASSETS / source for source in SCREEN_ASSETS)
    sources.extend(check_model_sources())
    for path in sources:
        if not path.is_file():
            raise FileNotFoundError(path)
        guid = uuid.UUID(json.loads(Path(str(path) + ".meta").read_text())["guid"])
        if guid in ids:
            raise ValueError(f"Duplicate metadata GUID at {path}")
        ids.add(guid)
    classes = set()
    tools = {}
    for path in WIRE.rglob("*.csx"):
        source = path.read_text()
        for cls in re.findall(r"public (?:sealed )?class (SW\w+)", source):
            if cls in classes:
                raise ValueError(f"Duplicate script class {cls}")
            classes.add(cls)
        if path != WIRE / "bridge.csx" and re.search(r"\[(?:Pip|SignalInput|SignalOutput)\b", source):
            raise ValueError(f"Unexpected Sandbox wiring attribute in {path}")
        if re.search(r"public (?:sealed )?class SW\w+ : (?:SWPlacement|ToolMode)\b", source):
            for attrs in re.findall(r"((?:^\[.*?\]\n)+)public (?:sealed )?class SW\w+ : (?:SWPlacement|ToolMode)\b", source, re.M):
                if "[HiddenToolMode]" not in attrs:
                    raise ValueError(f"Tool leaks into Tools tab in {path}")
        for title, group, cls, prefab in re.findall(
            r'\[Title\( "(Wire [^"]+)" \), Group\( "Wire / ([^"]+)" \).*?\]\s+'
            r'public (?:sealed )?class (SWPlace\w+) : (?:SWPlacement|ToolMode)(?:, (?:ICustomSettingsSheet|IToolActionEvents))?\s*\{\s*'
            r'(?:\[Property[^\n]*\n\s*)*public (?:(?:virtual|override) )?string AssetPath => "([^"]+)"', source
        ):
            if prefab in tools:
                raise ValueError(f"Duplicate placement tool for {prefab}")
            tools[prefab] = ("Wire/" + group, title, cls)
    help_source = (WIRE / "guide.csx").read_text()
    help_ids = set(re.findall(r'case "(SW\w+)":', help_source))
    expected_help = {cls for _, _, cls in tools.values()} | {"SWWiringTool", "SWDebugger", "SWPointer", "SWWirelinkTool"}
    if help_ids != expected_help:
        raise ValueError(f"Component guide mismatch {help_ids ^ expected_help}")
    guide = (ROOT / "Docs/Guide.md").read_text(encoding="utf-8")
    documented = set()
    device_section = guide.split("## Devices", 1)[1].split("### ", 1)[0]
    for category, names in re.findall(r"^\| ([^|]+?) \| (.+?) \|$", device_section, re.MULTILINE):
        if category in ("Category", "---"):
            continue
        documented.update(("Wire/" + category, "Wire " + name) for name in names.split(", "))
    catalog = set()
    object_ids = set()
    paths = []
    # Gate variants use their own port schemas and share one catalog entry.
    variants = {f"swire/{FOLDERS[key]}/{key}.prefab" for key in GATE_MODES[1:] + LEGACY_TOOLS}
    for path in sorted(WIRE.rglob("*.sent")):
        entry = json.loads(path.read_text())
        catalog.add((entry["Category"], entry["Title"]))
        prefab = entry["Prefab"]
        if tools.get(prefab, ())[:2] != (entry["Category"], entry["Title"]):
            raise ValueError(f"Missing or mismatched placement tool for {prefab}")
        paths.append(prefab)
    entries = re.findall(r'tab.Entry\( "([^"]+)", "([^"]+)", "(\w+)" \);', (WIRE / "catalog.csx").read_text())
    menu = {("Wire/" + group, "Wire " + name, cls) for group, name, cls in entries}
    if len(menu) != len(entries):
        raise ValueError("Duplicate tool in a menu category")
    expected = {tools[prefab] for prefab in paths}
    for key, group in EXTRA_GROUPS.items():
        _, title, cls = tools[f"swire/{FOLDERS[key]}/{key}.prefab"]
        expected.add(("Wire/" + group, title, cls))
    if menu != expected:
        raise ValueError(f"Tool menu mismatch {menu ^ expected}")
    locations = {(group, title) for group, title, _ in menu}
    if locations != documented or len(catalog) != len(paths):
        raise ValueError(f"Device list mismatch or duplicate entry {locations ^ documented}")
    if variants.intersection(paths):
        raise ValueError("Gate variants and legacy devices must not have spawn entries")
    paths.extend(sorted(variants))
    for prefab in paths:
        if not prefab.startswith("swire/"):
            if game and not (game / "addons/sandbox/Assets" / prefab).is_file():
                raise FileNotFoundError(prefab)
            continue
        source = (ASSETS / prefab).read_text()
        guids = re.findall(r'"__guid": "([^"]+)"', source)
        if len(guids) != len(set(guids)) or object_ids.intersection(guids):
            raise ValueError(f"Duplicate id in {prefab}")
        object_ids.update(guids)
        for ref in re.findall(r'"(?:go|component_id)": "([^"]+)"', source):
            if ref not in guids:
                raise ValueError(f"Dangling link {ref} in {prefab}")
        for kind in re.findall(r'"__type": "(SW\w+)"', source):
            if kind not in classes:
                raise ValueError(f"Missing component {kind} in {prefab}")
    owned = {p.relative_to(ASSETS).as_posix() for p in WIRE.rglob("*.prefab")}
    native = {p for p in paths if p.startswith("entities/")}
    if set(paths) != owned | native:
        raise ValueError("Missing or orphaned prefab")
    if set(paths) != set(tools):
        raise ValueError("Placement tool catalog differs from the prefab catalog")
    if f"The {len(catalog)} spawn entries include {len(owned)-len(variants)} addon prefabs" not in guide:
        raise ValueError("Update the spawn entry and prefab totals in Docs/Guide.md")
    coverage = (ROOT / "Docs/Coverage.md").read_text(encoding="utf-8")
    tools_section, gates_section = coverage.split("## Gate families")
    for section, total in ((tools_section, 106), (gates_section, 18)):
        names = re.findall(r"^\| `(\w+)` \|", section, re.MULTILINE)
        if len(names) != total or len(names) != len(set(names)):
            raise ValueError("Coverage inventory differs from the pinned upstream revision")
    if f"The {len(paths)} placement modes" not in coverage:
        raise ValueError("Update the placement mode count in Docs/Coverage.md")
    print(f"Verified {len(catalog)} spawn entries and {len(paths)} placement tools, {len(ids)} asset IDs and {len(object_ids)} object IDs", flush=True)
    return {p: tools[p][2] for p in paths}

def run_editor(game, paths):
    log = game / "logs/sbox-dev.log"
    marker = "SWireTest" + uuid.uuid4().hex[:12]
    body = "\n".join(f.read_text() for f in sorted(TESTS.glob("*.csx")))
    body = body.replace("// PREFABS", "\n".join(f'paths.Add( "{p}", "{mode}" );' for p, mode in paths.items()))
    sandbox = game / "addons/sandbox/Assets"
    stock = [p.relative_to(sandbox).as_posix() for p in sorted(sandbox.rglob("*.semit"))]
    body = body.replace("/* EMITTERS */", ", ".join(map(json.dumps, stock + EMITTER_ASSETS)))
    # Compare each gun preset with the installed weapon, independently of S&Wire's sound table.
    guns = ("Mp5/mp5", "M4a1/m4a1", "USP/usp", "Colt1911/colt1911", "Revolver/revolver", "Shotgun/shotgun", "Sniper/sniper")
    shots = []
    for gun in guns:
        weapon = json.loads((sandbox / f"weapons/{gun}.prefab").read_text(encoding="utf-8-sig"))
        shots.append(next(c["AttackSound"]["Path"] for c in weapon["RootObject"]["Components"] if c.get("AttackSound")))
    body = body.replace("/* GUN_SOUNDS */", ", ".join(map(json.dumps, shots)))
    body += """
void CheckWithDefaultLimits( SWChecks t )
{
    CheckServerLimits( t );
    CheckGatePlacement( t );
    CheckLogic( t );
    CheckConsolidation( t );
    CheckBasicGates( t );
    CheckGatePorts( t );
    CheckLatchModes( t );
    CheckOperationModes( t );
    CheckModeSaves( t );
    CheckClock( t );
    CheckExpression2( t );
    CheckExpression2Examples( t );
    CheckBreen( t );
    CheckGraphics( t );
    CheckEgpEmitter( t );
    CheckEgpHud( t );
    CheckLinks( t );
    CheckSevenSegment( t );
    CheckConsoleScreen( t );
    CheckDigitalScreen( t );
    CheckMultiSegmentLcd( t );
    CheckCharacterLcd( t );
    CheckGuide( t );
    CheckComponentHelp( t );
    CheckTransfer( t );
    CheckBeacons( t );
    CheckLocator( t );
    CheckBeaconPorts( t );
    CheckLocalUtilities( t );
    CheckWater( t );
    CheckMenuCategories( t );
    CheckLiveOptions( t );
    CheckDiskLock( t );
    CheckOptical( t );
    CheckOpticalDisk( t );
    CheckOriginalSound( t );
    CheckOriginalEffects( t );
    CheckIndicator( t );
    CheckPixel( t );
    CheckHudIndicator( t );
    CheckCameraPorts( t );
    CheckCameraController( t );
    CheckOriginalPhysics( t );
    CheckThruster( t );
    CheckVectorMount( t );
    CheckThrustRestore( t );
    CheckOriginalStorage( t );
    CheckOriginalControls( t );
    CheckFriendInputs( t );
    CheckNavigation( t );
    CheckTraceLinks( t );
    CheckFinder( t );
    CheckTools( t );
    CheckModels( t );
    CheckWorldTips( t );
    CheckStorage( t );
    CheckMechanics( t );
    CheckActuators( t );
    CheckWheel( t );
    CheckMotorPlacement( t );
    CheckServo( t );
    CheckWallPlacement( t );
    CheckWorkshopControls( t );
    CheckPickerControls( t );
    CheckControls( t );
    CheckDevices( t );
    CheckFxEmitter( t );
    CheckHoloGrid( t );
    CheckHoloEmitter( t );
    CheckWorld( t );
    CheckWorkshop( t );
    CheckOrdnance( t );
    CheckVehicles( t );
    CheckGpuSwitcher( t );
    SWTestCatalog( t );
}
if ( !Game.IsPlaying )
{
    var t = new SWChecks();
    CheckLiveLimits( t );
    var saved = SWLimits.Current().Rules;
    try
    {
        SWLimits.Current().Rules = new SWLimits().Rules;
        CheckWithDefaultLimits( t );
    }
    finally { SWLimits.Current().Rules = saved; }
    Log.Info( "MARKER count " + t.Count + " failures " + t.Failures );
}
else Log.Warning( "MARKER skipped while playing" );
""".replace("MARKER", marker)
    script = ASSETS / (marker.lower() + ".csx")
    start = log.stat().st_size
    try:
        with script.open("x") as f:
            f.write(body)
        for _ in range(480):
            time.sleep(0.25)
            with log.open("rb") as f:
                f.seek(start)
                report = f.read().decode(errors="replace")
            if marker in report or re.search(r"\[Generic\] : .*is unavailable on |\.csx: .*\.csx\(", report):
                break
        for line in report.splitlines():
            if "SWire" in line or "S&Wire" in line or "Exception" in line or "csx:" in line:
                print(line)
        if not re.search(marker + r" count \d+ failures 0\b", report) or re.search(
            r"Exception when calling|System\.\w+Exception:|\.csx: .*\.csx\(|Couldn't apply tool settings", report
        ):
            print(report[-2000:], file=sys.stderr)
            raise SystemExit("Editor checks failed or timed out. Check Play is stopped and this addon is open.")
    finally:
        script.unlink(missing_ok=True)
        Path(str(script) + ".meta").unlink(missing_ok=True)

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--editor", type=Path, help="sbox installation with this project open and Play stopped")
    parser.add_argument("--workshop", type=Path, help="installed Workshop item folder to compare with the current source")
    parser.add_argument("--against", type=Path, action="append", default=[],
                        help="compare mounted paths and script types against another addon's asset or Workshop folder")
    args = parser.parse_args()
    paths = check_files(args.editor)
    if args.workshop:
        check_workshop(args.workshop)
    for other in args.against:
        check_overlap(args.workshop or ASSETS, other)
    if args.editor:
        run_editor(args.editor, paths)
