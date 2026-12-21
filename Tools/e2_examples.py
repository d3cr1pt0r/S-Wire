"""Publish the player guide's C# blocks as Workshop-safe editor drafts."""
from pathlib import Path
import re
import sys
from build_devices import DEVICES

ROOT = Path(__file__).resolve().parents[1]
GUIDE = ROOT / "Docs/Expression2-Examples.md"
OUT = ROOT / "Assets/swire/e2/examples.csx"


def literal(code):
    return '@"' + code.replace('"', '""') + '"'


def render(text):
    entries = {}
    sections = re.split(r"^## (.+)$", text, flags=re.M)
    for group, section in zip(sections[1::2], sections[2::2]):
        examples = re.split(r"^### (.+)$", section, flags=re.M)
        if len(examples) > 1 and not re.fullmatch(r"[a-zA-Z0-9 &-]+", group):
            raise ValueError(f"Invalid example group {group!r}")
        for name, block in zip(examples[1::2], examples[2::2]):
            match = re.fullmatch(r'\s*```csharp\n(// .*?\n)```\s*', block, re.S)
            if not match or name in entries or not re.fullmatch(r"[a-zA-Z0-9 _-]{1,60}", name):
                raise ValueError(f"Invalid or duplicate example {name!r}")
            code = match[1]
            # Index actual calls and event declarations, excluding setup comments.
            body = re.sub(r'//[^\n]*|/\*.*?\*/|"(?:\\.|[^"\\])*"', '', code, flags=re.S)
            body = body.lower().replace("mathf.", "math.")
            calls = sorted(set(re.findall(r"\b((?:math\.)?[a-z_]\w*)\s*\(", body)) - {"if", "while", "for"})
            entries[name] = (group, code, " ".join(calls))
    if len(entries) != text.count('```csharp') or "Adder" not in entries:
        raise ValueError("Each code block needs a unique example heading")
    lines = ["""// Generated from Docs/Expression2-Examples.md by Tools/e2_examples.py.
public sealed class SW2Example
{
	public string Group, Name, Code, Search, Calls;
	public SW2Example( string group, string name, string code, string calls )
	{
		Group = group;
		Name = name;
		Code = code;
		Calls = calls;
		Search = (group + " " + name + " " + code).ToLower();
	}

	public bool Matches( string query )
	{
		if ( query.EndsWith("(") ) return Calls.Contains(" " + query.Substring(0,query.Length-1) + " ");
		return Search.Contains(query);
	}

	public const string Adder = """ + literal(entries["Adder"][1]) + ";",
             "\tpublic static List<SW2Example> Build()", "\t{", "\t\tvar items = new List<SW2Example>();"]
    for name, (group, code, calls) in entries.items():
        value = "Adder" if name == "Adder" else literal(code)
        lines.append(f'\t\titems.Add( new SW2Example( "{group}", "{name}", {value}, " {calls} " ) );')
        if name == "Port Inspector":
            # Every SWDevice supports this project. The tool installs the Wheel separately.
            devices = [device[2] for device in DEVICES] + ["Wheel"]
            lines.append('\t\titems[items.Count-1].Search += ' + literal(" |" + "|".join(devices).lower() + "|") + ";")
    return "\n".join(lines + ["\t\treturn items;", "\t}", "}", ""])


if __name__ == "__main__":
    generated = render(GUIDE.read_text())
    if "--check" in sys.argv:
        if not OUT.exists() or OUT.read_text() != generated:
            raise SystemExit("Stale E2 library. Run python3 Tools/e2_examples.py")
    else:
        OUT.write_text(generated)
