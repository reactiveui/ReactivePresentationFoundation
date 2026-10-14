# Current media dependency gate inputs

This is a source-only snapshot of the current `native/rpf-media` crate pinned to `ffmpeg-sys-next = 7.1.3`. All 21 authored files are byte-identical to their live originals, including the five Rust modules (six embedded unit tests), C header, Cargo manifest/lock, authored fixture generators and historical test reports. The source snapshot is 244,027 bytes. No target directory, generated fixture, library, toolchain, Python bytecode or executable test harness was copied. No build, formatter, test, clippy, media probe or runtime validation was run while preparing this gate. No source fix is proposed.

The exact historical round3 lock is saved under `review/old-7.1.0-Cargo.lock`; `review/lock-delta.patch` shows only lock format 3→4 and `ffmpeg-sys-next` 7.1.0→7.1.3/checksum. Public registry metadata reports unchanged dependency requirements and unchanged selected `avcodec`, `avformat`, `swscale` and `swresample` feature definitions. Newly listed optional build features are not selected. The downloaded 7.1.3 archive checksum equals the current lock checksum (`f9e9c75ebd4463de9d8998fb134ba26347fe5faee62fabf0a4b4d41bd500b4ad`); only its public Cargo manifest was extracted/read. Dependency implementation bodies were not reviewed.

The media crate declares Rust 1.85. The public 7.1.3 index and Cargo manifest do not declare an MSRV; this does not establish support for Rust 1.85. Cached public CPAL 0.15.3 and bindgen 0.70.1 manifests declare Rust 1.70 and 1.70.0 respectively. Installed public FFmpeg headers contain all 69 `av::` identifiers referenced by the owned source. Textual declaration presence does not prove generated Rust fields/enums, signatures, binding generation, compilation, minimum toolchain support, linking or runtime compatibility. `review/dependency-review.json` records this limited review.

The unchanged snapshot's dependency inventory, safety/performance reviews, publication manifest and historical budget JSON describe their original inputs and earlier results. In particular, existing production media probe libraries were built with 7.1.0. Their success must not be attributed to this current 7.1.3 source. New current-source evidence requires the commands below and, before a current production-library claim, an actual release build and probe of that exact resulting library.

## Reproduce the current-source gate

Run from the repository root. First verify the guards; any mismatch requires a refreshed snapshot rather than proceeding with stale attribution:

```sh
sha256sum --check artifacts/media-current-dependency-gate/original-inputs.sha256
sha256sum --check artifacts/media-current-dependency-gate/staged-inputs.sha256
sha256sum --check artifacts/media-current-dependency-gate/native-inputs.sha256
```

The installed extracted development sysroot provides FFmpeg/ALSA headers and pkg-config descriptions; the actual runtime shared libraries live under `/usr/lib/x86_64-linux-gnu`, reached through absolute sysroot symlinks. The frozen direct inputs record resolved paths and hashes. Configure a single isolated output directory without copying an older target:

```sh
media_gate_root="$PWD/artifacts/media-current-dependency-gate"
media_sysroot=/workspace/toolchains/sysroot
media_rust_bin=/workspace/toolchains/rustup/toolchains/stable-x86_64-unknown-linux-gnu/bin
export PATH="$media_rust_bin:$PATH"
export CARGO_HOME=/workspace/toolchains/cargo
export RUSTUP_HOME=/workspace/toolchains/rustup
export CARGO_TARGET_DIR="$media_gate_root/target"
export CARGO_BUILD_JOBS=1
export CARGO_INCREMENTAL=0
export CARGO_PROFILE_DEV_DEBUG=0
export CARGO_PROFILE_TEST_DEBUG=0
export PKG_CONFIG_LIBDIR="$media_sysroot/usr/lib/x86_64-linux-gnu/pkgconfig"
export PKG_CONFIG_SYSROOT_DIR="$media_sysroot"
export LIBCLANG_PATH=/usr/lib/x86_64-linux-gnu
export BINDGEN_EXTRA_CLANG_ARGS="-isystem /usr/lib/gcc/x86_64-linux-gnu/14/include -I$media_sysroot/usr/include -I$media_sysroot/usr/include/x86_64-linux-gnu"
export LD_LIBRARY_PATH="$media_sysroot/usr/lib/x86_64-linux-gnu${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
export RPF_MEDIA_VIDEO_FIXTURE="$PWD/artifacts/media-native-gate/fixtures/video.mkv"
media_manifest="$media_gate_root/source/rpf-media/Cargo.toml"

cargo --version
rustc --version
cargo fmt --manifest-path "$media_manifest" --all -- --check
cargo check --manifest-path "$media_manifest" --locked --all-targets
cargo clippy --manifest-path "$media_manifest" --locked --all-targets -- -D warnings
cargo test --manifest-path "$media_manifest" --locked
cargo check --manifest-path "$media_manifest" --locked --all-targets --features test-instrumentation
cargo clippy --manifest-path "$media_manifest" --locked --all-targets --features test-instrumentation -- -D warnings
cargo test --manifest-path "$media_manifest" --locked --features test-instrumentation
```

Do not use `--offline` on the first build: 7.1.3 was absent from the local Cargo registry source cache when this gate was prepared. `--locked` keeps the frozen resolution intact. The one output directory and disabled incremental/debug data bound avoidable duplication; actual disk usage remains to be observed by the executor. The feature-specific commands validate the published instrumentation branch without substituting it for default production behavior.

The sixth unit test, `play_adopts_epoch_after_seek_completed_before_shared_state_publication`, requires an independently generated finite video-only input. The existing 77,898-byte `video.mkv` is referenced and hashed, never copied or regenerated here. Its original authored generation command is in `source/rpf-media/fixtures/generate.sh`; do not execute the full relocated script, which also refers to repository tooling through its original relative layout. Installed pkg-config versions are avcodec 61.19.101, avformat 61.7.103, avutil 59.39.100, swscale 8.3.100, swresample 5.3.100 and ALSA 1.2.14.

Capture command exit status, unaltered stdout/stderr, toolchain versions, final source/lock hashes and the actual resulting native library fingerprint before publishing new validation. `review/native-inputs.json` freezes direct library/header/pkg-config/bindgen/video inputs; transitive runtime resolution is intentionally pending actual execution. Nothing in this source-only stage changes the existing library's provenance.
