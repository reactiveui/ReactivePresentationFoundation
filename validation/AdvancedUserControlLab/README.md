# Advanced UserControl source validation

`SourceSdk/AdvancedUserControlLab.SourceSdk.csproj` compiles the sample's exact C# and XAML against the current RPF source tree. `WpfOracle/AdvancedUserControlLab.WpfOracle.csproj` links those same files and compiles them with the Microsoft WPF SDK. Only the SDK and project references differ.

The deterministic application contract is:

```text
--full --receipt=<path> --exit-after-receipt
```

Validate strict builds and compare the complete receipt from these routes:

1. Windows WPF (`validation/AdvancedUserControlLab/WpfOracle`)
2. Windows RPF (`validation/AdvancedUserControlLab/SourceSdk` with `RPFBackend=Portable`)
3. Ubuntu WSL X11 (`DISPLAY=:0`)
4. Ubuntu WSL Wayland (`WAYLAND_DISPLAY=wayland-0`, `XDG_RUNTIME_DIR=/run/user/1000`)

The sample has no third-party runtime or sample-library dependency.
