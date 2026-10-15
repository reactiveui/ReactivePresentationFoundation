# Native desktop Viewport3D — Partial

RPF's independently authored `rpf-viewport-native` engine renders persistent, lit 3D scenes to offscreen targets through wgpu. Linux correctness checks have exercised real Vulkan rendering on Mesa Lavapipe, a software adapter. Automatic SDK provider registration, native RID distribution and application integration remain pending; building this engine alone does not make a C# Viewport3D application ready to run.

## Build and run the checks

Use Rust/Cargo, the platform linker and a working Vulkan loader/driver on Linux. The current locked direct dependencies are wgpu 30.0.1, bytemuck 1.24.0 and pollster 1.0.1. The crate declares Rust 1.90 because the enabled Vulkan/DX12 dependency `ordered-float` 5.5.0 requires it; wgpu itself declares 1.87.0. The tested toolchain was Rust 1.99.0. Rust 1.90 and the complete minimum-toolchain configuration have not been executed.

From the repository root:

```bash
cargo clippy --manifest-path native/rpf-viewport-native/Cargo.toml --locked --all-targets -- -D warnings
cargo test --manifest-path native/rpf-viewport-native/Cargo.toml --locked
cargo build --manifest-path native/rpf-viewport-native/Cargo.toml --locked --release
```

Ordinary `cargo test` runs six CPU tests and **ignores eleven adapter-dependent tests**. It does not establish rendering success. The current rendering fixtures deliberately request a fallback Vulkan adapter; install a compatible Mesa Lavapipe Vulkan driver and explicitly execute them:

```bash
VK_ICD_FILENAMES=/absolute/path/to/lavapipe-icd.json \
  cargo test --manifest-path native/rpf-viewport-native/Cargo.toml --locked \
  -- --ignored --test-threads=1
```

Replace the ICD path with the installed driver's JSON manifest. This command runs two GPU-dependent unit tests and nine rendering integration tests. Adapter absence fails these fixtures rather than turning them into successful skips. A software adapter executes the real shader/depth/readback paths, while providing no hardware-performance evidence. The Linux release library is normally `native/rpf-viewport-native/target/release/librpf_viewport_native.so`; loader configuration and module lifetime remain the consumer's responsibility.

Metal and DX12 are enabled source backends, but Windows/macOS build and runtime evidence remain pending. No hardware adapter was exercised locally: the tested host had no `/dev/dri`. The native offscreen engine does not require a browser or provide native-window composition.

## Rendering and lifetime behavior

The supported slice includes indexed triangle meshes, persistent Depth32Float depth attachments, supplied camera/world matrices, provided or flat normals, separate front/back materials, ambient/directional/point/spot lighting, and opaque image textures. Nontextured material groups support canonical diffuse/specular/emissive layers, at most one of each in that order. Unsupported transparency, repeated/reordered layers and textured multilayer combinations return an explicit error before replacing an existing good resource. Singular/projective world or view transforms also fail explicitly. Unsupported content is not reported as a successfully rendered blank scene.

Resource handles carry device generations and increasing revisions. Validated uploads and scene deltas publish transactionally; failed transfers preserve existing resources. Camera-only changes reuse geometry/material/instance buffers. Each viewport has independent scene/camera/light/resize state and bounded frame slots. Acquired images are packed, top-first **BGRA8 premultiplied sRGB**, distinct from the native media engine's straight RGBA frames.

All operations for a created context, including retirement polling and frame release, belong to its creating OS thread. Context destruction invalidates scene operations immediately. Already acquired CPU images retain their pixels and budget charges independently until final release, without retaining the GPU renderer. Pending GPU work and acquired texture leases retain only their needed retirement state. Reset reports Busy while leases remain. Consumers must release every frame and keep the native module loaded while contexts or startup work exist. The [C header](../native/rpf-viewport-native/include/rpf_viewport3d.h) defines the exact ABI and errors.

Resident counters cover bounded resource/frame payloads and retired allocations; they do not include all driver/pipeline memory or allocator overhead. Readback and polling may return Pending without pixels. Device failures remain errors, while already acquired CPU bytes stay valid until release. A same-device Rust texture-consumer seam exists, but it exports no platform texture handle and establishes no Skia interoperability or zero-copy desktop presentation. Transparency sorting, MSAA, arbitrary brushes, GPU ID picking and native-window composition are outside this slice.

## Local evidence — 2026-10-14

The wgpu 30/pollster 1 dependency update initially failed compilation with thirteen API errors. The four-file compatibility repair passed locked Cargo check, strict all-target Clippy and formatting checks. Ordinary tests passed all six CPU units and ignored eleven adapter-dependent cases. A separate explicit `--ignored` run passed two GPU-dependent units and nine integrations on Mesa Lavapipe software Vulkan, with zero ignored cases. The [dependency compatibility validation record](validation/native-viewport-dependencies/README.md) preserves exact tested source, lock, raw logs and command receipts. No Release library was built for this dependency update.

The earlier wgpu 27.0.1/pollster 0.4.0 source separately passed a production Release build. Its [historical publication manifest](../native/rpf-viewport-native/publication-manifest.json), binary hash and frozen [managed-provider benchmark records](../benchmarks/ViewportPerformanceProbe) retain their original source/dependency attribution. The latest compatibility tests do not reattribute those earlier binaries or measurements. The separate remote FFmpeg binding update to 7.1.3 was not validated by these viewport checks; no media source change is included here.

The Vulkan fixtures checked known depth/color pixels, asymmetric transforms/reflections, lighting, opaque textures, specular layers, normals and clip limits. They also exercised camera-only upload counters, invalid/budget-exceeded transfer rollback, generations, wrong-thread rejection, canceled readback, independent viewport/resize leases, device destruction and CPU image survival after logical context destruction.

These are Mesa Lavapipe correctness results, not hardware throughput, application screenshots, physical input, render latency or WPF pixel parity. No native-rendering throughput or live C# SDK integration result is claimed. Hardware and Windows/macOS execution need separate gates.

## Continuous managed-source updates

The optional managed adapter retains one submitted immutable snapshot through completion while coalescing newer compatible scene/camera requests into one latest desired slot. Completed frames may advance presentation while newer updates are pending; source lifetime, target revision, dimensions and device generation continue to fence retirement. The [controlled forward-progress record](validation/viewport-forward-progress/README.md) preserves the original product-only negative/positive evidence and its 32-case final suite. The [cleanup-annotation follow-up](validation/viewport-cleanup-annotation/README.md) adds four cases for combined native operation, retirement and optional metadata failures. The [current-parent admission](validation/viewport-current-cb8a52c/README.md) records fresh coherent managed dependencies and the 36-case suite. Clients still need to release independent leases to leave native frame-slot capacity available. This functional repair has no throughput or allocation measurement; the separate dashboard harness and native frame-slot backpressure observations keep their own attribution.

## Cached managed-provider acquisition allocation

The optional `RustViewportProvider` uses `TryGetValue` for an existing session before the original synchronized `GetValue` factory path. This avoids constructing the instance factory delegate on every cached acquisition. The [allocation receipt](validation/viewport-cached-session/README.md) records a Linux .NET 10.0.12 software-Vulkan comparison with three repeats, seven workloads and 42 fresh processes. Over 4096 warmed cached acquisitions, each baseline run allocated 393216 owner managed bytes and each candidate run allocated 131072: 96 → 32 bytes per call, saving 64 bytes. The measurement probe, native library and every other bundle file stayed byte-identical; only the adapter DLL changed.

This comparison retains the earlier wgpu 27/pollster 0.4 Release native binary identified in the receipt; it does not remeasure or publish a Release binary for the newer wgpu 30/pollster 1 compatibility source. The independent retained lease still allocates 32 bytes. Idle observation and cached snapshot preparation retain zero owner allocation; changing-frame completion polling counts vary, so no fixed saving per changing frame or throughput result is claimed. The candidate also passed strict compilation and all 20 adapter tests with zero failures/skips on each of .NET 8–11. Frame identity/sequence, native submission/upload counters, image checks and final actor retirement remain verified. These managed allocation measurements do not establish native GPU time, displayed FPS, hardware/Windows/macOS execution or WPF parity.

## Licensing and provenance

The RPF-authored engine, ABI and WGSL shader are MIT-licensed. Dependencies retain their own licenses: inspected declarations include wgpu's MIT OR Apache-2.0, bytemuck's Zlib OR Apache-2.0 OR MIT, and pollster's Apache-2.0/MIT. The [current lock inventory](../native/rpf-viewport-native/DEPENDENCIES.md) records 119 packages, including 118 registry entries; 70 available registry manifest declarations were inspected and 48 remain unverified. The earlier inventory is preserved separately. Platform drivers/loaders are external dependencies; a native binary bundle needs its own configuration-specific license and notice review.

A separate architecture study recorded `grimandgreedy/viewport-lib` at `5e500d6c6231ffe37b2a7b5e89b4f27c2a594610` as a GPL-3.0-only reference. Implementation authors received independently written concept/API notes and public contracts; they did not read or copy that project's implementation, shaders, assets or tests. No Microsoft WPF implementation was used. Original author notes and provenance are retained alongside the final publication manifest, with their historical scope explicit.
