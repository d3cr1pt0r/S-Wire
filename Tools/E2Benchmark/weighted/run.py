"""Install the quota experiment only into a new disposable mixed.py project."""
import argparse
from contextlib import contextmanager
import io
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import tarfile

HERE = Path(__file__).resolve().parent
BENCH = HERE.parent
ROOT = BENCH.parents[1]
IDENT = "swire_e2_weighted_test"


# Keep the historical 1x/4x/8x/16x/32x comparison independent of production
# code, which now includes the 8x prices and live server controls.
BASE = "33042322f67b735cd28fead728376b68917a4fbd"


@contextmanager
def baseline():
    with tempfile.TemporaryDirectory(prefix="swire-quota-source.") as tmp:
        archive = subprocess.check_output(["git", "archive", BASE], cwd=ROOT)
        with tarfile.open(fileobj=io.BytesIO(archive)) as source:
            source.extractall(tmp, filter="data")
        yield Path(tmp)


def integrated(root, out, use_baseline):
    """Use current scripts and just the outer timing probes in this disposable copy."""
    shutil.copytree(ROOT / "Assets", out / "Assets", dirs_exist_ok=True)
    if use_baseline:
        shutil.copytree(root / "Assets/swire/e2", out / "Assets/swire/e2", dirs_exist_ok=True)
    chip = out / "Assets/swire/e2/chip.csx"
    code = chip.read_text()
    for before, after in (
        ("public double LastMilliseconds;", """public float BenchAt;
    public double BenchTotal;
    System.Diagnostics.Stopwatch _bench = new System.Diagnostics.Stopwatch();
    public int BenchTicks;
    public double LastMilliseconds;"""),
        ('if ( Machine == null && Problem == "" ) Upload', '_bench.Restart(); if ( Machine == null && Problem == "" ) Upload'),
        ("var budget=SW2Budget.Current(Scene);", "BenchAt=Time.Now; var budget=SW2Budget.Current(Scene);"),
        ("budget.Record(owner,LastMilliseconds);", "budget.Record(owner,LastMilliseconds); BenchTicks++;"),
        ("\n\t}\n\tprotected override void OnUpdate() { Show( Status ); }",
         "\n\t\tfinally { _bench.Stop(); BenchTotal=_bench.Elapsed.TotalMilliseconds; }\n\t}\n\tprotected override void OnUpdate() { Show( Status ); }"),
    ):
        if code.count(before) != 1:
            raise ValueError(f"Update chip timing hook {before}")
        code = code.replace(before, after)
    chip.write_text(code)
    probe = out / "Tools/E2Benchmark/mixed.txt"
    scale, marker = ("1", "E2BEFORE ") if use_baseline else ("8", "E2CURRENT ")
    source = probe.read_text().replace("p.SelectScale(scale);", "").replace("1,4,8,16,32", scale)
    probe.write_text(source.replace("const int Steps=150", "const int Steps=400").replace("E2WEIGHT ", marker))
    (out / "integrated.txt").write_text(marker)


def prepare(root, phase):
    bench = root / "Tools/E2Benchmark"
    output = subprocess.check_output([sys.executable, bench / "mixed.py", "prepare"], text=True)
    out = Path(output.strip())
    project = out / "s_wire.sbproj"
    info = json.loads(project.read_text())
    info.update(Ident=IDENT, Title="S&Wire private weighted quota trial")
    project.write_text(json.dumps(info, indent=2))
    shutil.copytree(root / "Tests", out / "Tests")
    probes = out / "Tools/E2Benchmark"
    probes.mkdir(parents=True)
    for name in ("cases.txt", "mixed.txt"):
        shutil.copy(bench / name, probes)
    for name in ("quota.patch", "checks.patch"):
        subprocess.run(["git", "apply", "--whitespace=error-all", HERE / name], cwd=out, check=True)
    if phase != "prepare":
        integrated(root, out, phase == "prepare-before")
    print(out)


def install(out, phase):
    source = "// idle\n"
    if phase == "frame":
        source = (HERE / "frame.txt").read_text()
    if phase in ("mixed", "compute", "packed", "repeat"):
        probes = out / "Tools/E2Benchmark"
        source = (probes / "cases.txt").read_text() + (probes / "mixed.txt").read_text()
        if phase in ("compute", "packed"):
            source = source.replace("public bool ComputeOnly;", "public bool ComputeOnly=true;")
        if phase != "mixed":
            source = source.replace("E2WEIGHT ", "E2" + phase.upper() + " ")
        if phase == "repeat":
            source = source.replace("1,4,8,16,32", "1,8").replace("const int Steps=150", "const int Steps=400")
        if phase == "packed":
            # Start the two buffer jobs in the same edit-tracking state as a seeded image.
            source = source.replace("1,4,8,16,32", "1,8").replace("const int Steps=150", "const int Steps=80")
            source = source.replace("var vm=chip.Machine;", """var vm=chip.Machine;
        if(Work(s)==4){vm.Fields[1].Packed=true;vm.Fields[1].NoiseSeed=42;}""")
    with tempfile.NamedTemporaryFile(mode="w", dir=out, delete=False) as handle:
        handle.write(source)
    Path(handle.name).replace(out / "Assets/e2probe.csx")


def suite(root, out, game):
    sys.path.insert(0, str(root / "Tools"))
    import check
    paths = check.check_files(game)
    check.ASSETS = out / "Assets"
    check.TESTS = out / "Tests"
    check.run_editor(game, paths)


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("phase", choices=("prepare", "prepare-current", "prepare-before", "suite", "mixed", "compute", "packed", "frame", "repeat", "idle"))
    cli.add_argument("project", nargs="?", type=Path)
    cli.add_argument("--game", type=Path)
    args = cli.parse_args()
    if args.phase.startswith("prepare"):
        with baseline() as root:
            prepare(root, args.phase)
    else:
        if not args.project or json.loads((args.project / "s_wire.sbproj").read_text())["Ident"] != IDENT:
            cli.error("Use the temporary project printed by prepare")
        if (args.project / "integrated.txt").exists() and args.phase not in ("mixed", "idle"):
            cli.error("Use mixed or idle with prepare-current and prepare-before")
        if args.phase == "suite":
            if not args.game:
                cli.error("Specify the s&box installation directory with --game")
            with baseline() as root:
                suite(root, args.project.resolve(), args.game.resolve())
        else:
            install(args.project.resolve(), args.phase)
