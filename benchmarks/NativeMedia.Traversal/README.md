# Native media traversal microbenchmark

The historical independently authored Python probe measured one real video-only native traversal per fresh process. The [C# replacement](../../tools/NativeMediaProbe/README.md) retains the native protocol and JSON field definitions. Its [strict/functional validation](../../docs/validation/native-media-csharp/README.md) passed actual Linux checks including eighteen fresh-process cases; it does not inherit the historical timing/memory results below. The checked-in results contain 18 configurations from the replay-epoch production `rpf-media` source at `4d89a08416772560ccb0f3b5945d32236eb12c90`, measured on Linux on 2026-10-14. They use the exact binary SHA-256 `000410dc318337555981d2a46af892eb18948e57048e577d3d21194b44fdb992`. Binaries and generated video fixtures are not included. These rows precede the minimum-budget acceptance correction in `decode.rs` and retain their earlier source/binary attribution; performance of that revised source has not been measured.

## Reproduce the workload

Follow [native media prerequisites](../../docs/native-media.md) for Rust, FFmpeg development libraries, libclang and Linux ALSA libraries. The C# tool uses independent direct bindings to the owned C header; no Python is needed by the reproduction path. The Linux command below builds the production engine without optional features, generates six three-second, 30 fps, video-only `testsrc2` fixtures, and launches every configuration as a separate process. The code path below is the C# replacement; use the historical input hashes below when selecting native/fixture revisions, and keep its new output separately. FFV1 uses the generator's lossless settings; H.264 uses libx264, the fast preset, CRF 20 and yuv420p. Fixture encoder thread settings are separate from the 1/2/4 playback decoder thread settings.

From the repository root:

```bash
cargo build --manifest-path native/rpf-media/Cargo.toml --locked --release
benchmark_fixtures="$PWD/artifacts/media-traversal-fixtures"
benchmark_results="$PWD/artifacts/media-traversal-results"
dotnet run --project tools/NativeMediaProbe -c Release -- fixtures "$benchmark_fixtures" --kind perf
dotnet run --project tools/NativeMediaProbe -c Release -- traversal-matrix \
  "$PWD/native/rpf-media/target/release/librpf_media.so" "$benchmark_fixtures" \
  --output-directory "$benchmark_results" --repeats 1 --sample-milliseconds 5
```

Finish builds and fixture generation before measurement. Keep other CPU workloads idle, record host limits, and use fresh processes for each repeat. The stored run has one repeat per configuration. Multiple independent repeats, with configuration order varied, are required before drawing statistical rankings or changing decoder policy. The shown library filename is Linux-specific; Windows/macOS execution remains unmeasured. Ordinary FFmpeg build/version differences can change generated fixture bytes, so compare the six fixture hashes in [provenance.json](results/provenance.json) when reproducing the recorded inputs.

## What the probe measures

The probe creates one player with a 160 MiB retained-video budget, a three-frame queue and a 250 ms audio budget; these fixtures contain no audio. It opens paused, waits for metadata and an initial frame, releases that initial lease, and then submits Play at unit rate. Traversal wall time runs from Play submission to the Ended event. Historical process CPU covers that traversal and includes Python polling, the sampler and native decoder work; the C# tool reports its own managed CLI/CLR/sampler overhead and native work, not a direct Python/C# speed comparison; open/preroll and retirement are excluded from traversal CPU. No seeks, stops, profiling or test delay occur during playback.

The historical 5 ms sampler added one Python thread and sampled whole-process RSS and thread counts from before open through release/retirement polling. RSS peaks therefore include open/preroll, decoder reference surfaces, conversion buffers, native allocator retention and probe overhead. They are sampled observations, not exact peaks or counts of engine-owned live allocations. The `native_rgba_bytes_at_end` counter covers retained RGBA only. Fresh processes avoid allocator carryover from other fixture configurations. All 18 recorded processes returned to one thread after release and sampler shutdown; this observation does not establish a universal lifetime or memory bound. `release_call_seconds` measures the signal-returning release call, not a synchronous worker join.

Frame acquisition is polled approximately every 2 ms. `sampled_distinct_frames` counts unique frame sequence numbers acquired at the native ABI, and `native_dropped_frames` is the engine's final drop counter. Neither is display FPS or an independent count of all decoder outputs. Late-preview counts identify acquired late previews. Frame-age lower/upper estimates model the video-only native monotonic clock anchor between Play submission and the first observed accepted Playing state. The probe also records position-minus-PTS using a subsequent published state snapshot. These sampled native clock bounds exclude managed dispatch, upload, rendering and display latency; they are not end-to-end latency bounds. Quantiles describe the acquired samples in one run, with no repeat-based confidence intervals.

## Recorded results

The host was Debian 13, Linux 6.18.44 x86_64, with Rust 1.99.0 and system FFmpeg 7.1.5 built with GPL enabled. The crate declares Rust 1.85; these measurements do not validate that minimum toolchain. The production build used locked dependencies and no optional features. The run's CPU quota was `400000 100000`, equivalent to four CPUs, within allowed cpuset `0-4`; five allowed logical CPU indices do not increase the four-CPU quota. No active managed or native builds were present during measurement. Profiling and test-delay variables were removed from child environments. [metadata.json](results/metadata.json) preserves the fresh run record; [provenance.json](results/provenance.json) adds confirmed environment context plus exact engine, harness, generator, binary, probe and fixture hashes without environment credential dumps.

The table rounds CPU seconds and MiB for readability. Each row is one fresh process, one player and one traversal. [summary.csv](results/summary.csv) contains every raw scalar and flattened distribution field, while the per-configuration JSON files preserve the original bytes.

| Resolution | Codec | Decoder threads | Acquired distinct frames | Native drops | Late previews | Traversal process CPU (s) | Sampled peak RSS (MiB) | Sampled peak threads, including sampler |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1280x720 | FFV1 | 1 | 90 | 0 | 0 | 0.561 | 46.3 | 3 |
| 1280x720 | FFV1 | 2 | 90 | 0 | 0 | 0.560 | 49.0 | 5 |
| 1280x720 | FFV1 | 4 | 90 | 0 | 0 | 0.624 | 48.9 | 7 |
| 1280x720 | H264 | 1 | 90 | 0 | 0 | 0.515 | 54.1 | 3 |
| 1280x720 | H264 | 2 | 90 | 0 | 0 | 0.591 | 63.3 | 5 |
| 1280x720 | H264 | 4 | 90 | 0 | 0 | 0.495 | 71.6 | 7 |
| 1920x1080 | FFV1 | 1 | 90 | 0 | 0 | 1.131 | 65.8 | 3 |
| 1920x1080 | FFV1 | 2 | 90 | 0 | 0 | 1.074 | 77.2 | 5 |
| 1920x1080 | FFV1 | 4 | 90 | 0 | 0 | 1.064 | 83.9 | 7 |
| 1920x1080 | H264 | 1 | 90 | 0 | 0 | 0.910 | 83.5 | 3 |
| 1920x1080 | H264 | 2 | 90 | 0 | 0 | 0.955 | 92.7 | 5 |
| 1920x1080 | H264 | 4 | 90 | 0 | 0 | 0.920 | 117.4 | 7 |
| 3840x2160 | FFV1 | 1 | 41 | 49 | 25 | 3.172 | 116.1 | 3 |
| 3840x2160 | FFV1 | 2 | 88 | 2 | 0 | 3.970 | 223.8 | 5 |
| 3840x2160 | FFV1 | 4 | 90 | 0 | 0 | 3.688 | 217.9 | 7 |
| 3840x2160 | H264 | 1 | 83 | 7 | 0 | 2.930 | 242.5 | 3 |
| 3840x2160 | H264 | 2 | 88 | 2 | 0 | 3.671 | 304.9 | 5 |
| 3840x2160 | H264 | 4 | 89 | 1 | 0 | 3.745 | 332.7 | 7 |

At 720p and 1080p, all twelve configurations acquired 90 distinct frames with zero native drops in their respective single runs. At 4K, FFV1 with one configured decoder thread acquired 41 frames with 49 native drops and sampled 116.1 MiB peak RSS; four threads acquired 90 frames with zero drops at 217.9 MiB. H.264 at 4K acquired 83 frames with seven drops at 242.5 MiB using one thread, versus 89 frames with one drop at 332.7 MiB using four. The two-thread 4K rows acquired 88 frames with two drops for each codec, at 223.8 MiB for FFV1 and 304.9 MiB for H.264. Sampled peaks need not be monotonic with thread count, as the FFV1 rows demonstrate.

These observations show a memory/throughput tradeoff for this fixture and host. One repeat per configuration is insufficient for a statistical ranking, a universal optimal thread count, or a policy change. The current default decoder policy is preserved. Multiple simultaneous players, device audio, A/V synchronization, managed adapter overhead, application rendering and other platforms were not measured. There is no Microsoft WPF baseline or parity claim.

The twelve earlier native performance scenarios in the [native publication evidence](../../native/rpf-media/publication-manifest.json) precede the replay-epoch repair. They remain historical: their whole-scenario timings included seeks/stops/teardown, sequential fixtures shared allocator state, and profiling was enabled. These 18 rows measure the replay-epoch production source at the recorded commit with fresh processes and pure traversal CPU/wall intervals. Their different source and workload prevent a direct before/after speedup comparison.

The native engine and probe are independently authored. FFmpeg and the native dependency closure retain their own licenses; this GPL-enabled system environment is not an MIT-only redistributable bundle. See [native media licensing and provenance](../../docs/native-media.md#licensing-and-provenance).

The C# `traversal-matrix` invokes already-built fresh child processes and removes profiling/test-delay variables before each child. `--repeats N` varies ordering across repetitions. CLR threads and managed allocation are part of the new process observations; the historical one-thread-after-release observation is not imposed on the C# runtime. Existing 18 rows remain unchanged and are not C# measurements. Its actual eighteen-case matrix passed once on the approved minimum-budget library, with all fresh child exits zero and empty stderr. Those new records are functional CLI coverage and descriptive observations; the historical 18 rows above remain unchanged. The old executable helper is replaced and its exact guarded source bytes are archived as non-executable text.
