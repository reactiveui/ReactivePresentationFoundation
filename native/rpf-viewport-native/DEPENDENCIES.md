# Native viewport dependencies and licenses

The independently authored engine and WGSL shader declare MIT. Cargo.lock resolves
113 entries: this crate and 112 registry packages, including build and target-specific
packages. The [machine-readable inventory](dependency-inventory.json) records exact
versions/checksums and declared licenses from 62 available registry Cargo.toml
manifests. The other 50 registry manifests were unavailable and remain explicitly
unverified. No dependency implementation was read and no missing license was guessed.

| Dependency | Locked version | Inspected declaration |
| --- | --- | --- |
| wgpu | 27.0.1 | MIT OR Apache-2.0 |
| bytemuck | 1.24.0 | Zlib OR Apache-2.0 OR MIT |
| pollster | 0.4.0 | Apache-2.0/MIT |

Other inspected declarations include MIT/Apache alternatives, Zlib, CC0-1.0, ISC,
BSD-2-Clause alternatives and Unicode-3.0. The inventory preserves original expressions.
A package declaration is not a full license-text review, a target-specific linked
closure or redistribution approval. Vulkan/Metal/DX12 loaders, drivers and platform
libraries remain external dependencies. A native RID bundle requires its own exact
configuration, notices and dependency-license review; no driver or binary is included
in this source publication.

The crate and pinned wgpu declare Rust 1.88. Root used Rust 1.99.0 for actual checks;
Rust 1.88 and the complete minimum-toolchain configuration have not been exercised.
No crate MSRV metadata is changed here.

The separate architecture reference, grimandgreedy/viewport-lib at
5e500d6c6231ffe37b2a7b5e89b4f27c2a594610, declares GPL-3.0-only. Its implementation,
shaders and assets were not supplied to engine authors or copied into these files.
The concept-note separation and original author record are preserved in
publication-manifest.json and provenance.json.
