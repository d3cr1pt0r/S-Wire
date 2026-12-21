"""Validate saved E2 quota trials or extract only the probe samples from an editor log."""
import argparse
from collections import defaultdict
import gzip
from math import ceil, isfinite
from pathlib import Path
from statistics import mean, median

HERE = Path(__file__).resolve().parent
SCALES = (1, 4, 8, 16, 32)
JOBS = (0, 1, 4, 3, 4, 0, 1, 3)


def require(ok, label):
    if not ok:
        raise ValueError(f"Bad trial data: {label}")


def expected(scale, compute, weight=5):
    extra = scale - 1
    overhead = [11 + 2 * extra] * 5
    overhead[2] = overhead[4] = 13 + 2 * extra
    cost = [19, 23, 27 * scale, 22, 19 + weight * extra]
    loops = [(2048 * scale - base) // step for base, step in zip(overhead, cost)]
    charges = [base + n * step for n, base, step in zip(loops, overhead, cost)]
    if compute:
        return loops, [charges[i] for i in JOBS]
    return loops, charges + [474 * scale + 1, 18 * scale + 1, 48 * scale]


def load(path, kind, export=None):
    compute = kind in ("compute", "packed")
    key = "E2WEIGHT " if kind in ("mixed", "contention") else "E2" + kind.upper() + " "
    scales = (1, 8) if kind in ("packed", "repeat") else SCALES
    if kind in ("current", "before"):
        scales = (8,) if kind == "current" else (1,)
    steps = {"packed": 80, "repeat": 400, "current": 400, "before": 400}.get(kind, 150)
    weight = 3 if kind == "contention" else 5
    raw = path.read_bytes()
    if path.suffix == ".gz":
        raw = gzip.decompress(raw)
    records = [line.split(key, 1)[1].strip()
               for line in raw.decode(errors="replace").splitlines() if key in line]
    start = max(i for i, line in enumerate(records) if line.startswith("RUN "))
    records = records[start:]
    lines = iter(records)
    require(next(lines) == "RUN owners 4 dt 0.02", "owners and timestep")
    groups = defaultdict(list)
    for group in range(4 * len(scales)):
        r, j = divmod(group, len(scales))
        scale = scales[((j if r % 2 == 0 else len(scales)-1-j) + r//2*3) % len(scales)]
        require(next(lines) == f"start {group} {r} {2048 * scale}", f"order {group}")
        rows = []
        for tick in range(10, steps+1, 10):
            op, index, end, *samples = next(lines).split()
            require((op, int(index), int(end), len(samples)) == ("us", group, tick, 10), tick)
            for sample in samples:
                row = []
                for item in sample.split(","):
                    active, total = item.split("/")
                    a = 0 if active == "-" else float(active)
                    t = float(total)
                    require(isfinite(t) and t >= a >= 0 and (a > 0 or active == "-"), item)
                    row.append((a, t))
                require(len(row) == 8, sample)
                rows.append(row)
        op, index, frames, elapsed, *spent = next(lines).split()
        require(op == "end" and int(index) == group and isfinite(float(elapsed)) and float(elapsed) > 0, group)
        require(list(map(int, spent)) == expected(scale, compute, weight)[1], (scale, spent))
        active = 0 if compute else sum(row[5][0] > 0 for row in rows)
        require(active//5 <= int(frames) <= ceil(active/5), (active, frames))
        groups[scale].append((rows, int(frames), float(elapsed)))
    require(list(lines) == [f"DONE {4 * len(scales)}"], "completion")
    if export:
        export.write_bytes(gzip.compress("".join(key + line + "\n" for line in records).encode(), mtime=0))
    return groups


def p95(values):
    return sorted(values)[ceil(len(values)*.95)-1]


def report(groups, kind):
    compute = kind in ("compute", "packed")
    print("ops    loops (math trig wire helper buffer)  full ms mean/p95   owner95  missed  RGB   active median per chip (us)")
    for scale, batches in sorted(groups.items()):
        rows = [row for batch, _, _ in batches for row in batch]
        full = [sum(t for _, t in row)/1000 for row in rows]
        owner = [max(row[i][0]+row[i+4][0] for i in range(4))/1000 for row in rows]
        missed = sum(a == 0 for row in rows for a, _ in row)
        medians = [round(median(a for a, _ in col if a), 1) for col in zip(*rows)]
        loops = expected(scale, compute, 3 if kind == "contention" else 5)[0]
        if compute:
            loops[2] = "-"
        print(f"{scale*2048:5}  {str(loops):35} {mean(full):.3f} {p95(full):.3f}     {p95(owner):.3f}"
              f"    {missed:4}  {sum(f for _, f, _ in batches):3}  {medians}")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("log", type=Path, nargs="?")
    cli.add_argument("--kind", choices=("before", "current", "mixed", "compute", "packed", "repeat", "contention"), default="mixed")
    cli.add_argument("--export", type=Path)
    args = cli.parse_args()
    if args.log:
        report(load(args.log, args.kind, args.export), args.kind)
    else:
        for name in ("before", "current", "mixed", "compute", "packed", "repeat", "contention"):
            print(name)
            report(load(HERE / f"{name}.txt.gz", name), name)
