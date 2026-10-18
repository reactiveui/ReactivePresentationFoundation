# Build and host receipts

These receipts accompany the visual matrix in [README.md](README.md). All commands ran serially from the repository checkout on 2026-10-18 with analyzers enabled.

| Target | Result |
| --- | --- |
| Native WPF sample, `Release`, `WindowsWpf` | Build succeeded, 0 warnings, 0 errors |
| Source-backed Windows Portable RPF, `Release`, `win-x64` | Build succeeded, 0 warnings, 0 errors |
| Isolated WSL2 source compiler, `Release`, `net10.0` | Build succeeded, 0 warnings, 0 errors |
| Source-backed WSL2 Portable RPF, `Release`, `linux-x64` | Build succeeded, 0 warnings, 0 errors |

The Windows and Linux commands are reproduced in [`validation/LogicalTreeResourceSample/README.md`](../../../validation/LogicalTreeResourceSample/README.md). The .NET preview-support notice and the Portable RPF compatibility notice were emitted as informational messages; neither build reported a warning or error.

## Environment receipt

```text
.NET SDK: 11.0.100-rc.2.26504.105
Linux distribution: Ubuntu 24.04.5 LTS (Noble Numbat)
WSL2 kernel: 6.6.87.2-microsoft-standard-WSL2
```

## Linux native-host receipt

`sha256sum` reported the same value for the host copied to the application output and the RID-specific Rust build artifact:

```text
74919effd7fa97712d3928e9913521ef64b8223239e31403b79637dc4adbb3fc  /tmp/rpf-logical-tree/bin/LogicalTreeResourceSample.SourceSdk/Release/net10.0/linux-x64/librpf_window.so
74919effd7fa97712d3928e9913521ef64b8223239e31403b79637dc4adbb3fc  native/rpf-window/target/x86_64-unknown-linux-gnu/release/librpf_window.so
```

## Runtime receipt

The captured initial and full-scenario screenshots cover four separately launched processes. X11 was forced with `DISPLAY=:0` and `WAYLAND_DISPLAY` unset. Native Wayland was forced with `WAYLAND_DISPLAY=wayland-0` and `DISPLAY` unset. Every full receipt reports `PASS`, `stage=3`, `named=True`, and `inactive-clear=True`.
