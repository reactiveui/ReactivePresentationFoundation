# Optional viewport provider benchmark

This tool measures the actual optional `RustViewportProvider` and its matching native renderer through retained public scene/frame contracts. It uses a small 64×64 offscreen scene with two instances of one three-vertex mesh and an emissive red material. Each workload checks real image, cache, resource and native-counter invariants before reporting observations.

Seven [Linux .NET 10 functional smoke records](results/linux-net10-2026-10-14/receipt.json) passed on software Vulkan, with strict compilation reporting zero warnings and errors. They were collected under concurrent build load and establish correctness only. No performance baseline, improvement, displayed-image FPS, WPF parity or idle-host result is claimed.

## Build with actual binary inputs

Install a compatible .NET SDK and use a complete RPF runtime/adapter binary bundle plus its matching native library. The benchmark references those binaries directly; it does not rebuild the runtime or register the optional provider globally. See [native viewport setup and limits](../../docs/native-viewport.md) for the engine and platform requirements.

The bundle must contain `RPF.Viewport.Rust.dll`, `PresentationCore.dll` (or `RPF.PresentationCore.dll`), `RPF.WindowsBase.dll` (or `WindowsBase.dll`), `RPF.Core.dll`, `System.Xaml.dll` (or `RPF.System.Xaml.dll`), `ReactiveUI.Primitives.dll`, `ReactiveUI.Primitives.Core.dll` and `ReactiveUI.Disposables.dll`. An adapter project's output alone may omit dependencies; use a complete application/probe bundle. The native library must be compatible with that adapter.

From the repository directory, substitute your actual input paths:

```bash
viewport_assemblies=/absolute/path/to/complete/runtime-bundle
viewport_native=/absolute/path/to/librpf_viewport_native.so

dotnet build benchmarks/ViewportPerformanceProbe/ViewportPerformanceProbe.csproj -c Release \
  -p:ViewportAssemblyDirectory="$viewport_assemblies" \
  -p:ViewportNativeLibrary="$viewport_native" \
  -p:BaseIntermediateOutputPath="$PWD/artifacts/viewport-benchmark/single-obj/" \
  -o artifacts/viewport-benchmark/single

dotnet artifacts/viewport-benchmark/single/ViewportPerformanceProbe.dll Camera 16 250 local
```

Arguments are workload, iteration count, idle interval in milliseconds, and a label. A successful run prints one JSON object after frame checks and complete provider retirement. The default target is net10.0. Set `-p:ProbeTargetFramework=net8.0`, `net9.0`, `net10.0` or `net11.0` only with an available compatible SDK and input bundle; the published smoke evidence covers .NET 10 only.

On Windows supply `rpf_viewport_native.dll`; its copied output name is selected automatically. On macOS supply `librpf_viewport_native.dylib` and add `-p:ViewportNativeFileName=librpf_viewport_native.dylib`. The build/run commands use ordinary `dotnet`; equivalent PowerShell variables may be used for input paths. Windows/macOS execution is not established by the Linux records.

Before provider startup the tool loads the exact supplied native file beside the adapter and fails if it cannot load. Its extra module reference is released after provider retirement; it does not force-free retained images. Reports identify the adapter/native bytes by SHA256. The comparison runner also fingerprints the supplied bundles and verifies their reported hashes.

## Workloads

| Workload | Measured operation | Required observation |
| --- | --- | --- |
| `Idle` | Wait with the real provider actor active; no owner acquisition or dispatcher pumping during the interval | No new submissions or mesh transfers; one actual provider actor at both endpoints |
| `IdlePoll` | Acquire/dispose the unchanged provider frame | Same sequence/allocation identity; no new submissions or transfers |
| `NoopSnapshot` | Prepare the unchanged source | Exact cached snapshot object; no new submissions or transfers |
| `Camera` | Alternate camera position, prepare and complete every changed image | Exact prepared mesh reused; one real submission per completed image; no mesh transfers |
| `Transform` | Alternate one instance transform while both instances share the frozen mesh | Exact prepared mesh reused; one submission per completed image; no mesh transfers |
| `GeometryBuffers` | Replace the positions collection on the same shared mesh | Stable mesh ID, strictly increasing revision, positive actual mesh transfer bytes and one submission per completed image |
| `Lease` | Retain/dispose independent wrappers for the current native image | Same sequence/allocation identity; no new submissions or transfers |

All unchanged/camera/transform workloads use a frozen mesh. Geometry-buffer replacement uses one writable mesh and preserves its identity. Each acquired changed image must have a distinct native sequence and the expected opaque red center pixel. Completion means actual acquired, pixel-checked offscreen pixels; the provider exposes no completion-task API. The previous lease stays alive until its replacement exists, then is disposed. Source and visual ownership remain live for the measured interval.

Four changing frames or 64 unchanged operations are warmed before measurement. Idle performs initial native context/image startup only. The selected count is reported. Native completion uses a finite 15-second deadline, original-owner dispatcher pumping and a 1 ms sleep. Changed frames are completed serially, which measures mutation-to-readback latency rather than producer-overrun coalescing or maximum submission throughput. Picking, coalescing and displayed rendering remain separate correctness/benchmark workloads.

## Measurement boundaries

Startup, binary hashing/loading, initial frame acquisition, warmup, metadata/latency-buffer setup, result construction/serialization and final retirement are outside the wall/owner-allocation interval. The caller samples process CPU, approximate process managed allocation, exact current-thread allocation and then wall start. At completion it captures wall, owner allocation and approximate total allocation, refreshes the process and captures CPU, then verifies the same owner thread and one active provider actor. Timing/allocation values are grouped only after those samples; result construction does not add measured allocations.

The JSON includes wall milliseconds, process CPU across managed/native threads, exact owner managed allocation bytes, approximate process-wide managed allocation bytes, working-set/RSS endpoints, sampled OS thread counts, actual provider actor counts and bounded per-frame completion latencies. Validation, snapshot preparation, polling delegates, dispatcher pumps and real lease operations are measured. Successful output requires final actor drain to zero. There are no forced collections, added sampler threads, frame dumps, retained image histories or per-frame disk writes.

Process CPU includes sampling/refresh overhead and is not GPU time. Working-set/RSS endpoints are not an interval maximum; the process peak working set includes startup. Approximate managed allocation excludes native driver allocations. OS thread counts include runtime and driver workers; the provider actor count covers only the adapter's native client owner. A stable single owner is verified by managed thread identity, not by claiming the process has only one thread.

Native `resident_bytes` reports the payload budget. `submitted_frames` is a live image/texture/retirement ownership count, not throughput. `mesh_upload_bytes` counts cumulative transferred mesh data and `rendered_frames` counts cumulative real submissions. Device kind four is explicitly labeled CPU/software; another kind is labeled native-reported non-CPU. Matching backend and device kind alone does not establish identical hardware or driver configuration.

## Compare compatible RPF versions

Build the same benchmark source twice against complete compatible baseline/candidate RPF binary bundles, with matching native libraries and separate output/intermediate directories:

```bash
viewport_baseline_assemblies=/absolute/path/to/baseline/runtime-bundle
viewport_candidate_assemblies=/absolute/path/to/candidate/runtime-bundle
viewport_baseline_native=/absolute/path/to/baseline/librpf_viewport_native.so
viewport_candidate_native=/absolute/path/to/candidate/librpf_viewport_native.so

dotnet build benchmarks/ViewportPerformanceProbe/ViewportPerformanceProbe.csproj -c Release \
  -p:ViewportAssemblyDirectory="$viewport_baseline_assemblies" \
  -p:ViewportNativeLibrary="$viewport_baseline_native" \
  -p:BaseIntermediateOutputPath="$PWD/artifacts/viewport-benchmark/baseline-obj/" \
  -o artifacts/viewport-benchmark/baseline
dotnet build benchmarks/ViewportPerformanceProbe/ViewportPerformanceProbe.csproj -c Release \
  -p:ViewportAssemblyDirectory="$viewport_candidate_assemblies" \
  -p:ViewportNativeLibrary="$viewport_candidate_native" \
  -p:BaseIntermediateOutputPath="$PWD/artifacts/viewport-benchmark/candidate-obj/" \
  -o artifacts/viewport-benchmark/candidate

dotnet artifacts/viewport-benchmark/candidate/ViewportPerformanceProbe.dll --compare \
  --dotnet dotnet \
  --baseline-probe artifacts/viewport-benchmark/baseline/ViewportPerformanceProbe.dll \
  --candidate-probe artifacts/viewport-benchmark/candidate/ViewportPerformanceProbe.dll \
  --output artifacts/viewport-benchmark/comparison.json \
  --repetitions 3
```

The built-DLL invocation above starts the C# `--compare` path; no Python runtime is required. For a project-based invocation, supply the same explicit candidate runtime inputs:

```bash
dotnet run --project benchmarks/ViewportPerformanceProbe/ViewportPerformanceProbe.csproj -c Release \
  -p:ViewportAssemblyDirectory="$viewport_candidate_assemblies" \
  -p:ViewportNativeLibrary="$viewport_candidate_native" \
  -p:BaseIntermediateOutputPath="$PWD/artifacts/viewport-benchmark/comparison-host-obj/" \
  -- --compare --dotnet dotnet \
  --baseline-probe artifacts/viewport-benchmark/baseline/ViewportPerformanceProbe.dll \
  --candidate-probe artifacts/viewport-benchmark/candidate/ViewportPerformanceProbe.dll \
  --output artifacts/viewport-benchmark/comparison-from-project.json --repetitions 3
```

Complete compilation before collecting comparisons intended for performance interpretation. Prefer the built-DLL command with no concurrent builds; the project command is a convenient first invocation and does not make its results an idle-host baseline. The C# runner passed strict .NET 10 compilation and a real 42-process identical-input control on Linux software Vulkan. All 16 negative requests across ten scenario groups also rejected their targeted failures; the [comparison receipt](results/linux-net10-2026-10-14-csharp-comparison/receipt.json) preserves exact source, binary and execution evidence. Earlier frozen records retain their original execution provenance.

Use the platform-specific native filename/property described above for both builds. The baseline is an older compatible RPF bundle, not a WPF implementation. To check harness overhead, compare identical production binaries in separate bundles; their hashes make that control visible. The published records below are single-version direct runs, not output from a baseline/candidate comparison.

The runner starts a fresh process for each workload/version/repetition, alternates version order across repetitions, records raw observations and reports medians. Defaults are three repetitions (42 fresh processes), 32 completed changed frames, 4096 unchanged operations and 250 ms idle. There are 14 processes per repetition. The original --frame-iterations, --fast-iterations and --idle-milliseconds flags remain supported; --frames, --fast and --idle are aliases. Duplicate or unknown flags are rejected. Bounds are ten repetitions, 128 changed frames, 100000 unchanged operations, a 2000 ms idle interval and a finite 40-second process deadline, configurable up to 180 seconds. Direct invocation accepts up to 100000 iterations with the same per-completion deadline; use the runner's smaller changing-frame bounds for routine measurements.

The output is a complete JSON file written only after all checks pass, with scalar metrics, completion arrays, hashes and clipped native stderr. Existing output is never overwritten. Each child uses an explicit ProcessStartInfo.ArgumentList and a deadline covering process exit and redirected pipe completion. Stdout retains at most 65536 characters and clipping rejects that record; stderr drains while retaining its last 4096 characters and records the total and clipping flag. A still-running child tree is killed on timeout and cleanup waits are bounded. All supplied DLL/native/executable files and probe runtime descriptors are SHA-guarded before/after child execution; hashes are never silently refreshed. Records must match actual labels, parameters, reported runtime/backend/device/software classification, native render/upload counters, latency/revision shape and the successful-exit retirement assertion. submitted_frames remains a live ownership count, not a throughput measure. Acquisition, counter, identity, result-shape or retirement failure aborts the comparison. Run sequentially on an otherwise idle fixed host, preserve backend/driver/runtime configuration and repeat before interpreting a difference. These commands do not establish displayed FPS, WPF parity or performance across platforms.

## C# comparison evidence

The [C# comparison receipt](results/linux-net10-2026-10-14-csharp-comparison/README.md) records strict .NET 10 compilation with zero warnings/errors, two actual 42-process runs and [16 negative validation requests](results/linux-net10-2026-10-14-csharp-comparison/negative/README.md) across ten groups. Each run covers seven workloads, both requested labels and three independent repeats, with complete checked images/counters where required and successful final actor drain. Both ran sequentially without concurrent compilation or another measurement, on Debian 13/.NET 10.0.12 using Vulkan and native-reported CPU/software device kind four. This is Linux software-renderer evidence.

The [identical-input control](results/linux-net10-2026-10-14-csharp-comparison/identical-binary-control.json) uses the same complete baseline bundle for both labels and establishes runner consistency. The [cached-session candidate comparison](results/linux-net10-2026-10-14-csharp-comparison/cached-session-comparison.json) preserves the actual baseline/candidate artifact hashes: 25 complete-bundle files, with 24 byte-identical and only RPF.Viewport.Rust.dll changed. The comparison host and measured child probe are distinct binaries. The retained native binary belongs to the earlier wgpu 27/pollster 0.4 Release source; these observations do not measure the later wgpu 30/pollster 1 compatibility source. For all three repeats, IdlePoll owner allocation is 393216 bytes for 4096 operations in the baseline and 131072 bytes in the candidate: 96 and 32 bytes per operation. Lease remains 32 bytes per operation on both; Idle and NoopSnapshot remain zero. These are measured candidate-artifact allocation observations. The provider change was [published and validated separately](../../docs/validation/viewport-cached-session/README.md); this runner publication does not rebuild that provider or reinterpret its binary provenance. Changing workloads have variable polling counts, so their raw allocation totals do not establish a fixed per-operation saving.

The raw files retain wall/CPU/RSS and completion values for review. Three repeats and matching backend/device labels do not establish statistical ranking or general wall-time improvement; driver, other platform/hardware and WPF comparisons remain separate work. The earlier seven functional smoke records below and historical prior-helper control are preserved unchanged. The removed helper's exact source survives only as [non-executable historical text](results/linux-net10-2026-10-14/compare_probe.py.txt), matching the original source hash in the old receipt.

## Published functional smoke evidence

The [receipt](results/linux-net10-2026-10-14/receipt.json) preserves exact source/output fingerprints, the [strict build footer](results/linux-net10-2026-10-14/build-footer.txt) and seven unchanged raw JSON outputs. The .NET 10.0.12 Linux run used Vulkan with native-reported CPU/software device kind four, 64×64 images, 16 iterations per workload and a 250 ms idle parameter. Concurrent builds were active. Timing, allocation and memory numbers remain in the raw files for traceability; they are not an idle-host performance baseline or evidence of improvement.

| Frozen record | Completed changed images | Native submission delta | Mesh transfer bytes | Mesh revisions |
| --- | ---: | ---: | ---: | --- |
| [Idle](results/linux-net10-2026-10-14/Idle.json) | 0 | 0 | 0 | 1 → 1 |
| [IdlePoll](results/linux-net10-2026-10-14/IdlePoll.json) | 0 | 0 | 0 | 1 → 1 |
| [NoopSnapshot](results/linux-net10-2026-10-14/NoopSnapshot.json) | 0 | 0 | 0 | 1 → 1 |
| [Camera](results/linux-net10-2026-10-14/Camera.json) | 16 | 16 | 0 | 1 → 1 |
| [Transform](results/linux-net10-2026-10-14/Transform.json) | 16 | 16 | 0 | 1 → 1 |
| [GeometryBuffers](results/linux-net10-2026-10-14/GeometryBuffers.json) | 16 | 16 | 1728 | 5 → 21 |
| [Lease](results/linux-net10-2026-10-14/Lease.json) | 0 | 0 | 0 | 1 → 1 |

Each record reports one actual provider actor at both measured endpoints and verifies final retirement before successful output. The loaded adapter SHA256 is `10E782244300CE072A89D5C247E2043678B1EF93DF9D4B04649BE4DD55C04C68`; native SHA256 is `563FF5D43A61C857219727A5509E308F6306DF91927E7FB52CB2F0BACBE8A02D`. Hardware rendering, Windows/macOS execution, SDK auto-registration, RID distribution and ordinary displayed-image benchmarking are outside this receipt.
