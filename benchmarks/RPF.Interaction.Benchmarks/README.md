# Portable input microbenchmarks

This runner measures real managed input, layout, and scheduling with production Skia font measurement. Run `--preflight` to verify callback counts, released input state, restored neighboring grid tracks, cleared mutable input, and masked drawing commands before measuring.

```sh
dotnet build benchmarks/RPF.Interaction.Benchmarks/RPF.Interaction.Benchmarks.csproj -c Release --disable-build-servers
dotnet run --project benchmarks/RPF.Interaction.Benchmarks/RPF.Interaction.Benchmarks.csproj -c Release --no-build -- --preflight
dotnet run --project benchmarks/RPF.Interaction.Benchmarks/RPF.Interaction.Benchmarks.csproj -c Release --no-build
```

Each CSV operation is one of the following:

| Primitive | Operation |
| --- | --- |
| DispatcherTimer | Advance one virtual interval and pump its actual owning dispatcher, delivering one typed callback. |
| RepeatButton | Press, advance to two dispatcher timer repeats, and release; optionally complete retained layout. |
| GridSplitter | Commit opposing pointer drags across two equal star columns, lay out each result, and restore the original actual widths; also measure valid retained grid layout independently. |
| PasswordBox | Route eight synthetic single-character text events and clear; optionally lay out the mask before clear and the empty control afterward. Additional cases measure valid retained masked layout and production masked drawing commands. |

All input controls and content visuals are retained between operations. The runner installs one `Dispatcher(TimeProvider)` as the current UI dispatcher before constructing controls. Reflection and input reset run only during setup and between workloads. Virtual time removes real timer waiting; measured ticks still allocate and execute actual dispatcher operations. Typed text-event allocation, mutable input handling, routed events, grid resize transactions, and requested layout/font work remain included. No plaintext getter is used; the only supplied characters are fixed known synthetic benchmark input, and output reports only labels, counts, and measurements.

The runner calibrates toward 20 milliseconds per batch, capped at 65,536 operations, warms three batches, and records seven samples. It reports median/minimum/maximum elapsed nanoseconds and current-thread managed bytes per composite operation, together with GC counts. Setup, preflight, calibration, and warmup allocations are excluded. Every operation result is consumed; postflight checks run outside sampling. Runtime, architecture, clock frequency, and loaded assembly module identities are reported.

For before/after comparisons, preserve the baseline assembly closure before rebuilding libraries. Compile this same runner against that closure, preserve its output, and compare separate-process runs against the changed closure in alternating order. This benchmark does not require a public API change to compare the timer implementation. Keep runtime, fonts, machine load, and runner source unchanged. Fast retained-layout batches may hit the operation cap before reaching the target duration.

Measurements exclude native input packets, native window hosting, raster rendering, other-thread allocations, and native allocations. Mask drawing measures production drawing-command collection and font measurement, without rasterization. The runner does not subtract loop/delegate overhead or isolate GC, tiered compilation, CPU scheduling, or machine noise; small timing differences need repeated comparisons. These are local RPF regression measurements and make no Microsoft WPF performance claim.
