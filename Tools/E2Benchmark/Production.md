# Optimized Breen in host Play

This is the historical event optimizer. See [direct compilation](Direct.md) for the current implementation.

On 21 December 2026 the Linux s&box editor 26.12.18 ran all seven [programs](cases.txt) in three rotating rounds on the same local host. The optimizer is in S&Wire commit `bd5da16`. The timing covers one active chip step, including input sampling and host calls. Compilation, output publication, texture refresh, rendering and network delivery are outside the timer. Results describe this machine and scene.

## Active chip time

Times in the table are median / p95 in microseconds. The last column compares medians against stack Breen.

| Workload | Ops | Old interpreter | Stack Breen | Optimized Breen | Speedup |
|---|---:|---:|---:|---:|---:|
| Add two inputs | 5 | 70.0 / 97.0 | 81.7 / 112.3 | 64.8 / 89.0 | 1.26× |
| 100 arithmetic iterations | 1,911 | 1,532.2 / 1,860.2 | 1,929.4 / 2,334.3 | 183.2 / 222.9 | 10.53× |
| 80 sine and cosine pairs | 1,851 | 2,134.3 / 2,298.5 | 2,545.9 / 2,916.2 | 254.4 / 297.6 | 10.01× |
| 96 writes into a 256 × 256 buffer | 1,837 | 1,551.8 / 1,671.2 | 1,712.5 / 2,154.2 | 385.7 / 527.2 | 4.44× |
| 64 Digital Screen cell writes | 1,741 | 1,634.8 / 1,822.9 | 1,889.2 / 2,192.7 | 1,092.2 / 1,246.8 | 1.73× |
| 256 × 256 RGB fill and upload | 475 | 946.4 / 1,033.6 | 977.3 / 1,088.7 | 963.2 / 1,095.2 | 1.01× |
| Rotate an EGP box | 19 | 168.1 / 237.8 | 190.0 / 263.1 | 184.4 / 253.1 | 1.03× |

The 256 × 256 test submits seeded RGB data in bulk every 100 ms. All three paths accepted 48 frames in 240 fixed steps per round, including warm-up. Faster scalar loops help programs that compute or write pixels individually. Frame submission, the device bandwidth limit and its host work are unchanged.

In a separate Play run without benchmark hooks, a chip uploaded the built-in **RGB noise** and **Pixel sweep** examples in sequence. Both used the optimized path for both handlers. The full examples spent 521 and 79 ops per active update respectively, including screen checks. Each delivered 30 updates over the 150 fixed steps following its first accepted update. The observer saw the first RGB frame on step six, after five active chip steps. Counting from creation included one step before chip execution and gave 29 frames in the first 150 observed steps. The test read screen memory at three RGB addresses and the moving pixel on each sweep. It did not measure remote display latency.

## Four chips with one owner

Each row covers 1,152 scheduled chip steps over three rounds. The second row doubles the iterations and uses a temporary 4,096-op budget on the four test chips. Both rows keep the 2 ms owner and 5 ms scene thresholds.

| Arithmetic per chip | Old interpreter | Stack Breen | Optimized Breen |
|---|---:|---:|---:|
| 1,911 of 2,048 ops | 573 | 547 | 1,152 |
| 3,811 of 4,096 ops | 288 | 288 | 1,152 |

The addon keeps 2,048 ops per chip per fixed step. These CPU loops do not establish a safe higher limit for mixed server workloads with expensive host calls.

## Upload cost

The compiler selects whole events in declaration order up to 256 static instructions in total. An event that would exceed the remaining space uses stack Breen. This bounds the number of generated locals and expressions during synchronous binding. Loop iterations still count against the runtime quota.

In an editor stress check, `float x; void OnTick(){x=1+1+…;}` with 1,500 additions produced 3,003 instructions. Compiling and binding took 589 ms with unrestricted specialization, 233 ms with stack Breen and 220 ms after adding the selection limit. These were individual observations. Large uploads can still cause a hitch. The 255-instruction variant used optimized Breen and the 257-instruction variant used stack Breen. The final generator produced identical script text to the timed optimizer for every benchmark and fault program.

## Verification and reproduction

`SW2Numeric` at `bd5da16` generated typed Breen for eligible events. The regression tests at that revision compared the stack and optimized paths across quota boundaries, including partial field and buffer writes, error lines and operation totals. The [Wiremod references and measurement protocol](README.md#what-ran) also apply to this run. The S&Wire quota and scheduling thresholds remain local adaptations.

Use `python3 Tools/E2Benchmark/summarize.py Tools/E2Benchmark/production.txt` to validate the saved [samples](production.txt). To repeat the run, use `python3 Tools/E2Benchmark/project.py prepare --production` and follow the [editor steps](README.md#reproduce). The harness exports `f989890`, the last revision with that optimizer, into a disposable project. Mode 0 forces stack Breen, mode 1 runs the old dispatch loop with current APIs, and mode 2 requires all measured events to bind through the production optimizer. Only the disposable project contains the selector and tick counter.
