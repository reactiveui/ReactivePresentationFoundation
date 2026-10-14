# Native viewport dependency compatibility — Linux correctness

The remote dependency update to wgpu 30.0.1 and pollster 1.0.1 initially produced thirteen compiler errors. The tested four-file repair updates genuine public descriptor/error-scope APIs, propagates fallible readback acquisition through the existing failure/retirement path, and corrects the crate's Rust minimum declaration to 1.90 for an enabled locked dependency. ABI, shader, budgets, tests and retained-lease ownership are unchanged.

| Actual root gate | Outcome | Original raw log |
| --- | --- | --- |
| Remote baseline Cargo check | Failed with 13 compiler errors | [Baseline](logs/check-baseline.log) |
| Candidate Cargo check | Passed | [Candidate](logs/check-candidate-round1.log) |
| Ordinary tests | 6 CPU passes; 11 GPU cases ignored | [Ordinary](logs/tests-candidate-round1.log) |
| Explicit software-Vulkan tests | 2 GPU units + 9 integrations passed; 0 ignored | [Vulkan](logs/tests-candidate-gpu-round1.log) |
| All-target Clippy with `-D warnings` | Passed with no warnings/errors | [Clippy](logs/clippy-candidate-round1.log) |
| Cargo formatting check | Passed; original log empty | [Formatting](logs/fmt-candidate-round1.log) |

[Receipt](receipt.json) records exact commands, working directory/environment, source/lock/log hashes and byte-preserved [Rust](logs/rustc-version.txt)/[Cargo](logs/cargo-version.txt) identities. Root supplied actual command and exit-status receipts; this source-only publication worker did not execute them. The tests use the actual requested fallback Vulkan adapter and Mesa Lavapipe software driver. Ordinary ignored cases are distinct from the explicit Vulkan passes.

The actual toolchain was Rust 1.99.0. Rust 1.90 execution, hardware adapters, Windows/macOS, a new Release shared library and any performance result remain unverified by this phase. The unchanged earlier [publication manifest](../../../native/rpf-viewport-native/publication-manifest.json) retains wgpu 27/pollster 0.4 source and Release-binary hashes. The frozen [provider benchmark receipt](../../../benchmarks/ViewportPerformanceProbe/results/linux-net10-2026-10-14/receipt.json) retains its original binary attribution and correctness-only scope. These earlier results are not rewritten as wgpu 30 evidence.

The separate remote FFmpeg binding update to 7.1.3 was not validated by these viewport gates. No media source change is included. Current [dependency declarations](../../../native/rpf-viewport-native/DEPENDENCIES.md) and a separate wgpu 30 inventory preserve unavailable package metadata as unverified; historical inventories, author provenance and measurements remain unchanged. No binary or generated fixture is included.
