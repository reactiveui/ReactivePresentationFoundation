# Native desktop media — Partial

RPF's independently authored `rpf-media` engine decodes local audio/video files through FFmpeg and supplies bounded RGBA frame leases through a versioned C ABI. It implements play, pause, stop, seek, playback rate, scrubbing and close. The earlier production build using `ffmpeg-sys-next` 7.1.0 passed Linux native correctness gates and the [forward logical MediaClock probes](validation/media-clock-binding/README.md). The separate [current native validation](validation/native-media-current/README.md) now records a new SHA9944b4d6 production library built with 7.1.3, real correctness/budget protocols and genuine clock/raster probes; the earlier records retain their original attribution. [Forward logical clock binding](media-clock-binding.md) is supported with an explicitly registered provider; automatic SDK provider registration, native RID packaging, physical audio-slip synchronization and synchronized clock trees remain pending. Building this engine alone does not enable media in an RPF application.

## Optional manual managed provider

After including the managed media contracts and explicitly referencing the optional `RPF.Media.Rust` project, register its provider before creating media players:

```csharp
using RPF.Media;
using RPF.Media.Rust;

var mediaProvider = new RustMediaProvider();
MediaServices.Provider = mediaProvider;
```

Construction and the `ActiveNativeClientThreads` diagnostic do not load a native library or open an audio device. Opening a supported absolute local file starts the native owner. Supply the matching `rpf_media.dll`, `librpf_media.so` or `librpf_media.dylib` and compatible FFmpeg dependencies; the library may be placed beside the adapter assembly. At asynchronous application shutdown, close players/sessions, clear the registration with `MediaServices.Provider = null`, and await `mediaProvider.DisposeAsync()`. Changing registration affects subsequently created players, and does not dispose existing sessions.

An opened session may expose `IRustMediaDiagnostics` for acknowledged native snapshots and resource counters. `GetSnapshotAsync` queries the native owner even when lifecycle delivery is backpressured; it does not establish rendered/displayed frame rates or audible output. The native fixture gates exercise real finite video-only decoding and replay. Native-free or injected test boundaries establish only their exercised managed behavior; a real audio output device was unavailable on the validation host, so device playback and audibility remain unverified.

The [source and local test record](validation/media-rust-adapter.json) preserves this adapter gate.

This is an explicit manual opt-in. Automatic SDK provider registration, bootstrap references and complete native RID packaging remain pending; importing the adapter source alone does not enable media in applications.

## Build and exercise the engine

The [native source](../native/rpf-media/README.md) requires Rust/Cargo, a C toolchain, pkg-config, libclang and FFmpeg development headers/libraries. Linux also requires ALSA development libraries. The current manifest pins `ffmpeg-sys-next` 7.1.3 and CPAL 0.15.3, with the full resolution in Cargo.lock. The approved old-built libraries used by the C# replacement gates retain their earlier 7.1.0 binding/source attribution; new 7.1.3 execution is separately captured in the [current validation record](validation/native-media-current/README.md). That record preserves the frozen 21-file source snapshot, 145 direct native inputs, actual loaded FFmpeg ABI majors and new production module hash. Both gates exercised Rust 1.99.0. The package declares Rust 1.85; Rust 1.85 and the complete minimum-toolchain configuration have not been tested.

Use FFmpeg 7.1-compatible native ABI majors:

| Library | Major |
| --- | ---: |
| avformat | 61 |
| avcodec | 61 |
| avutil | 59 |
| swscale | 8 |
| swresample | 5 |

Headers and loaded libraries must match. The ABI capabilities check rejects an incompatible runtime. FFmpeg's CLI is needed to generate independent test media; it is separate from the shared libraries used for playback. The optional H.264 performance generator requires an FFmpeg CLI with `libx264` enabled.

From the repository root, with those dependencies discoverable by the compiler and dynamic loader:

```bash
dotnet run --project tools/NativeMediaProbe -c Release -- fixtures "$PWD/artifacts/media-fixtures" --kind correctness
cargo clippy --manifest-path native/rpf-media/Cargo.toml --locked --all-targets -- -D warnings
RPF_MEDIA_VIDEO_FIXTURE="$PWD/artifacts/media-fixtures/video.mkv" \
  cargo test --manifest-path native/rpf-media/Cargo.toml --locked
cargo build --manifest-path native/rpf-media/Cargo.toml --locked --release
dotnet run --project tools/NativeMediaProbe -c Release -- correctness \
  "$PWD/native/rpf-media/target/release/librpf_media.so" "$PWD/artifacts/media-fixtures"
```

The [C# native probe](../tools/NativeMediaProbe/README.md) replaces the four earlier Python CLI helpers through independent direct public-ABI bindings. Its [Linux .NET 10 validation receipt](validation/native-media-csharp/README.md) records strict compilation, actual production correctness and old/new budget protocols, C# fixture generation, the repaired native-visible startup hook with 17 real previews/CRCs, six perf cases and eighteen fresh-process traversal cases. The measurement workloads have one repetition and establish functional tool coverage plus descriptive observations, not ranking, display FPS or performance parity. Existing numerical records below remain attributed to their earlier Python probes/native revisions; CLR/sampler overhead is part of the new C# process observations. Active tooling needs no Python; exact prior helper bytes remain only in non-executable historical evidence archives.

The sixth Rust unit test opens and seeks real finite video. `RPF_MEDIA_VIDEO_FIXTURE` must point to the independently generated **video-only** `video.mkv`; omitting it is a test configuration failure. The shared-library filename above is for Linux. Other desktop builds need their native library filename, FFmpeg configuration and separate execution validation. No Windows/macOS runtime result is established by the Linux gates.

CPAL opens the actual default audio output device. Missing devices, unsupported formats and stream failures produce real errors; there is no successful silent sink. Add `--require-audio` to the harness on a device-equipped host to require an opened device stream. That still does not prove audible output, loopback correctness or measured A/V synchronization.

## Supported behavior and limits

Sources must be local regular files. Network URLs, directories, FIFOs and devices are rejected. A worker owns demux/decode and audio stream lifetime. Seeking flushes buffered state and prerolls from a preceding keyframe to the requested position. Non-unit playback speed mutes audio; video continues at its accepted monotonic rate. Rate zero freezes position. Unit-rate audio uses device callback timing as an estimated clock, which still needs physical-device synchronization measurements.

Video output is packed, full-range SDR RGBA with straight alpha. Rotation and HDR conversion fail explicitly. Late decoding can skip superseded frames before RGBA conversion and provide bounded late previews; it cannot make a slow codec decode in real time. Final-frame retention, source generations and leased buffers prevent a replaced or closed session from invalidating pixels still held by a consumer. Each consumer must release its leases.

Commands, lifecycle events, frame queues, retained RGBA and PCM have explicit limits. Decoder reference surfaces and conversion scratch add memory beyond retained RGBA counters. A held frame can apply backpressure. See the [C header](../native/rpf-media/include/rpf_media.h) for thread ownership and ABI layouts. Cancel and release signal the worker without synchronously joining it. FFmpeg interruption and deadlines do not guarantee a universal shutdown bound for blocked filesystem operations, codec calls or audio device destruction.

## Custom video-budget progress check

The managed default converted-video limit remains **100,000,000 bytes** (about 95.37 MiB). One tightly packed 3840×2160 RGBA frame occupies 33,177,600 bytes; two occupy 66,355,200 and three occupy 99,532,800. Retaining another lease on the same allocation does not copy pixels or charge another allocation. The limit covers retained converted video, including independent leases; FFmpeg decoder surfaces, conversion scratch and total process RSS are outside that counter.

A custom 32 MiB limit (33,554,432 bytes) fits one UHD frame but cannot hold that frame and its replacement. The current native implementation keeps its published current frame alive until a replacement has decoded. In a real video-only UHD run on the previous runtime, Opened succeeded and state remained Playing with zero replacement sequences and no Ended event during a two-second observation window. Both initially acquired client leases were released before Play, and subsequent duplicate acquisitions were immediately released; native current-frame ownership alone prevented progress. This reproduces an intrinsic overlap problem rather than a client lease leak.

The native `decode.rs` acceptance check requires a video byte budget of at least `width × height × 4 × 2`, in addition to existing dimension checks. It validates the opening video dimensions before first preroll and revalidates decoded frame dimensions. A source whose custom limit cannot hold two converted frames fails asynchronously with `Video byte budget must retain at least two converted frames`, without publishing pixels or Opened. The ABI, allocation accounting, queue capacities, lease validity and default limit are unchanged. Even a paused or single-frame request through this video decoder must permit a future replacement.

On 2026-10-14, the revised production source passed strict Clippy, all six Rust unit tests with the required real-video fixture, a locked Release build and the full production native harness on Linux. The real UHD [historical budget protocol probe](../native/rpf-media/tests/budget-results/metadata.json) received the required asynchronous error under the 32 MiB custom limit before Opened or pixel publication. Under the unchanged default, the revised runtime produced 89 replacement sequences, reached Ended, preserved an independently held original pixel marker and sampled a retained-video peak of 99,532,800 bytes. The previous runtime's default check produced 61 replacements with the same sampled peak and Ended. [Old/new results and exact source/binary/evidence hashes](../native/rpf-media/tests/budget-results/metadata.json) preserve both revisions. These functional checks ran under a concurrent managed build; replacement counts are protocol observations and do not establish a speed improvement. The native harness returned from one thread to one; device audio was unavailable and remains unverified.

Two converted frames are the intrinsic minimum for progress when clients release distinct old allocations. That minimum does not guarantee progress while arbitrary independently retained old frames exhaust the cap. The unchanged default also accommodates a third UHD allocation for controller/current/replacement overlap. Additional distinct client-held frames can intentionally apply backpressure; the engine must keep their pixels valid until their leases are released. This change makes an impossible custom configuration fail explicitly; it does not establish rendering performance, display FPS, device-audio behavior or WPF parity.

To repeat the current protocol checks from the repository root after building the engine, generate independent fixtures using the C# performance fixture generator:

```bash
dotnet run --project tools/NativeMediaProbe -c Release -- fixtures "$PWD/artifacts/media-budget-fixtures" --kind perf
dotnet run --project tools/NativeMediaProbe -c Release -- budget \
  "$PWD/native/rpf-media/target/release/librpf_media.so" \
  "$PWD/artifacts/media-budget-fixtures/3840x2160.mp4" \
  --mode custom --expect error
dotnet run --project tools/NativeMediaProbe -c Release -- budget \
  "$PWD/native/rpf-media/target/release/librpf_media.so" \
  "$PWD/artifacts/media-budget-fixtures/3840x2160.mp4" \
  --mode default --expect progress
```

These C# commands use independent direct bindings to the owned public C ABI and read the default from `src/RPF.PresentationCore/Media/MediaResourceBudget.cs`. They use the Linux native library filename. To reproduce the old defect separately, supply the previous library with `--mode custom --expect stall`; it releases client leases before observing Playing for two seconds. Asking the old runtime for `--mode custom --expect error` is expected to fail because it reports Opened. The expected old-runtime failure is regression evidence; the revised runtime must pass the rejection check.

## Validation and performance scope

On 2026-10-14, the replay-epoch implementation passed strict Clippy, six Rust unit tests and the production native harness on Linux using Rust 1.99.0. After correcting the declared Rust minimum from 1.82 to 1.85, the imported source also passed strict Clippy and all six Rust unit tests on Rust 1.99.0. The Rust 1.85 minimum itself remains unverified. The regression test reproduces Play arriving after a seek finishes but before its old shared state is published; the previous source fails that deterministic test. The fix makes Play adopt the accepted I/O epoch, preserving playback through that ordering.

The native harness exercised genuine FFmpeg decoding, rational-rate playback, pause/seek, replay after EOF, exact RGBA/alpha and limited-range BT.709 samples, source replacement, held-frame lifetime and cancellation/release. Its observed cancel/release maximum was 14.60 ms for its regular-file workload; process threads returned from one to one. These are observations from that run, not platform-wide shutdown or leak guarantees. Device audio was unavailable on the local host, which had no `/dev/snd`; device playback and audibility remain unverified.

A separate `test-instrumentation` build of the same repaired source passed strict Clippy, the same six Rust unit tests and the persistent-lag native harness. With an 80 ms delay applied after genuine video decoding, the harness observed 17 late previews with 17 distinct pixel checksums and retained the final frame. The delay is absent from production builds. This run proves the exercised continuity behavior; its timings under concurrent managed compilation are not production performance evidence. To repeat it, build with `--features test-instrumentation` and run the harness with `--check-late-preview`; keep the real video fixture environment variable for unit tests.

A separate managed adapter candidate passed its six adapter tests and two real-native fixture tests on each of .NET 8–11. Those tests do not establish live SDK registration or application rendering. The [publication manifest](../native/rpf-media/publication-manifest.json) records exact source and evidence hashes.

Eighteen fresh-process [native traversal measurements](../benchmarks/NativeMedia.Traversal) cover the prior replay-epoch production source at `4d89a08416772560ccb0f3b5945d32236eb12c90`, including its declared Cargo/Rust 1.85 metadata correction and preceding the minimum-budget acceptance check. They are preserved measurements of that earlier source and binary, not performance evidence for the revised decoder. On 2026-10-14, three-second, 30 fps, video-only FFV1 and H.264 fixtures at 720p, 1080p and 4K were exercised with one, two or four configured decoder threads. The production binary used locked Release dependencies, no optional features, no test delay and no profiling. No active builds were present. The Linux host had a four-CPU quota within cpuset `0-4`; the tested toolchain was Rust 1.99.0, not the declared minimum. Exact source, binary, probe, fixture and environment identities accompany all 18 raw rows and their CSV summary.

Each configuration has one repeat, which is insufficient for statistical ranking or a decoder-policy change. At 4K, FFV1 acquired 41 distinct frames with 49 native drops and 116.1 MiB sampled peak RSS using one configured decoder thread, versus 90 frames with zero drops at 217.9 MiB using four. H.264 acquired 83 frames with seven drops at 242.5 MiB using one thread, versus 89 frames with one drop at 332.7 MiB using four. These observations show a memory/throughput tradeoff; the current default policy remains unchanged. Multiple simultaneous players and device audio remain unmeasured.

The probe excludes open/preroll from traversal CPU/wall intervals. Its 5 ms process sampler adds one thread and overhead; process CPU includes the sampler, and whole-run RSS/thread peaks are sampled rather than exact. Native frame acquisition and video-only monotonic clock frame-age bounds exclude rendering and display. These results establish neither display FPS, end-to-end render latency, device audio quality nor Microsoft WPF parity. Twelve earlier native scenarios precede the replay-epoch fix and remain historical; their whole-scenario timings include open, seeks and teardown, their process RSS includes allocator carryover, and profiling was enabled. They cannot be used as a direct before/after comparison with the new traversal workload.

## Licensing and provenance

The RPF-authored engine is MIT-licensed. Its dependencies retain their own licenses: the pinned FFmpeg Rust bindings declare WTFPL, CPAL declares Apache-2.0, and FFmpeg itself is generally LGPL with optional GPL components. The system FFmpeg used locally enables GPL and has a wider linked dependency closure; it is not an MIT-only redistributable bundle. Native binary packaging requires a configuration-specific dependency/license review. The [lock inventory](../native/rpf-media/DEPENDENCIES.md) distinguishes inspected package manifests from unresolved license metadata.

Implementation authors used independently written design notes and public FFmpeg/CPAL contracts. A separate reference study recorded `dromara/rsmedia` at `eb0dbd0a702ea6be59fa70035ec358ce9d9888d3`; its implementation and assets were not supplied to engine authors or copied into this source or generated fixtures. WPF declarations came from public reference metadata/documentation, without Microsoft implementation source. Exact reference pins and scope are recorded in the publication manifest.
