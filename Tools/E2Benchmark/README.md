# Expression 2 execution in s&box Play

The [production default](../../Docs/ServerLimits.md) is 16,384 weighted ops per step. The [weighted quota prototype](weighted/README.md) tests 2,048 through 65,536 ops in an isolated project, including fixed-buffer access, multiplayer stability and a full 256 × 256 image.

See [direct validated Breen](Direct.md) for the earlier direct compiler and multiplayer results. The [first multiplayer study](Multiplayer.md) and [production optimizer measurements](Production.md) used the earlier event selection strategy. The comparison below records the original prototype decision.

**Original recommendation before the weighted trial**

Keep the current generator available for unsupported code until there is broader coverage. Reverting the entire Breen change would discard independent buffer and screen work. Using the old dispatch loop alone did reduce median time for every tested program relative to the stack generator. The typed prototype cut the largest costs much further.

## Prototype time per active chip step

Times below are **median / p95 in microseconds**. Lower is better. The seven cases produced 5,544 measured steps over three rounds. The three implementations completed 63 test groups in total without a single-chip deferral. All three charged the same ops for each successful program.

| Workload | Ops | Old interpreter | Stack Breen | Typed prototype |
|---|---:|---:|---:|---:|
| Add two inputs | 5 | 74.6 / 89.2 | 85.7 / 105.2 | 73.4 / 86.6 |
| 100 arithmetic iterations | 1,911 | 1,560.0 / 1,848.5 | 1,989.0 / 2,280.0 | 182.6 / 235.3 |
| 80 sine and cosine pairs | 1,851 | 2,255.6 / 2,483.7 | 2,683.1 / 2,993.4 | 223.3 / 276.7 |
| 96 writes into a 256×256 buffer | 1,837 | 1,325.3 / 1,712.0 | 1,769.2 / 2,021.4 | 342.0 / 412.0 |
| 64 direct Digital Screen writes | 1,741 | 1,579.1 / 1,789.9 | 1,863.8 / 2,218.7 | 928.1 / 1,171.7 |
| 256×256 random RGB fill and upload | 475 | 790.2 / 1,003.0 | 815.3 / 910.0 | 806.0 / 900.3 |
| Rotate an EGP box | 19 | 186.1 / 218.4 | 211.5 / 259.5 | 202.9 / 254.7 |

In the prototype run, typed Breen was 10.9× faster than stack Breen on arithmetic, 12.0× on trig, 5.2× on buffer writes and 2.0× on individual Wirelink writes, using median times. The interpreter had the lowest median for the EGP update and bulk RGB, with overlapping timings on bulk RGB. Every implementation submitted 48 frames in 240 fixed steps per round, including warm-up. That is 10 accepted frames per simulated second. The bulk fixture skips the example's validity, dimension and mode checks because the harness supplies a valid 256×256 RGB screen.

## Four chips with one owner

Each cell shows how many of 1,152 scheduled chip steps actually ran. The same 2 ms owner threshold applied to each implementation.

| Arithmetic per chip | Old interpreter | Stack Breen | Typed prototype |
|---|---:|---:|---:|
| 100 iterations, 1,911 of 2,048 ops | 570 (49.5%) | 521 (45.2%) | 1,152 (100%) |
| 200 iterations, 3,811 of 4,096 ops | 288 (25%) | 288 (25%) | 1,152 (100%) |

With the heavier program, three of the four chips received zero steps in every measured round under both existing approaches. This is a scheduling problem worth fixing separately. A rotating start position could give deferred chips a chance to run. The typed results demonstrate headroom on bounded arithmetic. More expensive API calls and mixed-owner workloads need their own tests before increasing the default.

## Checks and limitations

Each implementation passed two detached-scene display checks. The checks compared three addresses in the chip buffer, screen memory, published frame and bitmap for both seeded RGB and a known raw frame. Each implementation also rejected an over-budget loop and a buffer write outside the valid range. The old interpreter reported 2,049 spent ops on the failing loop and both Breen versions reported 2,051. The latter charge a block before executing it. No failing step entered the timing samples.

The existing `CheckExpression2`, `CheckBreen` and `CheckGraphics` tests passed 5,934 checks in the isolated editor on the stack path. Those tests do not establish full language support in the typed prototype. The timings come from a complete seven-workload run after pilot testing. The initial pilot stopped at the screen fixture because its clone call needed the qualified type name. The final run used `Sandbox.GameObject.Clone` and completed without restarts.

## What ran

On 21 December 2026 the Linux s&box editor (26.12.18, .NET 11.0.1) ran a disposable copy of `swire_testing` in host Play at 50 Hz on a Ryzen 9 9950X3D. The timings come from the chip's existing stopwatch in [SW2Chip.Step](../../Assets/swire/e2/chip.csx#L475). It covers linked input sampling, events, and program execution. It excludes compilation, admission, output publication, display refresh, GPU work and network delivery. This run used one local host. It cannot establish performance on a public server or a remote client.

All three versions ran as addon scripts in the same project. [project.py](project.py) starts from S&Wire `0b5edca` and applies small changes to the disposable copy. The compiler frontend, values, chip, API costs, Wirelink permissions, screens and scheduler are shared.

* **Old** uses the dispatch loop from `fdc0af2` in `Assets/swire/e2/runtime.csx`, with the newer local buffer allocation opcode added. This isolates execution strategy while retaining the current APIs.
* **Stack** uses the original SW2Breen.Generate at `0b5edca`, which generates a switch over blocks of stack operations.
* **Typed** uses [a prototype](typed.txt) that reads the same validated instructions, emits float locals, direct arithmetic, counted loops and degree-based sine and cosine, and keeps the existing block and API charges. Indexed writes still pass through `SW2Data.Index`. Bulk calls and the EGP update use the existing native call path. The trig result includes the benefit of directly calling math functions. No measured workload silently falls back.

The prototype only accepts the [fixed benchmark programs](cases.txt). Its loop recognition, finite operands, cached fields and limited API argument handling assume these fixtures. It does not implement the full language, general non-finite value handling, debugging or all event interactions. Keep it out of player uploads.

The original Wiremod reference at `d2535e0ae77755695079c32d7b75c7dba528f3ce` separates [execution time and quota accounting](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/init.lua#L120), supports [Wirelink cell writes](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/core/wirelink.lua#L343), [packed RGB mode 2](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_digitalscreen/init.lua#L342) and [rotating an existing EGP object](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/core/egpfunctions.lua#L633). S&Wire's op units, fixed buffers and seeded publication are specific to this addon.

## Protocol

[Single chip](live.txt) runs each workload three times, rotating the order of the three implementations. Each ordinary run discards 24 active steps and measures 96. Each bulk run discards 8 uploads and measures 40. The bulk program uses an interval of 100 ms and fresh seeds. It checks each submission against its own generated pixels. Each workload checks its output or device state outside the timer. The EGP case sets the angle of a pre-existing box. The two screen cases wire the chip's Screen input to the Digital Screen's Memory output. The screens were placed outside the player's normal view. The isolated screen checks also sample the CPU bitmap.

[Four chips](load.txt) compiles each chip independently, gives them the same local owner, and leaves the existing 2 ms owner and 5 ms scene thresholds in place. Each of three rounds measures 96 fixed steps per chip after 24 warm-up steps. The second workload doubles the loop length and sets only those temporary machines to 4,096 ops. It measures what happens when programs use the extra quota. Changing the limit alone does not make the same program more expensive. The scheduler checks time between chips and can defer the same chip repeatedly.

## Reproduce

From the repository root with Python 3.12 or later, use `python3 Tools/E2Benchmark/summarize.py` to validate the saved [samples](samples.txt). The report shows medians, nearest-rank p95, counts at or over 2 ms and the individual round medians. Compilation and binding are recorded separately and can benefit from caching.

To repeat the pinned prototype comparison, run `python3 Tools/E2Benchmark/project.py prepare` and open the printed directory's `s_wire.sbproj` in s&box. Set `D` to that directory. Use only a private editor session. Each command below installs a test script into the disposable project's Assets folder. Wait for the indicated log marker before proceeding.

1. With Play stopped, run `python3 Tools/E2Benchmark/project.py check "$D"`. Expect `E2CHECK displays 6/6` and `E2CHECK faults 6/6`.
2. Start Play, wait for the player to join and run `python3 Tools/E2Benchmark/project.py live "$D"`. Wait for `E2LIVE DONE 63`.
3. With Play still running, run `python3 Tools/E2Benchmark/project.py load "$D"`. Wait for `E2LOAD DONE 18`, then stop Play.
4. Run `python3 Tools/E2Benchmark/summarize.py /path/to/sbox/logs/sbox-dev.log`. Use `--export /tmp/my-e2-run.txt` to save a new set of validated samples. The validator expects 50 Hz and all phases within the same editor log.
