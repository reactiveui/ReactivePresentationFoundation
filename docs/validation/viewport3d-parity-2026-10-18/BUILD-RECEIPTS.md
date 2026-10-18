# Build, test, and native asset receipts

All commands ran serially on 2026-10-18. The validation intentionally used one MSBuild node and did not use GitHub Actions.

| Target | Result |
| --- | --- |
| `RPF.Sdk.Tests`, net10.0 | 499 passed, 1 skipped, 0 failed |
| `RPF.Sdk.Tests`, net11.0 | 499 passed, 1 skipped, 0 failed |
| Native WPF sample, Release | Build succeeded, 0 warnings, 0 errors |
| Source-backed Windows Portable RPF, `win-x64` | Build succeeded, 0 warnings, 0 errors |
| Isolated WSL2 XAML compiler, Release | Build succeeded, 0 warnings, 0 errors |
| Source-backed WSL2 Portable RPF, `linux-x64` | Build succeeded, 0 warnings, 0 errors |
| Windows native viewport engine, `x86_64-pc-windows-msvc` | Cargo Release build succeeded |
| Linux native viewport engine, `x86_64-unknown-linux-gnu` | Cargo Release build succeeded |

The exact reproduction commands are in [`validation/Viewport3DParitySample/README.md`](../../../validation/Viewport3DParitySample/README.md).

## Native engine identity

The Windows application output and its staged RID-specific viewport engine shared this SHA-256:

```text
c81fa20f078fc46254e62aaada9d1820b00f1f9f34f5c15a588e29bd403aa51c  rpf_viewport_native.dll
```

The Linux application output and its staged RID-specific viewport engine shared this SHA-256:

```text
99870be4e364ab1bd8c7e78990561a3d3b5079ceefcaaab6f2a15658853f4f4f  librpf_viewport_native.so
```

The copied Linux window host also matched the RID-specific Rust host build:

```text
74919effd7fa97712d3928e9913521ef64b8223239e31403b79637dc4adbb3fc  librpf_window.so
```

The optional-native notice files were byte-identical to `native/rpf-viewport-native/dependency-inventory.json` and `native/rpf-viewport-native/provenance.json`.

## Runtime receipt

Four separately launched processes produced the screenshots. X11 was forced by unsetting `WAYLAND_DISPLAY`; native Wayland was forced by unsetting `DISPLAY`. Initial and full receipts passed on native WPF, Windows Portable RPF, WSL2 X11, and WSL2 Wayland.
