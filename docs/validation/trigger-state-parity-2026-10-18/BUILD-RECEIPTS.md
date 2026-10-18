# Build and host receipts

These receipts accompany the visual matrix in [README.md](README.md). All builds and tests ran serially from the repository checkout on 2026-10-18.

| Target | Result |
| --- | --- |
| Native WPF sample, `Release`, `WindowsWpf`, analyzers enabled | Build succeeded, 0 warnings, 0 errors |
| Source-backed Windows Portable RPF, `Release`, `win-x64`, analyzers enabled | Build succeeded, 0 warnings, 0 errors |
| Isolated WSL2 source compiler, `Release`, `net10.0`, analyzers enabled | Build succeeded, 0 warnings, 0 errors |
| Source-backed WSL2 Portable RPF, `Release`, `linux-x64`, analyzers enabled | Build succeeded, 0 warnings, 0 errors |
| `RPF.Sdk.Tests`, `net10.0`, serial TUnit/Microsoft.Testing.Platform | 499 passed, 1 skipped, 0 failed, 500 total |
| `RPF.Sdk.Tests`, `net11.0`, serial TUnit/Microsoft.Testing.Platform | 499 passed, 1 skipped, 0 failed, 500 total |
| `RPF.WindowsBase.Tests`, `net10.0`, serial TUnit/Microsoft.Testing.Platform with Cobertura | 753 passed, 0 skipped, 0 failed; `DependencyProperty` 138/140 lines and 80/82 branches |
| `RPF.WindowsBase.Tests`, `net11.0`, serial TUnit/Microsoft.Testing.Platform | 753 passed, 0 skipped, 0 failed |
| Focused `RPF.Presentation.Tests`, `net10.0`, serial TUnit/Microsoft.Testing.Platform | 13 passed, 0 skipped, 0 failed: added-owner metadata, inherited text, and templated content |
| Focused `RPF.Presentation.Tests`, `net11.0`, serial TUnit/Microsoft.Testing.Platform | 13 passed, 0 skipped, 0 failed: added-owner metadata, inherited text, and templated content |

The .NET preview-support notice and the Portable RPF compatibility notice were informational messages; none of the builds reported a warning or error.

## Environment receipt

```text
.NET SDK: 11.0.100-rc.2.26504.105
Linux distribution: Ubuntu 24.04.5 LTS
WSL2 kernel: 6.6.87.2-microsoft-standard-WSL2
```

## Linux native-host receipt

`sha256sum` reported the same value for the host copied to the application output and the RID-specific Rust build artifact:

```text
74919effd7fa97712d3928e9913521ef64b8223239e31403b79637dc4adbb3fc  /tmp/rpf-trigger-state/bin/TriggerStateParitySample.SourceSdk/Release/net10.0/linux-x64/librpf_window.so
74919effd7fa97712d3928e9913521ef64b8223239e31403b79637dc4adbb3fc  native/rpf-window/target/x86_64-unknown-linux-gnu/release/librpf_window.so
```

## Runtime receipt

The eight screenshots cover four separately launched host/backend combinations. Each initial receipt reports the baseline as `PASS`. Each full receipt reports the accumulated eight-stage scenario as `PASS`, including the final named-template-target state.

X11 was forced by setting `DISPLAY=:0` and removing `WAYLAND_DISPLAY`. Native Wayland was forced by setting `WAYLAND_DISPLAY=wayland-0` and removing `DISPLAY`.
