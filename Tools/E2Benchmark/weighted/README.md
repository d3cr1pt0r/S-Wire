# Weighted E2 operations in direct Breen

## Integrated host settings

The [production default](../../../Docs/ServerLimits.md) is **16,384 weighted operations per chip step**. The baseline uses the direct validated Breen runtime from S&Wire 3304232 with 2,048 operations. Both were tested in the same private s&box lobby on 21 December 2026 with one host, three local clients, eight chips and four owner rotations. Each rotation discarded 30 warm-up steps and measured 400 steps at 50 Hz. The two runs were sequential. Full cost sums the elapsed time in all eight chip Step calls, including the surrounding device work.

| E2 runtime | Mean per tick | p95 per tick | p95 busiest owner | Deferred / 12,800 | Accepted RGB frames |
| --- | ---: | ---: | ---: | ---: | ---: |
| [Before](before.txt.gz) | 1.951 ms | 2.610 ms | 1.534 ms | 1 | 320 |
| [Integrated](current.txt.gz) | 1.885 ms | 2.563 ms | 1.585 ms | 3 | 320 |

| Completed iterations in one chip step | Arithmetic | Trig | Screen cells | Numeric helper | Fixed buffer |
| --- | ---: | ---: | ---: | ---: | ---: |
| Before | 107 | 88 | 75 | 92 | 107 |
| Integrated | 861 | 711 | 75 | 743 | 302 |

Each client reported five changing seeded frames in both runs. The other two jobs exercised an EGP display and a ranger. A preliminary integrated run took 2.173 ms on average with 31 deferrals. The final implementation fetches the host rule table once per chip step and reuses it through all Wirelink calls. The measurements include scheduling noise and other local editor activity. Mean and p95 chip times were close, and the number of deferrals varied. These data cannot establish a whole-server CPU or bandwidth guarantee.

In a separate two-player Play test of the integrated pricing, the computed RGB frame completed in 219 chip steps with 301 pixels per fill step, a peak of 16,291 ops and zero deferrals. The host checked the values in all 65,536 buffer and screen cells. The client checked cells 0, 32,073 and 65,535. The probe counted elapsed chip steps using the runtime's elapsed time and delta. The first attempt used the observer's fixed tick index, which could be offset from the chip's own step counter.

To reproduce the integrated mixed tests with the default settings, run the following from the repository root with Git history available.

1. Set `W=Tools/E2Benchmark/weighted`. Run `python3 "$W/run.py" prepare-before` and open the temporary project it prints. Use that directory as `D`.
2. Host a private lobby and join three local instances. After all four players are active, run `python3 "$W/run.py" mixed "$D"`. Wait for `E2BEFORE DONE 4`. Report with `python3 "$W/report.py" /path/to/sbox/logs/sbox-dev.log --kind before`.
3. Repeat with `prepare-current`, `E2CURRENT DONE 4` and `--kind current`. Both projects use current device code with timing probes only in the temporary chip file. The before project substitutes the pinned E2 folder. To check the saved samples without running s&box, run `python3 "$W/report.py"`.

## Original private prototype

The following study on revision 3304232 compares five schedules under the [experimental compiler](quota.patch), [checks and probe](checks.patch) and [full-frame test](frame.txt). The experimental switches are isolated to the temporary editor project. Its longer paired run delivered about eight times as much arithmetic and 2.8 times as many fixed-buffer writes per update. A computed 256 × 256 image took 4.42 simulated seconds through host acceptance, down from 12.64.

## What changes

Wiremod d2535e0 charges [compiled blocks and function costs](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/base/compiler.lua#L271), tracks [time and operations separately](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/init.lua#L120) and offers [quota queries and perf](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/core/core.lua#L238). This experiment preserves those principles and S&Wire's fixed-step semantics. The prices and admission thresholds are S&Wire choices.

Each chip has one deterministic counter shared across events in a step. The private default is 16,384 ops, eight times the original limit. The comparison runs also use factors of 1, 4, 16 and 32. The scheduler still checks 2 ms per owner and 5 ms per scene between chips. No player source or setting selects the rate.

1. Charge one per executed instruction, using the existing block boundaries. Direct arithmetic, control flow, user calls and the six directly compiled sine and cosine signatures stay inexpensive. Their existing argument and call charges still apply.
2. Some operations also restore full price on a limited number of instructions. A field store restores up to two, a fixed array access up to five and a host API, allocation, other index or nonnumeric operator up to 24. This accounts for some of the loop and argument work around expensive calls. The compiler sums these weights once per block. The executing block applies the sum before any side effects.
3. At scale eight, restoring full price adds seven units per instruction. Each executed instruction can have its discount removed once at most. Branches that never execute contribute nothing. User functions share the current event's discount count. The next event begins with zero discounts and carries forward the ops already spent.
4. Multiply native charges and variable fees such as the cells in a Wirelink transfer by the scale. The six directly compiled trig signatures keep their old fees. The editor displays base fees. Actual costs include instructions and any data-dependent fees.

For any identical execution path, each prefix costs at most the old charge multiplied by the scale. The cap prevents a short script with many native calls from suddenly costing more than its entire allowance. A loop with 19 primitive ops per iteration can still execute 19 ops per iteration. A fixed array store in that loop adds up to 35 ops at scale eight. The measured buffer loop therefore spends 54 per iteration and 27 in overhead. The direct screen loop remains at 75 completed iterations per tick. Other mixes may reach more host calls if they contain substantial computation between calls.

The prototype also compiles checked fixed int and float indexing directly. Bounds failures use the original diagnostic path. Packed randomized buffers share signed read and edit tracking with the host. Wirelink permissions, device code, publication, stack limits and the temporary allocation limit are unchanged. The speed measurements include this array optimization. Raising prices and the ceiling alone would give a different result.

## Compatibility and acceptance

- Compare outputs, fields, buffers, fault lines, control flow, spent ops and partial effects against the test interpreter. Sweep both individual ops and scaled budgets. Check for bounded infinite loops, shared event costs, stack and allocation limits, invalid uploads preserving the prior executable, and correct quota queries.
- At every scale the test screen program completes 75 writes. When asked for 76 or 77 it commits the 76th write, then reaches its limit before another write or the completion flag. Over-budget fixed-array transfers must preserve the screen. Check packed edits over multiple randomized frames.
- In Play, compare full chip time, tail time, busiest-owner cost and missed updates, with the same devices and four owners. Verify actual operation charges and changing outputs. Validate a computed 256 × 256 image on the host and sample it on three clients.
- Treat increases in time or missed steps as open stability concerns. Compare dedicated-host tick time, allocation pressure, network bytes and client display costs before considering rollout. The benchmark cannot certify public-server behavior. Code using hard-coded operation thresholds, `perf()` or quota queries can take different branches. Scripts that previously exhausted the quota can now reach additional side effects.

## Test environment and results

On 21 December 2026 a Linux s&box 26.12.18 editor host and three local clients ran on one Ryzen 9 9950X3D. Each player owned two networked chips. Each schedule ran four times, rotating creation order, ownership and test order. After 30 warmup steps each run recorded 150 fixed steps. A sample covers eight complete chip Step calls including output publication. It excludes compilation, separate device updates, network serialization and client rendering. Owner p95 uses admitted execution time for the busiest owner in each step. A deferral means the scheduler skipped an update after reaching its elapsed time threshold.

The mixed run filled arithmetic, trig, direct screen, numeric helper and fixed-buffer loops to their predicted whole iteration limits. A seeded screen, EGP and Ranger kept their original work. Every schedule delivered 120 seeded uploads. The comparison used one quota and pricing model across all eight chips within a run. At scale one the generator emits the original generic array path and original block charges.

| Ops | Arithmetic | Trig pairs | Helper | Buffer writes | Screen writes | Mean ms | p95 ms | Owner p95 ms | Deferred / 4,800 |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 2,048 | 107 | 88 | 92 | 107 | 75 | 1.948 | 2.645 | 1.586 | 0 |
| 8,192 | 430 | 355 | 371 | 240 | 75 | 1.897 | 2.729 | 1.712 | 8 |
| 16,384 | 861 | 711 | 743 | 302 | 75 | 1.862 | 2.546 | 1.676 | 0 |
| 32,768 | 1,722 | 1,422 | 1,487 | 348 | 75 | 1.892 | 2.620 | 1.608 | 8 |
| 65,536 | 3,445 | 2,846 | 2,975 | 376 | 75 | 1.905 | 2.581 | 1.544 | 1 |

The busiest owner's p95 increased in the short 16,384 trial. A second head-to-head [run](repeat.txt.gz) used four rotations of 400 measured steps per quota. Each delivered 320 seeded uploads. The difference in deferrals was small. The main reason to prefer 16,384 over the higher trials is the consistent throughput and combined chip time across both measurements with a lower maximum amount of new work per chip.

| Ops | Mean ms | p95 ms | Owner p95 ms | Deferred / 12,800 |
|---:|---:|---:|---:|---:|
| 2,048 | 1.945 | 2.574 | 1.708 | 4 |
| 16,384 | 1.822 | 2.425 | 1.525 | 1 |

Under the compute-only mix, two chips each ran arithmetic, trig, helpers and buffer loops. Mean time at 2,048 / 8,192 / 16,384 / 32,768 / 65,536 was 0.705 / 0.448 / 0.491 / 0.563 / 0.680 ms. No updates were deferred.

### Packed buffers and contention

The first version gave fixed arrays a weight of three but used generic host calls for edits to a packed integer array. In the two-buffer compute test this increased mean time from about 0.76 to 2.14 ms. Sharing the packed edit helper with generated code reduced the cost. The final version uses weight five for every fixed numeric array. In four rotations of 80 measured steps with both buffers in packed edit mode, full mean / p95 went from 0.687 / 0.856 ms to 0.616 / 0.762 ms at 16,384. Neither quota missed updates. This stress probe initializes the packed flag and seed on existing buffers. The editor tests separately check actual randomized images, signed edits and untouched values.

The [early contention samples](contention.txt.gz) used the first version with weight three while another editor started on this machine. Stock missed 58 of 4,800 updates and 16,384 missed 120. Load varied sharply across rounds. These samples are kept separately because they cannot isolate the effect of the schedule. The later mixed trial also had a 40 ms fixed-clock gap during one 8,192 round. The number of misses does not increase monotonically with the quota.

### Full 256 × 256 test

Five stationary screens received the same 65,536 individually computed colors. The E2 loop assigns `pixels[i] = i * 251 + 7`. A persistent cursor splits the work across ticks. Each chip submits one complete RGB frame via `Screen.WritePixels(pixels)` on its next admitted update. The five chips started together. The host verified every local value and every screen memory address. Each client verified three published pixels per frame, including the last. See the [records](frame-results.txt).

| Ops | Pixels per full step | Admitted steps including submission | Deferred during trial | Seconds at 50 Hz including deferrals |
|---:|---:|---:|---:|---:|
| 2,048 | 104 | 632 | 0 | 12.64 |
| 8,192 | 238 | 277 | 1 | 5.56 |
| 16,384 | 301 | 219 | 2 | 4.42 |
| 32,768 | 347 | 190 | 3 | 3.86 |
| 65,536 | 375 | 176 | 4 | 3.60 |

This measures simulated time through host acceptance of one calculated image. It excludes network latency and makes no claim about sustained full-frame refresh. Algorithms with more arithmetic or API calls will have different costs.

## Verification and reproduction

The unmodified project passed 13,824 editor checks. The final prototype passed **17,875 checks with zero failures**, including all 1,690 registered signatures. The additional checks include independent accounting in the reference interpreter and the quota probes described above. The editor reported two pre-existing startup warnings about a duplicate SW2Budget declaration and a Digital Screen shader resource version. The source contains one SW2Budget definition. Host execution and client pixel readback succeeded. No display appearance or physical input test was performed.

Run `python3 Tools/E2Benchmark/weighted/report.py` from the repository root to verify the saved recordings and print the measurements without opening the game. It checks group order, samples, exact costs, active counts, interval uploads and completion. The contention recording uses the earlier array price. The other four recordings use the final patch.

To reproduce the Play trials from this checkout, use the following commands at the indicated stages. The test was built against revision `3304232`. Preparation reads the pinned revision from local Git history and applies the patches only in a new temporary directory. The suite also uses that revision’s test harness.

1. Set `W=Tools/E2Benchmark/weighted` and `D=$(python3 "$W/run.py" prepare)`. Open `$D/s_wire.sbproj` in the s&box editor. Set `G` to the s&box installation directory.
2. With Play stopped and this the only open editor, run `python3 "$W/run.py" suite "$D" --game "$G"`. For interactive testing, the disposable project uses 16,384 ops on ordinary uploads. The comparison probes are installed separately.
3. Start a private hosted Play session in `swire_testing` and join three local instances. Wait for four active players. Run `python3 "$W/run.py" mixed "$D"`. Wait for `E2WEIGHT DONE 20` in the host log. Use the same command with `compute`, `packed`, `repeat` and `frame` in turn. Wait for `E2COMPUTE DONE 20`, `E2PACKED DONE 8`, `E2REPEAT DONE 8` or `E2FRAME host verified five frames` before changing probes. Check the three client logs for `E2FRAME peer verified five frames`. The two buffer chips in the packed probe start with packed edit tracking enabled.
4. To check a new recording, use `python3 "$W/report.py" "$G/logs/sbox-dev.log" --kind mixed` with the appropriate host log path and phase. Optional `--export /tmp/mixed.txt.gz` saves only the timing records. The frame probe logs its results directly.
5. Run `python3 "$W/run.py" idle "$D"` after the last group, close the extra clients and stop Play. Reopen the ordinary project to return to the shipping quota.
