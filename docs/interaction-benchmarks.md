# Portable desktop interaction benchmark evidence

Published 14 October 2026. The preserved CSV files were captured on **13 October 2026 UTC**: the timer comparison at 23:19 and the font-key comparison at 23:59, according to their file modification times. These are local RPF development comparisons on Debian GNU/Linux 13 x64 with .NET 10.0.12. They establish managed allocation reductions for the measured operations. **They do not establish a speed improvement or Microsoft WPF performance parity.**

The [complete CSV](benchmarks/desktop-interactions-2026-10-14.csv) preserves all 72 workload/run rows, including calibrated operation counts, sample minima/maxima, allocation medians, GC counts, run order, source artifact names, and loaded module identities. The [closure metadata](benchmarks/desktop-interactions-2026-10-14.metadata.json) preserves source CSV hashes, recorded closure hashes, runtime-file comparison scope, and UTC timestamps. Numeric fields retain the original reports' two-decimal precision; individual samples were not emitted by the runner.

## Method and measured operations

Both comparisons ran the same `RPF.Interaction.Benchmarks.dll` in separate processes in **A1/B1/B2/A2** order. Each process passed correctness preflight, calibrated each workload toward 20 ms per batch with a 65,536-operation cap, warmed three batches, and measured seven batches. The reported allocation metric is `GC.GetAllocatedBytesForCurrentThread`, divided by composite operation count. Times and allocations are sorted separately to obtain their medians and ranges. GC counts cover the seven measured batches, rather than one operation.

Setup, preflight, calibration, warmup, and postflight validation are outside measured batches. Controls, event subscriptions, and content visuals are retained between operations. A fake monotonic clock advances an actual UI `Dispatcher` and `DispatcherTimer`; it removes wall-clock waiting without replacing their scheduling or callback paths. Reflection installs that dispatcher once during setup. Actual production Skia font measurement is included where layout or drawing requests it.

| Control / CSV workload | One reported operation | Timer comparison operations/sample, across runs | Font-key comparison operations/sample, across runs |
| --- | --- | ---: | ---: |
| DispatcherTimer / `due_tick_pump` | Advance one due interval and pump one real callback. | 32,768 | 32,768 |
| RepeatButton / `press_two_repeats_release` | Press, deliver two timer repeats, release: three clicks. | 4,096 | 4,096 |
| RepeatButton / `gesture_retained_layout` | The same gesture, followed by retained control layout. | 2,048–8,192 | 2,048–8,192 |
| GridSplitter / `forward_reverse_drag_layout` | Two committed opposing drags and two layouts, restoring actual column widths. | 256 | 256–512 |
| GridSplitter / `retained_grid_layout` | Repeat valid layout of the unchanged retained grid. | 65,536 | 65,536 |
| PasswordBox / `eight_text_packets_clear` | Eight real synthetic text-event packets, then Clear: nine change notifications. | 2,048–4,096 | 4,096 |
| PasswordBox / `typing_masked_layout_clear_layout` | Eight packets, mask layout, Clear, empty layout. | 1,024–2,048 | 2,048 |
| PasswordBox / `masked_retained_layout` | Repeat valid layout of the unchanged masked input. | 65,536 | 65,536 |
| PasswordBox / `masked_drawing_commands` | Collect production drawing commands and perform caret-prefix font measurement. | 4,096–8,192 | 4,096–8,192 |

Password input uses fixed known synthetic characters. The benchmark does not read the plaintext `Password` getter; correctness validation checks secure lengths and masked drawing commands. The drawing workload collects commands without rasterizing them.

## Timer callback comparison

A uses a callback closure allocated for each due timer tick. B reuses the timer's cached callback. Recursive hashing of the frozen runtime closures found exactly one differing file, **`RPF.WindowsBase.dll`**; runner, presentation assemblies, Skia backend, native libraries, and runtime configuration were identical. Local closures are `artifacts/interaction-bench-a` and `artifacts/interaction-bench-b`.

| Median managed bytes per composite operation | A1 | B1 | B2 | A2 |
| --- | ---: | ---: | ---: | ---: |
| Timer due tick | 256.00 | 192.00 | 192.00 | 256.00 |
| Repeat gesture | 776.00 | 648.00 | 648.00 | 776.00 |
| Repeat gesture + layout | 776.00 | 648.00 | 648.00 | 776.00 |
| Splitter drag pair + layouts | 7,184.00 | 7,184.00 | 7,184.00 | 7,184.00 |
| Valid retained grid layout | 0.00 | 0.00 | 0.00 | 0.00 |
| Password typing + Clear | 1,288.00 | 1,288.00 | 1,288.00 | 1,288.00 |
| Password typing + layouts + Clear | 2,512.00 | 2,608.00 | 2,608.00 | 2,608.00 |
| Valid retained masked layout | 0.00 | 0.00 | 0.00 | 0.00 |
| Masked drawing commands | 1,136.00 | 1,136.00 | 1,184.00 | 1,136.00 |

The timer reduction is **64 bytes per tick**, and each two-tick repeat gesture saves **128 bytes**. Those workloads' allocation minima and maxima equal their medians in all four runs. Dispatcher operation and routed-event allocations remain included.

The password layout and drawing variation does not follow the A/B swap: A2 layout matches B, while only B2 drawing has the higher median. A1 layout ranges from 2,512.00 to 2,592.95 bytes; B2 drawing ranges from 1,136.00 to 1,184.00. These differences cannot be attributed to the timer callback change. The unchanged splitter result is **7,184 bytes per pair of gestures and layouts**, equivalent to 3,592 bytes per gesture/layout on average, rather than 7,184 bytes per single drag.

## Font lookup key comparison

A formats a temporary string for each requested font lookup. B uses a value-type key with the same case-insensitive family/style identity and effective weight/stretch, preserving requested-first lookup, fallback grouping, and shared-face lifetime. Exactly one frozen runtime file differs, **`RPF.Wpf.Skia.dll`**. Both variants use the optimized timer binary from the preceding comparison. Local closures are `artifacts/font-key-bench-a` and `artifacts/font-key-bench-b`.

| Median managed bytes per composite operation | A1 | B1 | B2 | A2 |
| --- | ---: | ---: | ---: | ---: |
| Timer due tick | 192.00 | 192.00 | 192.00 | 192.00 |
| Repeat gesture | 648.00 | 648.00 | 648.00 | 648.00 |
| Repeat gesture + layout | 648.00 | 648.00 | 648.00 | 648.00 |
| Splitter drag pair + layouts | 7,184.00 | 6,672.00 | 6,672.00 | 7,184.00 |
| Valid retained grid layout | 0.00 | 0.00 | 0.00 | 0.00 |
| Password typing + Clear | 1,288.00 | 1,288.00 | 1,288.00 | 1,288.00 |
| Password typing + layouts + Clear | 2,513.38 | 2,384.00 | 2,384.00 | 2,512.00 |
| Valid retained masked layout | 0.00 | 0.00 | 0.00 | 0.00 |
| Masked drawing commands | 1,136.00 | 1,072.00 | 1,072.00 | 1,136.00 |

Masked drawing saves **64 bytes at the reported median**. The splitter pair saves **512 bytes**, with constant minima/maxima in every run. This is consistent with eliminating eight requested font-key strings while remeasuring its retained TextBlocks across two layouts; resize snapshots, input events, property updates, and remaining text/layout allocations still contribute to the result.

Password typing with two layouts reaches a 2,512.00-byte baseline minimum and a 2,384.00-byte optimized minimum, consistent with eliminating two 64-byte lookup strings. Its baseline run medians are **2,513.38 and 2,512.00**, whose mean is **2,512.69**. Comparing that mean with the optimized run medians gives **128.69 bytes**, not an exact 128-byte reduction across every reported run. Baseline sample ranges are 2,512.00–2,608.00 in A1 and 2,512.00–2,540.83 in A2. Small optimized sample variation also remains: B2 layout reaches 2,384.05 bytes and B1 drawing reaches 1,072.03 bytes. The raw CSV retains these values.

Separately, the .NET 10 Skia test gate passed **127 tests, zero failures or skips**, including warmed actual font-cache lookup tests asserting zero current-thread managed allocation for requested/fallback hits, concurrent shared-face reuse, and bounded retention. These correctness checks do not measure native allocation or replace the interaction workload measurements.

## Binary provenance and limits

The measured PresentationFramework module is `d9a42341-bcc8-4ca1-8cd9-47c99401699b` throughout. Timer A/B WindowsBase modules are `939da135-5868-44b1-8c33-c61031785736` and `9bd27c56-1e3f-4e38-9d86-30d5c0b1efe7`. Font-key A/B Skia modules are `4f538c29-8d02-468d-8c1d-5a57dd87f110` and `03c6ddeb-8665-4d77-9b1d-cc4c9f1ff20c`. Full SHA-256 identities are in the metadata JSON. These closures were frozen from development binaries before subsequent commits; they identify the measured method and binary payload, not final published package file versions or a release build of the eventual commit.

Timing varies enough to preclude a speed claim. Timer-comparison due-tick run medians span 716.66–1,014.59 ns, while allocation separates A/B exactly. In the font-key comparison, unchanged valid grid-layout run medians span 31.66–184.64 ns with zero allocation in every run. Fast retained cases reach the operation cap well before a 20 ms batch. The runner does not pin CPUs, subtract loop/delegate overhead, or isolate tiered compilation, GC, scheduling, power state, and machine load. Reported ranges are descriptive observations, not confidence intervals.

Measurements exclude **native allocations, other-thread managed allocations, native input packets, native window hosting, and raster rendering**. They do not establish retained-memory usage, accessibility behavior, full application throughput, or Microsoft WPF API/performance parity. Reproduction should use the [interaction runner instructions](../benchmarks/RPF.Interaction.Benchmarks/README.md), preserve complete baseline/changed closures before rebuilding, verify their differences, and keep runtime, workload source, fonts, and process order fixed.
