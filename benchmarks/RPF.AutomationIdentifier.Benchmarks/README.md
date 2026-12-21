# Automation identifier lookup

On Windows x64 at 36cfe573, the first concurrent identifier lookups failed in 29 Presentation tests. Fedora 45 x64 independently failed two control lookups. The previous flag marked registration complete before any of the class constructors ran. The runtime now serializes initialization before the first table read. The initializer enters no registry lock until it calls the existing registering constructors. Each lookup takes one table lock. The public API and unknown-id result are unchanged.

## Release measurements

BenchmarkDotNet ran in process with six warmup and sixteen measurement iterations per case, one launch, workstation GC, on the same Windows x64 machine. The baseline is 36cfe573 with only the benchmark added. Registered sums five public lookups (control, event, pattern, property and text attribute). Unregistered looks up control ID zero. Warmup amortizes startup, so these measurements do not time contention on the first call.

| Runtime | Lookup | Baseline mean ± error, ns | Changed mean ± error, ns |
|---|---|---:|---:|
| net10.0 | Registered | 83.07 ± 6.320 | 80.32 ± 2.510 |
| net10.0 | Unregistered | 19.34 ± 1.307 | 14.71 ± 0.601 |
| net11.0 | Registered | 96.62 ± 12.395 | 96.78 ± 17.506 |
| net11.0 | Unregistered | 17.90 ± 1.425 | 15.33 ± 0.885 |

The registered intervals overlap on both runtimes. The unknown-id path no longer exchanges the shared flag, and measured lower means in this run. Concurrent builds and test workloads introduced substantial variation. No general performance improvement is claimed. The reason to keep the change is correctness.

## Separate EventPipe profiles

The `--trace` mode performs 20 million registered batches and 20 million misses. The sampled thread time profile counted stacks containing System.Windows.Automation frames. These are sample counts, including inlined code where visible. They are not a wall-clock timing comparison.

| Runtime | Build | All samples | Inclusive | Self |
|---|---|---:|---:|---:|
| net10.0 | baseline | 1,211 | 1,054 | 3 |
| net10.0 | changed | 1,128 | 890 | 6 |
| net11.0 | baseline | 1,194 | 901 | 418 |
| net11.0 | changed | 1,140 | 805 | 348 |

GC verbose traces on net11.0 attributed one 104,176-byte sampling interval to an Int32 array in ControlTypeRegistry.Register during the first Registered call in each build. This is the sampling interval, not the object's size. The dictionary allocates buckets while populating the built-in control table. Replacing the existing registration storage or hard-coding its capacity would be a separate startup change. The net10.0 traces had no allocation ticks with an automation frame. Other samples included tracing metadata and runtime reflection setup. No recurring allocation was identified inside steady lookups. Sampling cannot establish zero allocations.

## Run locally

Build each target with `dotnet build -c Release -f net10.0` or `-f net11.0`. From the corresponding output directory run `dotnet RPF.AutomationIdentifier.Benchmarks.dll --filter '*' --inProcess --warmupCount 6 --iterationCount 16 --launchCount 1`. For separate traces use `dotnet-trace collect --profile dotnet-sampled-thread-time -- dotnet RPF.AutomationIdentifier.Benchmarks.dll --trace` and repeat with `--profile gc-verbose`. Keep the traces outside the checkout.
