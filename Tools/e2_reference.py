"""Build the E2 API index and help-key comparison from the open s&box editor."""
import argparse
import csv
from collections import defaultdict
from pathlib import Path
import time
import uuid

ROOT = Path(__file__).resolve().parents[1]
TYPES = dict(o="EgpObject", i="int[]", f="float[]", n="float", v="Vector3", a="Angles", e="Entity", s="string", m="Matrix",
             t="Table", r="Array", w="Wirelink", h="Ranger", q="Quaternion", c="Complex")
TYPES.update({"2": "Vector2", "4": "Vector4", "-": "void"})


def read_api(game):
    """Ask the live registry so overloads generated in loops are included."""
    marker = "E2Api" + uuid.uuid4().hex[:12]
    path = ROOT / "Assets" / (marker.lower() + ".csx")
    log = game / "logs/sbox-dev.log"
    offset = log.stat().st_size
    script = """
if ( !Game.IsPlaying )
{
    string rows = "";
    var api = SW2Api.Library();
    var help = new SW2Help();
    help.Load();
    foreach ( var handler in api.Events.Values )
    {
        rows += "Events|"+handler.Name+"|"+handler.Parameters+"|-|0|"+handler.Description+";";
        if ( rows.Length>900 ) { Log.Info("MARKER "+rows); rows=""; }
    }
    foreach ( var f in api.Entries.Values )
    {
        rows += f.Group+"|"+f.DisplayName+"|"+f.Args+"|"+f.Result+"|"+f.BaseCost+"|"+help.Describe(f)+";";
        if ( rows.Length>900 ) { Log.Info("MARKER "+rows); rows=""; }
    }
    Log.Info("MARKER "+rows+"END");
}
else Log.Info("MARKER BUSY");
""".replace("MARKER", marker)
    with path.open("x", encoding="utf-8") as file:
        file.write(script)
    try:
        for _ in range(80):
            time.sleep(0.25)
            with log.open("rb") as f:
                f.seek(offset)
                lines = f.read().decode(errors="replace").splitlines()
            result = "".join(line.split(marker+" ", 1)[1].strip()
                             for line in lines if marker+" " in line)
            if result == "BUSY":
                raise SystemExit("Stop Play before rebuilding the reference")
            if result.endswith("END"):
                return [s.split("|") for s in result[:-3].split(";") if s]
        raise SystemExit("No registry received. Open s_wire.sbproj with Play stopped.")
    finally:
        path.unlink(missing_ok=True)
        Path(str(path)+".meta").unlink(missing_ok=True)


def generate(rows):
    exact = {}
    groups = defaultdict(list)
    names = set()
    events = []
    for group, name, args, result, cost, note in rows:
        if not note:
            raise ValueError(f"Missing help for {name}({args})")
        if group == "Events":
            events.append((f"void {name}({args})", note))
            continue
        key = (name.lower(), args)
        if key in exact:
            raise ValueError(f"Duplicate overload {key}")
        exact[key] = name + "(" + ", ".join(TYPES[k] for k in args) + ")"
        names.add(name.lower())
        groups[group].append((exact[key], TYPES[result], cost, note))
    help_keys = (ROOT / "Tools/wiremod_e2_help.txt").read_text().splitlines()
    comparison = []
    for line in help_keys:
        if not line or line.startswith("#"):
            continue
        name, args = line[:-1].split("(")
        args = args.replace(":", "")
        for tag, kind in (("xv2", "2"), ("xv4", "4"), ("xwl", "w"), ("xeo", "o"), ("xrd", "h")):
            args = args.replace(tag, kind)
        match = exact.get((name.lower(), args), "")
        status = "argument match" if match else ("name only" if name.lower() in names else "absent")
        comparison.append((line, status, match))
    counts = {status: sum(row[1] == status for row in comparison)
              for status in ("argument match", "name only", "absent")}
    with (ROOT / "Docs/Expression2-Wiremod.csv").open("w", newline="", encoding="utf-8") as f:
        writer = csv.writer(f, lineterminator="\n")
        writer.writerow(["Wiremod help key", "Registry comparison", "S&Wire call"])
        writer.writerows(comparison)
    lines = [
        "# Expression 2 API reference", "",
        f"The [chip language](Expression2.md) exposes {len(names)} names with {len(exact)} registered signatures "
        f"and {len(events)} host events. "
        "Call names are case insensitive. Use the exact spelling for static qualifiers such as `Math` "
        "and `MathF`, and for event names. A receiver can be written as the first argument, "
        "so `length(v)` and `v.Length()` resolve to the same entry. Cost is the base charge in [weighted ops](Expression2.md#execution-and-world-access) "
        "in addition to executing the call instruction. Some operations also charge by work done.", "",
        "## Wiremod comparison", "",
        f"The [comparison](Expression2-Wiremod.csv) covers {len(comparison)} distinct literal keys in a "
        "[Wiremod help](https://github.com/wiremod/wire/blob/master/lua/wire/client/e2descriptions.lua) snapshot. "
        f"{counts['argument match']} match the name and argument tags, {counts['name only']} share only a name, "
        f"and {counts['absent']} have no entry under that name.", "",
        "Matching ignores case and treats the receiver as the first argument. It maps the upstream "
        "vector2, vector4, wirelink and ranger tags to the local equivalents. Variadic and unmapped tags "
        "cannot match a fixed signature. This comparison checks neither return values nor behavior. "
        "It excludes dynamically generated help and functions absent from the source snapshot. "
        "The in-game API list includes additional C# spellings and overloads.", "",
        "Regenerate this page and the CSV with Play stopped using "
        '`python3 Tools/e2_reference.py --editor "/path/to/sbox"`.', "",
        "[Events](#events) · " + " · ".join(f"[{group}](#{group.lower()})" for group in sorted(groups)), "",
        "## Events", "",
        "Declare these at file scope. The host calls them. You can omit all parameters by using empty parentheses.", "",
        "| Declaration | When it runs |", "| --- | --- |",
    ]
    for declaration, note in events:
        lines.append(f"| `{declaration}` | {note} |")
    lines.append("")
    for group in sorted(groups):
        lines.extend([f"## {group}", "", "| Call | Returns | Cost | Description |", "| --- | --- | ---: | --- |"])
        for call, kind, cost, note in sorted(groups[group], key=lambda row: row[0].lower()):
            lines.append(f"| `{call}` | {kind} | {cost} | {note} |")
        lines.append("")
    (ROOT / "Docs/Expression2-API.md").write_text("\n".join(lines), encoding="utf-8")
    print(f"{len(events)} events, {len(exact)} signatures, {len(names)} names, {len(comparison)} upstream keys", counts)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--editor", type=Path, required=True, help="sbox installation directory")
    generate(read_api(parser.parse_args().editor))
