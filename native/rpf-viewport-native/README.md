# RPF native Viewport3D

`rpf-viewport-native` is the optional offscreen 3D engine. Status: **Partial**. The final source has Linux Vulkan correctness evidence using Mesa Lavapipe software rendering; automatic SDK registration, native RID distribution, C# application integration and Windows/macOS execution remain pending.

Read [Native desktop Viewport3D](../../docs/native-viewport.md) for build commands, supported rendering/lifetime behavior and evidence scope. Ordinary Cargo tests run six CPU tests and ignore eleven GPU-dependent tests; those eleven require explicit `--ignored` execution with the supported fallback Vulkan adapter.

- [C ABI and owner-thread requirements](include/rpf_viewport3d.h)
- [Dependency/license inventory](DEPENDENCIES.md)
- [Final source/evidence manifest](publication-manifest.json)
- [Original author source review](SOURCE-REVIEW.md)

`SOURCE-REVIEW.md`, `provenance.json` and `historical-stage-SHA256SUMS` preserve earlier author-stage records. Their unexecuted/pending language and old fingerprints do not describe the final correctness gates; use publication-manifest.json for the exact executed source identities. No native binary, generated fixture or external reference implementation is included here.
