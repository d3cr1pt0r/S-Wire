"""Inject one Tests/Play fixture into an empty isolated swire_testing host."""
from pathlib import Path
import argparse
import time

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("fixture")
parser.add_argument("project", type=Path, help="Isolated copy, with Play already running")
parser.add_argument("editor", type=Path, help="s&box installation")
args = parser.parse_args()
root = Path(__file__).resolve().parents[1]
if root == args.project.resolve():
    parser.error("Use an isolated project copy for the Play fixture")
tests = root / "Tests/Play"
template = (tests / "modes.csx.in").read_text()
first, body = (tests / (args.fixture + ".csx")).read_text().split("\n", 1)
_, tool, device = first.split()
template = template.replace("PLACE_TYPE", tool).replace("DEVICE_TYPE", device)
setup, rest = body.split("// PREVIEW")
preview, actions = rest.split("// ACTIONS")
if "// SOURCES" in setup:
    sources, setup = setup.split("// SOURCES")
    template = template.replace("// SOURCES", sources)
script = template.replace("// CONFIGURE", setup).replace("// PREVIEW", preview).replace("// ACTIONS", actions)
log = args.editor / "logs/sbox-dev.log"
pos = log.stat().st_size
fixture = args.project / "Assets/portsfixture.csx"
# The frame callback must keep its module until Play stops.
with fixture.open("x") as f:
    f.write(script)
marker = "PortPlay " + device + " failures "
for _ in range(240):
    time.sleep(0.25)
    with log.open("rb") as f:
        f.seek(pos)
        report = f.read().decode(errors="replace")
    if marker in report or "Exception:" in report or "Exception when calling" in report or "portsfixture.csx(" in report:
        break
print(report[-3000:])
if marker + "0 " not in report or "PortPlay FAILED" in report or "Exception:" in report or "Exception when calling" in report:
    raise SystemExit("Play failed or timed out. Stop Play and move the fixture out of Assets before retrying.")
