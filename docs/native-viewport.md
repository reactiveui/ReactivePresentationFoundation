# Native desktop Viewport3D — Partial

RPF's independently authored `rpf-viewport-native` engine renders persistent, lit 3D scenes to offscreen targets through wgpu. Linux correctness checks have exercised real Vulkan rendering on Mesa Lavapipe, a software adapter. Automatic SDK provider registration, native RID distribution and application integration remain pending; building this engine alone does not make a C# Viewport3D application ready to run.

## Build and run the checks

Use Rust/Cargo, the platform linker and a working Vulkan loader/driver on Linux. The locked direct dependencies are wgpu 27.0.1, bytemuck 1.24.0 and pollster 0.4.0. The crate and pinned wgpu declare Rust 1.88; the tested toolchain was Rust 1.99.0. A minimum-version toolchain check has not been run.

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

The final source passed strict Clippy, six CPU unit tests, and an explicitly executed software-adapter suite of two GPU-dependent unit tests plus nine GPU integration tests. The ordinary run's eleven ignored tests and the explicit run's eleven passes are separate observations of the same tests. A production Release library was built separately. The [publication manifest](../native/rpf-viewport-native/publication-manifest.json) records exact tested source, ABI, shader and log hashes.

The Vulkan fixtures checked known depth/color pixels, asymmetric transforms/reflections, lighting, opaque textures, specular layers, normals and clip limits. They also exercised camera-only upload counters, invalid/budget-exceeded transfer rollback, generations, wrong-thread rejection, canceled readback, independent viewport/resize leases, device destruction and CPU image survival after logical context destruction.

These are Mesa Lavapipe correctness results, not hardware throughput, application screenshots, physical input, render latency or WPF pixel parity. No current viewport performance measurement or live C# SDK integration result is claimed. Hardware and Windows/macOS execution need separate gates.

## Licensing and provenance

The RPF-authored engine, ABI and WGSL shader are MIT-licensed. Dependencies retain their own licenses: inspected declarations include wgpu's MIT OR Apache-2.0, bytemuck's Zlib OR Apache-2.0 OR MIT, and pollster's Apache-2.0/MIT. The [lock inventory](../native/rpf-viewport-native/DEPENDENCIES.md) preserves exact package declarations and marks missing metadata unverified. Platform drivers/loaders are external dependencies; a native binary bundle needs its own configuration-specific license and notice review.

A separate architecture study recorded `grimandgreedy/viewport-lib` at `5e500d6c6231ffe37b2a7b5e89b4f27c2a594610` as a GPL-3.0-only reference. Implementation authors received independently written concept/API notes and public contracts; they did not read or copy that project's implementation, shaders, assets or tests. No Microsoft WPF implementation was used. Original author notes and provenance are retained alongside the final publication manifest, with their historical scope explicit.
