# Advanced UserControl source validation

`SourceSdk/AdvancedUserControlLab.SourceSdk.csproj` compiles the dashboard workspace's C# and XAML against the current RPF source tree. `WpfOracle/AdvancedUserControlLab.WpfOracle.csproj` links those same files and compiles them with the Microsoft WPF SDK. Only the SDK and project references differ.

On 18 November 2026, the relocated workspace and full dashboard cross-built against WPF on Linux with zero warnings and errors. On source base `016c7c60`, the Fedora 45 source harness and portable dashboard produced passing receipts under headless Weston 15 with a synthetic seat; the focused dashboard TUnit smoke test also passed. The dashboard used an isolated .NET 10 feed with current presentation assemblies and unchanged packages from the earlier full feed. Windows runtime, physical input and visual comparison remain unverified for this integration.

The deterministic application contract is:

```text
--full --receipt=<path> --exit-after-receipt
```

Validate strict builds and compare the complete receipt from these routes:

1. Windows WPF (`validation/AdvancedUserControlLab/WpfOracle`)
2. Windows RPF (`validation/AdvancedUserControlLab/SourceSdk` with `RPFBackend=Portable`)
3. Linux Wayland (`WAYLAND_DISPLAY` and `XDG_RUNTIME_DIR` from the active session)

The current Linux host uses Wayland. Weston nested on Xvfb tests a Wayland client through an X11-hosted compositor; it is not a direct RPF X11 backend. The workspace has no third-party runtime or sample-library dependency.
