"""Prepare the private 4-player quota benchmark or install its Play probe."""
import argparse
import json
from pathlib import Path
import shutil
import tempfile

from project import HERE, replace

IDENT = "swire_e2_mixed_test"


def prepare(root):
    out = Path(tempfile.mkdtemp(prefix="swire-e2-multi."))
    shutil.copytree(root / "Assets", out / "Assets")
    project = out / "s_wire.sbproj"
    info = json.loads((root / project.name).read_text())
    info.update(Ident=IDENT, Title="S&Wire E2 mixed private test")
    info["Metadata"].pop("WorkshopId", None)
    project.write_text(json.dumps(info, indent=2))
    for folder in ("Localization", "ProjectSettings"):
        (out / folder).mkdir()
    chip = out / "Assets/swire/e2/chip.csx"
    text = replace(chip.read_text(), "public double LastMilliseconds;",
                   "public float BenchAt;\n\tpublic int BenchTicks;\n\tpublic double LastMilliseconds;")
    text = replace(text, "var budget=SW2Budget.Current(Scene);",
                   "BenchAt=Time.Now;\n\t\t\t\tvar budget=SW2Budget.Current(Scene);")
    text = replace(text, "budget.Record(owner,LastMilliseconds);",
                   "budget.Record(owner,LastMilliseconds);\n\t\t\t\t\tBenchTicks++;")
    chip.write_text(text)
    print(out)


def install(out, series):
    if json.loads((out / "s_wire.sbproj").read_text())["Ident"] != IDENT:
        raise ValueError("Select the disposable mixed benchmark project")
    with tempfile.NamedTemporaryFile(mode="w", dir=out, delete=False) as handle:
        for name in ("cases.txt", "mixed.txt"):
            text = (HERE / name).read_text()
            if name == "mixed.txt":
                text = replace(text, "public int Series;", f"public int Series={series};")
            handle.write(text)
    Path(handle.name).replace(out / "Assets/e2probe.csx")


PHASES = ["run", "followup", "boost", "sustain", "direct"]


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("phase", choices=["prepare", *PHASES])
    cli.add_argument("project", nargs="?", type=Path)
    args = cli.parse_args()
    if args.phase == "prepare":
        # These historical trials adjust vm.Budget on the old direct runtime.
        # A current chip instead refreshes its allowance from the host each step.
        from weighted.run import baseline
        with baseline() as root:
            prepare(root)
    elif args.project:
        install(args.project.resolve(), PHASES.index(args.phase))
    else:
        cli.error("Supply the temporary directory printed by prepare")
