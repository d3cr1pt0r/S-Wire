"""Validate all three benchmark phases and report warm execution times."""
import argparse
from collections import defaultdict
from math import ceil, isfinite
from pathlib import Path
from statistics import median

MODES = ["stack", "old", "typed"]
OPS = {"adder": 5, "math": 1911, "trig": 1851, "buffer": 1837, "wire": 1741, "bulk": 475, "egp": 19}
HERE = Path(__file__).resolve().parent


def require(condition, detail):
    if not condition:
        raise ValueError(f"Invalid or incomplete comparison: {detail}")


def phase(log, prefix, start, end):
    """Use only the last invocation. Discard wall clock, other logs and user details."""
    lines = [line.split(prefix, 1)[1].strip() for line in log.splitlines() if prefix in line]
    require(start in lines, start)
    lines = lines[len(lines) - 1 - lines[::-1].index(start):]
    require(lines[-1] == end and not any("FAIL" in line for line in lines), lines[-1])
    return lines


def single(lines):
    order = [(r, case, (pos+r) % 3) for r in range(3) for case in OPS for pos in range(3)]
    result = defaultdict(list)
    binds = defaultdict(list)
    completed = 0
    active = None
    for line in lines[1:-1]:
        event, r, case, mode, *values = line.split()
        key = int(r), case, int(mode)
        require(key == order[completed], line)
        if event == "start":
            require(active is None and values[0::2] == ["bind_us", "dt"] and float(values[3]) == .02, line)
            binds[case, int(mode)].append(float(values[1]))
            active = []
        elif event == "us":
            require(active is not None and len(values) == 9, line)
            active.extend(map(float, values[1:]))
            require(len(active) == int(values[0]), line)
        else:
            require(event == "end" and values[::2] == ["ops", "steps", "deferred", "frames"], line)
            expected = (OPS[case], 240, 0, 48) if case == "bulk" else (OPS[case], 120, 0, 0)
            require(tuple(map(int, values[1::2])) == expected, line)
            require(len(active) == (40 if case == "bulk" else 96), line)
            require(all(isfinite(t) and t > 0 for t in active), line)
            result[case, int(mode)].append(active)
            active = None
            completed += 1
    require(completed == len(order), completed)
    print("Times in microseconds. The last three columns are individual round medians.")
    print("case   backend   ops    n   median      p95  >=2ms  compile+bind median   rounds")
    for case in OPS:
        for i in [1, 0, 2]:
            runs = result[case, i]
            times = sorted(t for run in runs for t in run)
            n = len(times)
            p95 = times[ceil(n * .95) - 1]
            print(f"{case:6} {MODES[i]:7} {OPS[case]:5} {n:4} {median(times):8.1f} {p95:8.1f} "
                  f"{sum(t>=2000 for t in times):6} {median(binds[case, i]):20.1f}  ",
                  " ".join(f"{median(run):.1f}" for run in runs))


def multi(lines):
    groups = defaultdict(list)
    order = [(r, cap, (pos+r) % 3) for r in range(3) for cap in (2048, 4096) for pos in range(3)]
    require(len(lines) == len(order) + 2, "load rows")
    for line, expected in zip(lines[1:-1], order):
        label, *values = line.split()
        r, cap, mode, *ticks = map(int, values)
        require(label == "row" and (r, cap, mode) == expected, line)
        require(len(ticks) == 4 and all(0 <= n <= 96 for n in ticks), line)
        groups[cap, mode].extend(ticks)
    print("Four chips. Successful steps out of 1152, deferrals, chips with zero steps per round.")
    for cap in (2048, 4096):
        for i in [1, 0, 2]:
            counts = groups[cap, i]
            print(cap, MODES[i], sum(counts), 1152-sum(counts), counts.count(0), "of 12")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("log", type=Path, nargs="?", default=HERE / "samples.txt")
    parser.add_argument("--export", type=Path, help="Save only the checked comparison records")
    args = parser.parse_args()
    log = args.log.read_text(errors="replace")
    live = phase(log, "E2LIVE ", "RUN True", "DONE 63")
    load = phase(log, "E2LOAD ", "RUN", "DONE 18")
    checks = phase(log, "E2CHECK ", "RUN", "faults 6/6")
    require(len(checks) == 15 and checks[7] == "displays 6/6", "display and fault checks")
    for i, line in enumerate(checks[1:7]):
        require(line == f"display {i//3} {i%3} True", line)
    for i, line in enumerate(checks[8:-1]):
        expected = "Instruction limit" if i < 3 else "Buffer index out of bounds"
        require(line.startswith(f"result {7+i//3} {i%3} ") and line.endswith(expected), line)
    single(live)
    multi(load)
    print("All six display and six fault checks passed.")
    if args.export:
        with args.export.open("x") as f:
            for tag, lines in [("E2LIVE", live), ("E2LOAD", load), ("E2CHECK", checks)]:
                for line in lines:
                    print(tag, line, file=f)


if __name__ == "__main__":
    main()
