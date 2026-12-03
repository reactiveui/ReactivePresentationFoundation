# DataTemplateSelector and reusable UserControl parity

This dashboard workspace uses one WPF-shaped XAML and C# source tree for Microsoft WPF on Windows and Portable RPF on Windows and Linux. It extends the original header-template example with the `DataTemplatingIntro` pattern from Microsoft WPF-Samples.

The sample exercises `ItemsControl.ItemTemplateSelector`, `ContentControl.ContentTemplateSelector`, `ItemsPresenter`, `ListBox`, `ComboBox`, `HeaderedItemsControl`, observable move/replace/reset notifications, selector replacement over retained containers, data bindings, progress presentation, and three separately compiled reusable `UserControl` views. The custom `HeaderedItemsControl` template uses a real `ItemsPresenter`, so the portable run proves that an owner can transfer its generated container host into a control template and recover it when the template changes.

Build or run the Operations Dashboard with `-p:RPFBackend=WindowsWpf` for native WPF on Windows or `-p:RPFBackend=Portable` for RPF on Windows or Linux:

```text
dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -c Release -p:RPFBackend=WindowsWpf
dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -c Release -p:RPFBackend=Portable
```

`validation/COHORTS.md (cohort HeaderedTemplateVisualSample); license: third-party/dotnet-wpf/LICENSE.TXT` compiles the dashboard workspace against the current repository projects.

Set `RPF_TEMPLATE_SELECTOR_SCENARIO=full` or pass `--full` to execute the deterministic move, replacement, selector swap, reset, and composed-host scenario. The final status line reports `PASS` with all three view types realized.

The repository-source validation project can run on Wayland after it has been built with `RPFBackend=Portable`:

```bash
env -u DISPLAY WAYLAND_DISPLAY=wayland-0 XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir \
  dotnet validation/COHORTS.md (cohort HeaderedTemplateVisualSample); license: third-party/dotnet-wpf/LICENSE.TXT --full
```

The dated [compatibility receipt](../../../docs/validation/data-template-selector-parity-2026-10-18/README.md) records the historical four-host validation matrix, exact commands, and screenshots.

On 18 November 2026, the relocated workspace's source harness built on Fedora 45 against RPF and cross-built against WPF with zero warnings and errors. On source base `590f707f`, the portable dashboard probe passed ownership, contrast, the full scenario and closure under headless Weston 15 with a synthetic seat. The dashboard used freshly built .NET 10 presentation packages alongside unchanged packages from the earlier full feed. Windows runtime, physical input and visual comparison remain unverified for the relocation.

The scenario is platform-neutral. Windows shell integration, COM/OLE, HWND hosting, registry access, and Windows Automation peers remain Windows-only and are intentionally outside this sample. An unimplemented WPF presentation feature is a compatibility gap, not a Windows-only feature.
