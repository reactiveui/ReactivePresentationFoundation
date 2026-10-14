# Native viewport dependencies and licenses

The independently authored engine and WGSL shader declare MIT. Cargo.lock resolves
119 entries: this crate and 118 registry packages, including build and target-specific
packages. The [current machine-readable inventory](dependency-inventory-wgpu30.json)
records exact versions/checksums and declared licenses from 70 available registry
Cargo.toml manifests. The other 48 registry manifests were unavailable and remain
explicitly unverified. No dependency implementation bodies were read and no missing
license was guessed. The [earlier wgpu 27 inventory](dependency-inventory.json) and
its historical publication-manifest hash are preserved unchanged.

| Dependency | Locked version | Inspected declaration |
| --- | --- | --- |
| wgpu | 30.0.1 | MIT OR Apache-2.0 |
| bytemuck | 1.24.0 | Zlib OR Apache-2.0 OR MIT |
| pollster | 1.0.1 | MIT OR Apache-2.0 |

Other inspected declarations include MIT/Apache alternatives, Zlib, CC0-1.0, ISC,
BSD-2-Clause alternatives and Unicode-3.0. The inventory preserves original expressions.
A package declaration is not a full license-text review, a target-specific linked
closure or redistribution approval. Vulkan/Metal/DX12 loaders, drivers and platform
libraries remain external dependencies. A native RID bundle requires its own exact
configuration, notices and dependency-license review; no driver or binary is included
in this source publication.

The crate now declares Rust 1.90 because its enabled Vulkan/DX12 dependency
ordered-float 5.5.0 declares 1.90. That package was already locked before the dependency
update, so this corrects the earlier crate minimum declaration. Wgpu/core/hal/types
and naga declare 1.87; pollster declares 1.69. Actual checks used Rust 1.99.0. Rust 1.90
and the complete minimum-toolchain configuration have not been exercised; unavailable
target-specific package manifests remain unverified.

The separate architecture reference, grimandgreedy/viewport-lib at
5e500d6c6231ffe37b2a7b5e89b4f27c2a594610, declares GPL-3.0-only. Its implementation,
shaders and assets were not supplied to engine authors or copied into these files.
The concept-note separation and original author record are preserved in
publication-manifest.json and provenance.json.
