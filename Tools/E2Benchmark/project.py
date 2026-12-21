"""Exercise either the pinned prototype or the working tree in an isolated project."""
import argparse
import io
import json
from pathlib import Path
import shutil
import subprocess
import tarfile
import tempfile

HERE = Path(__file__).resolve().parent
REV = "0b5edca7b53607e1d5ff44dbe1f3cd2811e0d8e6"
OLD = "fdc0af2906e1459642c81ebb971766512e031823"
IDENT = "swire_e2_comparison"


def git(*args):
    return subprocess.check_output(["git", *args], cwd=HERE.parents[1])


def source(name, rev=REV):
    return git("show", f"{rev}:Assets/swire/e2/{name}.csx").decode()


def replace(text, old, new):
    if text.count(old) != 1:
        raise ValueError(f"Unexpected patch site {old!r}")
    return text.replace(old, new)


def instrument(folder, production=False):
    old = source("runtime", OLD)
    run = old[old.index("\tvoid Run( SW2Function"):old.index("\tSW2Value Invoke( SW2Signature sig, int count )")]
    # Preserve the old dispatch loop. Only the local allocation opcode is new.
    run = replace(run, 'case "push":', '''case "buffer":
                    _temporary+=i;
                    if(_temporary>65536){Fail("Temporary buffer limit");return;}
                    if(Charge(1+i/128)) _stack[top++]=SW2Value.Buffer(ins.Literal.Kind,i);
                    break;
                case "push":''')
    runtime = replace((folder / "runtime.csx").read_text(), "\t\tPc = method.Entry;", """        if(Program.BenchMode==1){Run(method);return;}
        Pc = method.Entry;""")
    helpers = "" if production else (HERE / "helpers.txt").read_text()
    runtime = replace(runtime, "\tpublic int Pc;", run + "\n" + helpers + "\n\tpublic int Pc;")
    compiler = replace((folder / "compiler.csx").read_text(), "public Sandbox.Script Executable;",
                       "public int BenchMode;\n\tpublic Sandbox.Script Executable;")
    compiler = replace(compiler, "if ( Executable != null ) return true;",
                       "if ( BenchMode==1 || Executable != null ) return true;")
    if production:
        # A silent fallback would turn the comparison into stack vs stack.
        compiler = replace(compiler, "if ( optimize && BindScript(true) ) return true;",
                           "if ( BenchMode==2 ) return BindScript(true) && OptimizedEvents==Methods.Count;")
    else:
        compiler = replace(compiler, "SW2Breen.Generate(this)",
                           "BenchMode==2 ? new SWBenchTyped().Generate(this) : SW2Breen.Generate(this)")
        (folder / "benchtyped.csx").write_text((HERE / "typed.txt").read_text())
    chip = replace((folder / "chip.csx").read_text(), "public double LastMilliseconds;",
                   "public int BenchTicks;\n\tpublic double LastMilliseconds;")
    chip = replace(chip, "budget.Record(owner,LastMilliseconds);",
                   "budget.Record(owner,LastMilliseconds);\n\t\t\t\t\tBenchTicks++;")
    for name, text in [("compiler", compiler), ("runtime", runtime), ("chip", chip)]:
        (folder / f"{name}.csx").write_text(text)


def prepare(production):
    out = Path(tempfile.mkdtemp(prefix="swire-e2-compare."))
    project = out / "s_wire.sbproj"
    if production:
        shutil.copytree(HERE.parents[1] / "Assets", out / "Assets")
        shutil.copyfile(HERE.parents[1] / project.name, project)
    else:
        archive = git("archive", REV, "Assets", "s_wire.sbproj")
        with tarfile.open(fileobj=io.BytesIO(archive)) as files:
            files.extractall(out, filter="data")
    info = json.loads(project.read_text())
    info.update(Ident=IDENT, Title="S&Wire E2 comparison")
    info["Metadata"].pop("WorkshopId", None)
    project.write_text(json.dumps(info, indent=2))
    for folder in ("Localization", "ProjectSettings"):
        (out / folder).mkdir()
    instrument(out / "Assets/swire/e2", production)
    print(out)


def trigger(phase, out):
    out = out.resolve()
    if json.loads((out / "s_wire.sbproj").read_text())["Ident"] != IDENT:
        raise ValueError("Select the disposable comparison project")
    text = (HERE / "cases.txt").read_text() + (HERE / f"{phase}.txt").read_text()
    # Install the complete test in one rename so hotload never sees a partial script.
    with tempfile.NamedTemporaryFile(mode="w", dir=out, delete=False) as handle:
        handle.write(text)
    Path(handle.name).replace(out / "Assets/e2probe.csx")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("phase", choices=["prepare", "check", "live", "load"])
    cli.add_argument("project", nargs="?", type=Path)
    cli.add_argument("--production", action="store_true", help="Prepare the working tree with its own optimizer")
    args = cli.parse_args()
    if args.phase == "prepare":
        prepare(args.production)
    elif args.project:
        trigger(args.phase, args.project)
    else:
        cli.error("Supply the temporary directory printed by prepare")
