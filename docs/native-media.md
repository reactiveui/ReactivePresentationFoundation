# Native desktop media — Partial

RPF's independently authored `rpf-media` engine decodes local audio/video files through FFmpeg and supplies bounded RGBA frame leases through a versioned C ABI. It implements play, pause, stop, seek, playback rate, scrubbing and close. The current source has passed Linux native correctness gates; automatic SDK provider registration, native RID packaging and synchronized MediaClock transport remain pending. Building this engine alone does not enable media in an RPF application.

## Build and exercise the engine

The [native source](../native/rpf-media/README.md) requires Rust/Cargo, a C toolchain, pkg-config, libclang and FFmpeg development headers/libraries. Linux also requires ALSA development libraries. The direct Rust dependencies are pinned to `ffmpeg-sys-next` 7.1.0 and CPAL 0.15.3, with the full resolution in Cargo.lock. The tested Rust toolchain is 1.99.0. The package now declares Rust 1.85 to match inspected locked build-dependency requirements; Rust 1.85 and the complete minimum-toolchain configuration have not been tested.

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
bash native/rpf-media/fixtures/generate.sh "$PWD/artifacts/media-fixtures"
cargo clippy --manifest-path native/rpf-media/Cargo.toml --locked --all-targets -- -D warnings
RPF_MEDIA_VIDEO_FIXTURE="$PWD/artifacts/media-fixtures/video.mkv" \
  cargo test --manifest-path native/rpf-media/Cargo.toml --locked
cargo build --manifest-path native/rpf-media/Cargo.toml --locked --release
python3 native/rpf-media/tests/native_harness.py \
  "$PWD/native/rpf-media/target/release/librpf_media.so" "$PWD/artifacts/media-fixtures"
```

The sixth Rust unit test opens and seeks real finite video. `RPF_MEDIA_VIDEO_FIXTURE` must point to the independently generated **video-only** `video.mkv`; omitting it is a test configuration failure. The shared-library filename above is for Linux. Other desktop builds need their native library filename, FFmpeg configuration and separate execution validation. No Windows/macOS runtime result is established by the Linux gates.

CPAL opens the actual default audio output device. Missing devices, unsupported formats and stream failures produce real errors; there is no successful silent sink. Add `--require-audio` to the harness on a device-equipped host to require an opened device stream. That still does not prove audible output, loopback correctness or measured A/V synchronization.

## Supported behavior and limits

Sources must be local regular files. Network URLs, directories, FIFOs and devices are rejected. A worker owns demux/decode and audio stream lifetime. Seeking flushes buffered state and prerolls from a preceding keyframe to the requested position. Non-unit playback speed mutes audio; video continues at its accepted monotonic rate. Rate zero freezes position. Unit-rate audio uses device callback timing as an estimated clock, which still needs physical-device synchronization measurements.

Video output is packed, full-range SDR RGBA with straight alpha. Rotation and HDR conversion fail explicitly. Late decoding can skip superseded frames before RGBA conversion and provide bounded late previews; it cannot make a slow codec decode in real time. Final-frame retention, source generations and leased buffers prevent a replaced or closed session from invalidating pixels still held by a consumer. Each consumer must release its leases.

Commands, lifecycle events, frame queues, retained RGBA and PCM have explicit limits. Decoder reference surfaces and conversion scratch add memory beyond retained RGBA counters. A held frame can apply backpressure. See the [C header](../native/rpf-media/include/rpf_media.h) for thread ownership and ABI layouts. Cancel and release signal the worker without synchronously joining it. FFmpeg interruption and deadlines do not guarantee a universal shutdown bound for blocked filesystem operations, codec calls or audio device destruction.

## Validation and performance scope

On 2026-10-14, the replay-epoch implementation passed strict Clippy, six Rust unit tests and the production native harness on Linux using Rust 1.99.0. These recorded checks precede the metadata-only correction of the declared Rust minimum from 1.82 to 1.85; strict rechecks after import remain pending. The regression test reproduces Play arriving after a seek finishes but before its old shared state is published; the previous source fails that deterministic test. The fix makes Play adopt the accepted I/O epoch, preserving playback through that ordering.

The native harness exercised genuine FFmpeg decoding, rational-rate playback, pause/seek, replay after EOF, exact RGBA/alpha and limited-range BT.709 samples, source replacement, held-frame lifetime and cancellation/release. Its observed cancel/release maximum was 14.60 ms for its regular-file workload; process threads returned from one to one. These are observations from that run, not platform-wide shutdown or leak guarantees. Device audio was unavailable on the local host, which had no `/dev/snd`; device playback and audibility remain unverified.

A separate `test-instrumentation` build of the same repaired source passed strict Clippy, the same six Rust unit tests and the persistent-lag native harness. With an 80 ms delay applied after genuine video decoding, the harness observed 17 late previews with 17 distinct pixel checksums and retained the final frame. The delay is absent from production builds. This run proves the exercised continuity behavior; its timings under concurrent managed compilation are not production performance evidence. To repeat it, build with `--features test-instrumentation` and run the harness with `--check-late-preview`; keep the real video fixture environment variable for unit tests.

A separate managed adapter candidate passed its six adapter tests and two real-native fixture tests on each of .NET 8–11. Those tests do not establish live SDK registration or application rendering. The [publication manifest](../native/rpf-media/publication-manifest.json) records exact source and evidence hashes.

Twelve earlier native performance scenarios covered FFV1 and H.264 at 720p, 1080p and 4K with one or four configured decoder threads. They precede the replay-epoch fix and remain historical measurements. They measure native software decoding and sampled frame acquisition; whole-scenario timings include open, seeks and teardown, and process RSS includes allocator carryover. They establish neither current-source performance nor display FPS, render latency, device audio quality or WPF parity. Fresh measurements are needed after integration.

## Licensing and provenance

The RPF-authored engine is MIT-licensed. Its dependencies retain their own licenses: the pinned FFmpeg Rust bindings declare WTFPL, CPAL declares Apache-2.0, and FFmpeg itself is generally LGPL with optional GPL components. The system FFmpeg used locally enables GPL and has a wider linked dependency closure; it is not an MIT-only redistributable bundle. Native binary packaging requires a configuration-specific dependency/license review. The [lock inventory](../native/rpf-media/DEPENDENCIES.md) distinguishes inspected package manifests from unresolved license metadata.

Implementation authors used independently written design notes and public FFmpeg/CPAL contracts. A separate reference study recorded `dromara/rsmedia` at `eb0dbd0a702ea6be59fa70035ec358ce9d9888d3`; its implementation and assets were not supplied to engine authors or copied into this source or generated fixtures. WPF declarations came from public reference metadata/documentation, without Microsoft implementation source. Exact reference pins and scope are recorded in the publication manifest.
