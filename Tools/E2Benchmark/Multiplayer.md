# Mixed multiplayer E2 quota test at `f989890`

This report predates [direct compilation](Direct.md). Its split-quota recommendation was based on the cost of the old fallback path.

**For a new multiplayer server, I recommend 1,280 ops per chip per fixed step, with 4,096 for chips limited to optimized numeric arithmetic and direct sine and cosine.** Keep the existing 2 ms owner and 5 ms scene thresholds. With only one setting, use 1,280 for this workload. The installed default remains 2,048. Lowering it can fault existing programs, so offer the stricter profile as an opt-in on existing servers.

The larger allowance would need a compiler check covering the entire chip. A chip capable of Wirelink, buffer, device, world or other native calls, or of falling back to stack Breen, should keep the general allowance under this proposal. `OptimizedEvents` alone cannot distinguish a math loop from a loop writing screen cells. The test assigned allowances to known workloads explicitly.

## Results

The longer confirmation runs scheduled 16,000 chip updates per configuration. Both delivered all 400 scheduled RGB uploads. No chip missed two consecutive steps. The split budget increased arithmetic from 66 to 215 iterations and trig from 55 to 177 pairs per step.

| Ops for general / math chips | Updates delivered | Scene p95 | Busiest owner p95 | Steps reaching 5 ms |
|---|---:|---:|---:|---:|
| 1,280 / 1,280 | 15,986 (99.91%) | 3.90 ms | 1.77 ms | 7 of 2,000 |
| 1,280 / 4,096 | 15,971 (99.82%) | 4.44 ms | 1.84 ms | 18 of 2,000 |

With one common limit and loops filled to capacity, 1,280 was the highest tested value meeting both p95 targets. A single fallback function loop at the existing 2,048 limit took a median 2.154 ms. That alone can exhaust a player's 2 ms allocation. The comparable optimized arithmetic chip took 0.148 ms. In two rounds the Ranger chip sharing that player's allocation missed all 100 measured updates. Rotating which chip runs first is worth testing separately.

| Uniform ops | Peak updates delivered | Scene p95 | Busiest owner p95 | Most misses by one chip in 100 steps |
|---|---:|---:|---:|---:|
| 1,024 | 100.00% | 3.29 ms | 1.39 ms | 0 |
| 1,280 | 99.69% | 3.76 ms | 1.84 ms | 4 |
| 1,408 | 99.78% | 4.04 ms | 2.05 ms | 6 |
| 1,536 | 99.56% | 4.28 ms | 2.08 ms | 8 |
| 1,664 | 99.38% | 4.56 ms | 2.08 ms | 8 |
| 1,792 | 97.78% | 4.90 ms | 2.30 ms | 26 |
| 2,048 | 92.78% | 5.16 ms | 2.51 ms | 100 |

Holding the programs fixed at about 750 ops delivered 100% of updates at both 2,048 and 4,096. When the five loops used roughly 95% of the available quota, delivery fell from 99.46% at 2,048 to 71.38% at 4,096. Six individual chip runs at 4,096 lost all 100 measured steps. Exact misses vary with execution order. Keeping six chips at 2,048 and giving only the math pair 4,096 delivered 100% in the moderate mix but 94.16% in the heavy mix. The latter reached 5 ms on 132 of 400 steps.

## What ran

On 21 December 2026 a private s&box 26.12.18 editor host and three separate local game clients ran on one Linux machine with a Ryzen 9 9950X3D. Each of four active connections owned two network-spawned E2 chips. The benchmark checked ownership, connection state and the 50 Hz fixed step throughout. The three client logs independently confirmed changes to the replicated Digital Screen seed. The players were stationary. The test did not simulate WAN conditions, measure client presentation latency or cover public server scale.

The [probe](mixed.txt) built these pairs using the existing [Play programs](cases.txt). Each round rotated player assignments and chip creation order. The pairings stayed fixed.

| Pair | First chip | Second chip |
|---|---|---|
| A | Numeric arithmetic loop | Writes to a 256 × 256 integer buffer |
| B | Degree-based sine and cosine loop | Seeded 256 × 256 RGB upload every 100 ms of admitted chip time |
| C | Wirelink cell writes to a separate Digital Screen | Rotate a box on a Graphics Screen |
| D | Arithmetic through a user function using stack Breen | 1,024-unit Ranger trace and distance read |

The benchmark checked actual op totals, chosen backend, outputs, memory reads and EGP angle on admitted updates. The RGB program used the minimal fixture with a configured, connected display. Its startup cost was 4 ops and each upload cost 475. EGP cost 19 and Ranger cost 48. A pilot caught a delayed first execution being mistaken for a frame. The final runs checked startup and uploads separately.

## How to read the measurements

The [chip stopwatch](../../Assets/swire/e2/chip.csx#L475) covers input sampling, events and execution including native calls. The benchmark sums only admitted work for the same fixed step. Scene time is the sum for all eight chips. Owner time is the largest of the four pair sums in that step. Both use nearest-rank p95. Deferrals count against update delivery, including idle interval checks. A deferred chip can make measured CPU time look lower even as throughput falls. The [scheduler](../../Assets/swire/e2/budget.csx) checks 2 ms per owner and 5 ms per scene before starting the next chip. It can overshoot either value. Compilation, output publication, display refresh, rendering and networking fall outside the timer.

I used three targets for a candidate quota. At least 99% of scheduled updates should run, both p95 times should stay below the scheduler thresholds and every chip should get time in every round. These are evaluation criteria for this workload. A later chip can still miss a run of steps. Scores can vary with CPU contention, the order in which the engine ticks components, player builds and native calls.

The test used 120 groups with 30 warm-up steps each, then 15,200 measured fixed steps and 121,600 scheduled chip updates. The host bound a fresh program per chip. Only the disposable project added an observation timestamp and admission counter to the chip. The probe set each machine's runtime budget. It did not change the scheduler or install a new quota policy.

| Run | Rounds × steps per condition | Workload |
|---|---|---|
| `run` | 3 × 100 | Fixed loops targeting 768 ops at both 2,048 and 4,096. The moderate mix targets 95% of the quota on the optimized arithmetic, trig and buffer loops and 45% on Wirelink and user functions. Heavy targets 95% on all five. |
| `followup` | 4 × 100 | Peak fills each loop to the largest whole iteration count that fits. Split fills the same loops with a 1,280 base and a separate quota for arithmetic and trig only. |
| `boost` | 4 × 100 | Repeat moderate and heavy while holding six chips at 2,048. Vary only the arithmetic and trig budgets. |
| `sustain` | 4 × 500 | Repeat peak at 1,280 and split at 1,280 with 4,096 for the two math chips. |

## Reproduce

Run `python3 Tools/E2Benchmark/summarize_mixed.py` to validate the [saved timings](mixed-samples.txt.gz). The archive contains only benchmark records. A dash means deferred, and the eight columns are the first chips A–D followed by the second chips A–D. Measured chip times are in microseconds.

1. Use a checkout of `f989890` for the previous compiler and harness. Run `python3 Tools/E2Benchmark/mixed.py prepare` there. Open the printed directory's `s_wire.sbproj` and set `D` to that directory.
2. Start a private hosted Play session in `swire_testing`. Use the editor's **Join via new instance** three times. Wait for four active players.
3. Run `python3 Tools/E2Benchmark/mixed.py run "$D"`. Wait for `E2MIX DONE 48`. Repeat with `followup`, `boost` and `sustain`, waiting for DONE 40, 24 and 8 respectively. Keep the same host log and check the three client logs for `E2MIX peer saw 5 seeds`.
4. Run `python3 Tools/E2Benchmark/summarize_mixed.py /path/to/sbox/logs/sbox-dev.log --export /tmp/mixed-samples.txt.gz`. Close the test clients and stop Play.

Wiremod revision `d2535e0ae77755695079c32d7b75c7dba528f3ce` tracks [elapsed time separately from operations](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/init.lua#L120) and exposes [per-player CPU usage and perf checks](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/core/core.lua#L215). The [Ranger reference](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/core/ranger.lua#L326) and [display references](README.md#what-ran) informed the workloads. The quota units, time thresholds, buffer path and split-budget experiment are specific to S&Wire.
