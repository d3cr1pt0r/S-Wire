# Direct validated Breen in multiplayer

This historical comparison predates [weighted operations](weighted/README.md). The current default is 16,384 weighted ops. The reproduction command uses the pinned direct runtime.

**Keep 2,048 ops per chip per fixed step as the default.** Direct calls removed the main reason for the earlier split-quota recommendation. A common 2,560-op limit is worth a longer server trial. At 3,072 the busiest owner's p95 exceeded 2 ms, and at 4,096 the Graphics Screen chip missed 245 of 400 peak-load steps. The test only changed quotas in a disposable project.

## Equal work

Both chips summed `i * 0.234 + 1.5` for 100 iterations and produced 1,308.3. One called a user function on every iteration. The paired run used a test limit of 4,096 because the function version still needs 2,211 ops. All 400 updates per chip ran.

| Program | Ops | Median per update | p95 |
|---|---:|---:|---:|
| Inline | 1,911 | 18.9 µs | 100.8 µs |
| Function | 2,211 | 24.2 µs | 46.2 µs |

The median difference was 5.3 µs over 100 calls. It includes the cost of checking limits and entering and leaving the function. The cost in ops is unchanged. Both versions load the loop variable. Each function invocation adds three charged operations for the call, the parameter read and the return.

The [previous 0.148 ms and 2.154 ms figures](Multiplayer.md) came from filling the 2,048-op budget. That allowed **107 inline iterations and 92 function iterations**. Repeating that profile with direct compilation gave medians of **0.0175 ms and 0.0269 ms** respectively. The old and new measurements came from separate sessions. Use the paired run above to compare identical work.

## Common quota under load

The peak run filled each loop to the maximum whole iteration count that fit. Each row represents 400 measured fixed steps and 3,200 scheduled chip updates. Scene time sums admitted chip time per step. Owner time is the largest of the four owners' sums on that step. The scheduler checks time between chips, so an individual call can overrun a threshold.

| Ops | Scene p95 | Busiest owner p95 | Deferred updates | Delivered |
|---:|---:|---:|---:|---:|
| 1,024 | 1.83 ms | 0.97 ms | 0 | 100% |
| 1,536 | 2.11 ms | 1.33 ms | 0 | 100% |
| 2,048 | 2.37 ms | 1.54 ms | 0 | 100% |
| 2,304 | 2.57 ms | 1.69 ms | 0 | 100% |
| 2,560 | 2.73 ms | 1.73 ms | 0 | 100% |
| 3,072 | 3.06 ms | 2.07 ms | 10 | 99.69% |
| 4,096 | 3.56 ms | 2.43 ms | 248 | 92.25% |

At 4,096 ops the median individual Wirelink loop took 2.029 ms. It shared its owner with the Graphics Screen chip. At 2,560 ops the owner threshold was reached on six peak steps even though no updates were deferred. Short runs can vary. The separate 95%-load run deferred seven updates at 2,304 and none at 2,560.

## Test setup

On 21 December 2026 a Linux s&box 26.12.18 editor host and three local clients ran on one Ryzen 9 9950X3D. Each player owned two networked chips. The [workloads and owner pairings](Multiplayer.md#what-ran) stayed the same across compilers. The [probe](mixed.txt) checked actual charges, outputs, device state, ownership and connections. It rotated owners and creation order between rounds.

The first 48 groups repeated the fixed, moderate and heavy mixes. Another 32 groups ran the equal-work pair and peak tests. Each group discarded 30 warm-up steps and measured 100 more at 50 Hz. Across all quotas, 63,693 of 64,000 scheduled updates ran. All 1,600 scheduled bulk RGB uploads succeeded. Each client observed changing replicated seeds in both series. The [chip timer](../../Assets/swire/e2/chip.csx#L485) covers input sampling, execution and host calls. Compilation, output publication, display refresh, rendering and network delivery fall outside that timer. The test used stationary players on a single machine. Public servers and remote client presentation remain unverified.

## What changed

The [validator](../../Assets/swire/e2/compiler.csx) still resolves types, overloads, variables, ports and events on the host. The [generator](../../Assets/swire/e2/breen.csx) emits a Breen function for each event and user function, with typed parameters, locals, calls and returns. Its operand list exists only while generating source. The chip executes one bound script. Player text and names never become Breen source. Numeric literals live in a host array. The generator caches up to 16 distinct numbers in local variables to limit the cost of capturing constants across functions.

The [runtime](../../Assets/swire/e2/runtime.csx) receives control for host operations, device access, faults and event completion. Breen precharges the same blocks as before, and the host sees the running cost before an API call. A failed operation or an explicit exit unwinds callers without replay. The 24-call, 384-local and 256-value limits still apply. The [scheduler](../../Assets/swire/e2/budget.csx) is unchanged. The separate operation and time budgets follow the approach in [Wiremod d2535e0](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/init.lua#L120). The language, numeric charges and time thresholds are S&Wire adaptations.

## Verification

The full editor suite passed 13,809 checks, including dispatch across 1,690 API signatures. The [Breen tests](../../Tests/breen.csx) use a test-only interpreter to compare results, partial writes, execution positions, diagnostic lines and costs across budget boundaries. The production addon contains no interpreter fallback. An independent comparison with the stack generator at `f989890` matched all 1,594 recorded states.

Large uploads can still stall the host. In individual editor probes, a 3,008-operation program with 1,500 additions bound in 66 ms and took 45 ms for initialization and first execution. A 64-method program with 2,082 operations bound in 313 ms. These observations are outside the warmed timing samples.

## Reproduce

1. Run `python3 Tools/E2Benchmark/mixed.py prepare` and open the printed directory's `s_wire.sbproj` in the s&box editor. Set `D` to that directory. The disposable copy adds two fields to observe scheduling.
2. Start a private hosted Play session in `swire_testing` and join three local instances. Wait for four active players.
3. Run `python3 Tools/E2Benchmark/mixed.py run "$D"`. After `E2MIX DONE 48`, run `python3 Tools/E2Benchmark/mixed.py direct "$D"`. Wait for `E2MIX DONE 32`. Check the three client logs for `E2MIX peer saw 5 seeds`.
4. Run `python3 Tools/E2Benchmark/summarize_mixed.py --direct /path/to/sbox/logs/sbox-dev.log --export /tmp/direct-samples.txt.gz`. Close the extra clients and stop Play. To check the [saved timings](direct-samples.txt.gz), run `python3 Tools/E2Benchmark/summarize_mixed.py --direct`.
