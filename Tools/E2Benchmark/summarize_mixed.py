"""Validate the four-player benchmark runs and report actual admitted chip time."""
import argparse
import gzip
from collections import defaultdict
from math import ceil, isfinite
from pathlib import Path
from statistics import median

FIRST = [1024, 1536, 2048, 2304, 2560, 3072, 4096]
SECOND = [1024, 1280, 1408, 1536, 1664, 1792, 2048, 2048, 3072, 4096]
PROFILES = ["fixed", "mixed", "heavy", "peak", "split", "mix+", "heavy+", "long", "splitL", "paired"]


def require(ok, label):
    if not ok:
        raise ValueError(f"Invalid mixed benchmark: {label}")


def schedule(series):
    if series == 4:
        for r in range(4):
            yield r, 9, 4096
            for i in range(7):
                yield r, 3, FIRST[(i+r*3) % 7]
    elif series == 3:
        for r in range(4):
            for i in range(2):
                p = (i+r) % 2
                yield r, 7+p, (1280, 4096)[p]
    elif series == 2:
        for r in range(4):
            for i in range(6):
                yield r, 5 + (i+r) % 2, 2048 + ((i//2 + r) % 3)*1024
    elif series == 1:
        for r in range(4):
            for i in range(10):
                p = (i + 3*r) % 10
                yield r, 4 if p >= 7 else 3, SECOND[p]
    else:
        for r in range(3):
            yield r, 0, (2048, 4096)[r % 2]
            for i in range(14):
                yield r, 1 + (i+r) % 2, FIRST[(i//2 + r*3) % 7]
            yield r, 0, (4096, 2048)[r % 2]


def expected(profile, cap):
    for i, (base, step) in enumerate(zip([11, 11, 13, 11, 13], [19, 23, 27, 22, 19])):
        quota = cap if i < 2 or profile < 4 else (2048 if profile in (5, 6) else 1280)
        fraction = 45 if profile in (1, 5) and i in (2, 3) else 95
        target = quota*fraction//100
        if profile == 0:
            target = 768
        if profile in (3, 4, 7, 8):
            target = quota
        iterations = (100, 80, 64, 100, 96)[i] if profile == 9 else (target-base)//step
        yield base + step*iterations
    yield from (475, 19, 48)


def parse(text, series_ids=(0, 1, 2, 3)):
    lines = [s.split("E2MIX ", 1)[1].strip() for s in text.splitlines() if "E2MIX " in s]
    first = [i for i, s in enumerate(lines) if s.startswith("RUN ")]
    require(len(first) >= len(series_ids), "need all benchmark runs")
    records = lines[first[-len(series_ids)]:]
    lines = iter(records)
    groups = defaultdict(list)
    for series in series_ids:
        require(next(lines) == "RUN owners 4 dt 0.02", "connections or timestep")
        for group, (r, profile, cap) in enumerate(schedule(series)):
            require(next(lines) == f"start {group} {r} {profile} {cap}", f"order at {group}")
            rows = []
            size = 500 if series == 3 else 100
            for n in range(10, size+1, 10):
                tag, key, index, *samples = next(lines).split()
                require((tag, int(key), int(index), len(samples)) == ("us", group, n, 10), (key, n))
                for sample in samples:
                    times = sample.split(",")
                    require(len(times) == 8 and all(t == "-" or isfinite(float(t)) and float(t) > 0
                                                   for t in times), sample)
                    rows.append([0 if t == "-" else float(t)/1000 for t in times])
            tag, key, frames, elapsed, *ops = next(lines).split()
            require(tag == "end" and int(key) == group and len(ops) == 8, key)
            require(isfinite(float(elapsed)) and float(elapsed) > 0, elapsed)
            for i, (actual, wanted) in enumerate(zip(map(int, ops), expected(profile, cap))):
                # A chip can be starved through both warm-up and measurement.
                ran = sum(row[i] > 0 for row in rows)
                require(actual == wanted or (actual == 0 and ran < (5 if i == 5 else 1)), (group, i, actual))
            runs = sum(row[5] > 0 for row in rows)
            require(runs//5 <= int(frames) <= ceil(runs/5), (group, frames))
            groups[profile, cap].append((rows, int(frames), float(elapsed)))
        require(next(lines) == f"DONE {group+1}", "incomplete run")
    require(next(lines, None) is None, "unexpected trailing data")
    return records, groups


def p95(items):
    return sorted(items)[ceil(len(items)*.95)-1]


def report(groups):
    print("Times in ms per fixed step. Worst is a single slot over one round (100 steps, 500 for long and splitL).")
    print("mix    quota steps median scene95 owner95 >=5ms >=2ms missed  worst  zero frames delivery")
    for (profile, cap), batches in sorted(groups.items()):
        rows = [row for batch, _, _ in batches for row in batch]
        frames = sum(n for _, n, _ in batches)
        scene = [sum(row) for row in rows]
        owner = [max(row[i] + row[i+4] for i in range(4)) for row in rows]
        misses = [chip.count(0) for batch, _, _ in batches for chip in zip(*batch)]
        total = sum(misses)
        print(f"{PROFILES[profile]:6} {cap:5} {len(rows):5} {median(scene):6.2f} {p95(scene):7.2f} "
              f"{p95(owner):7.2f} {sum(v >= 5 for v in scene):5} {sum(v >= 2 for v in owner):5} "
              f"{total:6} {max(misses):6} {misses.count(len(batches[0][0])):5} {frames:6} {100-total*100/(8*len(rows)):7.2f}%")
    if (9, 4096) in groups:
        for slot, name in [(0, "Inline"), (3, "Function")]:
            times = [row[slot] for rows, _, _ in groups[9, 4096] for row in rows if row[slot]]
            print(f"{name} 100 iterations: {len(times)} updates, median {median(times)*1000:.1f} us, "
                  f"p95 {p95(times)*1000:.1f} us")
    elapsed = [ms*100/len(rows) for batches in groups.values() for rows, _, ms in batches]
    print(f"Wall ms per 100 steps: {min(elapsed):.1f} to {max(elapsed):.1f}")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("log", nargs="?", type=Path, default=None)
    cli.add_argument("--direct", action="store_true", help="Validate the run and direct series")
    cli.add_argument("--export", type=Path, help="Save only the validated timing records (.txt or .txt.gz)")
    args = cli.parse_args()
    if args.log is None:
        args.log = Path(__file__).with_name("direct-samples.txt.gz" if args.direct else "mixed-samples.txt.gz")
    data = args.log.read_bytes()
    if args.log.suffix == ".gz":
        data = gzip.decompress(data)
    records, groups = parse(data.decode(errors="replace"), (0, 4) if args.direct else (0, 1, 2, 3))
    report(groups)
    if args.export:
        clean = "".join(f"E2MIX {record}\n" for record in records).encode()
        with args.export.open("xb") as f:
            f.write(gzip.compress(clean, mtime=0) if args.export.suffix == ".gz" else clean)
