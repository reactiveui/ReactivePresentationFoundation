# RPF native Viewport3D

`rpf-viewport-native` is the optional offscreen 3D engine. Status: **Partial**. The current wgpu 30.0.1/pollster 1.0.1 source has Linux Vulkan correctness evidence using Mesa Lavapipe software rendering; automatic SDK registration, native RID distribution, C# application integration and Windows/macOS execution remain pending.

Read [Native desktop Viewport3D](../../docs/native-viewport.md) for build commands, supported rendering/lifetime behavior and evidence scope. Ordinary Cargo tests run six CPU tests and ignore eleven GPU-dependent tests; those eleven require explicit `--ignored` execution with the supported fallback Vulkan adapter.

- [C ABI and owner-thread requirements](include/rpf_viewport3d.h)
- [Dependency/license inventory](DEPENDENCIES.md)
- [Current dependency compatibility validation](../../docs/validation/native-viewport-dependencies/README.md)
- [Historical wgpu 27 source/Release evidence manifest](publication-manifest.json)
- [Original author source review](SOURCE-REVIEW.md)

`SOURCE-REVIEW.md`, `provenance.json` and `historical-stage-SHA256SUMS` preserve earlier author-stage records. Their unexecuted/pending language and old fingerprints do not describe the current correctness gates. The new validation record identifies the exact tested wgpu 30 source; publication-manifest.json retains the earlier wgpu 27 source and Release binary attribution unchanged. No native binary, generated fixture or external reference implementation is included here.

The crate declares Rust 1.90 for its enabled locked dependency requirements; the actual checks used Rust 1.99.0. Minimum-toolchain execution and a new Release build remain pending. The ordinary six CPU passes and separate eleven software-Vulkan passes, strict all-target Clippy, Cargo check and formatting check establish scoped correctness. They do not establish hardware, Windows/macOS or performance results, and do not validate the separate FFmpeg binding update.
