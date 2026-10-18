# DataTemplateSelector and reusable UserControl parity

This sample uses one WPF-shaped XAML and C# source tree for Microsoft WPF on Windows, Portable RPF on Windows, and pure Portable RPF on Linux. It extends the original header-template example with the `DataTemplatingIntro` pattern from Microsoft WPF-Samples.

The sample exercises `ItemsControl.ItemTemplateSelector`, `ContentControl.ContentTemplateSelector`, `ItemsPresenter`, `ListBox`, `ComboBox`, `HeaderedItemsControl`, observable move/replace/reset notifications, selector replacement over retained containers, data bindings, progress presentation, and three separately compiled reusable `UserControl` views. The custom `HeaderedItemsControl` template uses a real `ItemsPresenter`, so the portable run proves that an owner can transfer its generated container host into a control template and recover it when the template changes.

Build or run with `-p:RPFBackend=WindowsWpf` for native WPF on Windows. Use `-p:RPFBackend=Portable` for RPF on Windows or Linux:

```text
dotnet run --project samples/HeaderedTemplateVisualSample/HeaderedTemplateVisualSample.csproj -c Release -p:RPFBackend=WindowsWpf
dotnet run --project samples/HeaderedTemplateVisualSample/HeaderedTemplateVisualSample.csproj -c Release -p:RPFBackend=Portable
```

Before the next package cut, `validation/HeaderedTemplateVisualSample/SourceSdk` compiles these exact files against the current repository projects.

Set `RPF_TEMPLATE_SELECTOR_SCENARIO=full` or pass `--full` to execute the deterministic move, replacement, selector swap, reset, and composed-host scenario. The final status line reports `PASS` with all three view types realized.

The repository-source validation project can exercise both Linux window-system paths under WSLg after it has been built with `RPFBackend=Portable`:

```bash
# X11/XWayland
env -u WAYLAND_DISPLAY DISPLAY=:0 \
  dotnet validation/HeaderedTemplateVisualSample/SourceSdk/bin/Release/net10.0/HeaderedTemplateVisualSample.SourceSdk.dll --full

# Native Wayland
env -u DISPLAY WAYLAND_DISPLAY=wayland-0 XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir \
  dotnet validation/HeaderedTemplateVisualSample/SourceSdk/bin/Release/net10.0/HeaderedTemplateVisualSample.SourceSdk.dll --full
```

The dated [compatibility receipt](../../docs/validation/data-template-selector-parity-2026-10-18/README.md) records the four-host validation matrix, exact commands, and screenshots.

The scenario is platform-neutral. Windows shell integration, COM/OLE, HWND hosting, registry access, and Windows Automation peers remain Windows-only and are intentionally outside this sample. An unimplemented WPF presentation feature is a compatibility gap, not a Windows-only feature.
