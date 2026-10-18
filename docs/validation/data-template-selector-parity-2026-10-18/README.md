# DataTemplateSelector and ItemsPresenter parity receipt

Validated on 18 October 2026 against the same XAML and C# source in the [`HeaderedTemplateVisualSample`](../../../samples/HeaderedTemplateVisualSample/README.md). The deterministic `--full` scenario completed with this semantic receipt on every host:

```text
Full move, replace, selector swap, reset, and composed-host scenario: PASS | items=3 | critical=4 | routine=2 | completed=2
```

## Host matrix

| Host | UI stack | Result | Evidence |
| --- | --- | --- | --- |
| Windows | Microsoft WPF | PASS | [screenshot](windows-wpf.png) |
| Windows | Portable RPF | PASS | [screenshot](windows-rpf.png) |
| WSL2 Linux | Portable RPF over X11/XWayland | PASS | [screenshot](linux-x11.png) |
| WSL2 Linux | Portable RPF over native Wayland | PASS | [screenshot](linux-wayland.png) |

The layouts, selected data templates, observable collection result, and control-template composition match. Window chrome, native checkbox styling, font rasterization, and small metric differences remain host-renderer details rather than semantic differences.

## Compatibility exercised

- `ItemsControl.ItemTemplateSelector` and `ContentControl.ContentTemplateSelector`, including explicit-template precedence and null-selector fallback.
- Runtime selector replacement while generated item containers are retained.
- `ObservableCollection` move, replace, and reset notifications.
- Selector propagation through `HeaderedItemsControl`, `ListBox`, `ContentControl`, `ComboBox`, `TabControl`, and `TabItem` composition paths.
- A real `ItemsPresenter` in a custom `ControlTemplate`, with transfer of the owner's generated item host and safe release during template retirement.
- Three reusable `UserControl` data templates containing bindings, borders, progress presentation, and check-box state.
- `ComboBox` selection-face alignment plus live dropdown refresh when selector, template, display, alignment, font, foreground, or enabled state changes.
- Presentation re-entry protection: a selector may replace content without allowing a stale template factory to run.
- XAML compiler support for selector attributes, selector property elements, and `ItemsPresenter`.

## Reproduction

Native WPF and Windows Portable RPF:

```text
dotnet run --project samples/HeaderedTemplateVisualSample/HeaderedTemplateVisualSample.csproj -c Release -p:RPFBackend=WindowsWpf -- --full
dotnet run --project validation/HeaderedTemplateVisualSample/SourceSdk/HeaderedTemplateVisualSample.SourceSdk.csproj -c Release -p:RPFBackend=Portable -- --full
```

Build the source-linked portable project in WSL2 with one worker:

```bash
export PATH=/opt/rpf-dotnet:/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin
export DOTNET_ROOT=/opt/rpf-dotnet
export DOTNET_CLI_HOME=/tmp/rpf-selector-dotnet-home
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
export MSBUILDDISABLENODEREUSE=1 MinVerVersionOverride=0.1.0-preview.0
dotnet build validation/HeaderedTemplateVisualSample/SourceSdk/HeaderedTemplateVisualSample.SourceSdk.csproj \
  -c Release -p:RPFBackend=Portable -p:UseSharedCompilation=false \
  -p:MinVerVersionOverride=0.1.0-preview.0 -m:1
```

Run both Linux paths:

```bash
# X11/XWayland
DISPLAY=:0 env -u WAYLAND_DISPLAY \
  dotnet validation/HeaderedTemplateVisualSample/SourceSdk/bin/Release/net10.0/HeaderedTemplateVisualSample.SourceSdk.dll --full

# Native Wayland
env -u DISPLAY WAYLAND_DISPLAY=wayland-0 XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir \
  dotnet validation/HeaderedTemplateVisualSample/SourceSdk/bin/Release/net10.0/HeaderedTemplateVisualSample.SourceSdk.dll --full
```

The Windows WPF, Windows Portable RPF, and WSL2 Portable RPF builds each completed with 0 warnings and 0 errors. The serialized TUnit gates passed 2,317/2,317 Presentation tests and 604/605 SDK tests; the only skip is the existing Windows symbolic-link fixture that is intentionally exercised on Unix. Focused selector tests passed 6/6, presenter lifecycle tests passed 4/4, and selector compiler tests passed 3/3. Focused Cobertura inspection through the test MCP measured `ItemsPresenter` at 19/20 lines (95%), while the selector run exercised `ContentControl` at 136/174 lines, `ItemsControl` at 80/152 lines, and `ComboBox` at 136/200 lines. These are focused behavioral measurements, not whole-framework coverage claims.

## WPF reference behavior

The implementation follows the WPF presentation-source rules in [`ItemsControl`](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ItemsControl.cs) and [`ContentPresenter`](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ContentPresenter.cs). In particular, an explicit template and selector may coexist; the explicit template wins. `DisplayMemberPath` is the conflicting alternate presentation source. The sample pattern was expanded from Microsoft's [`DataTemplatingIntro`](https://github.com/microsoft/WPF-Samples/tree/main/Data%20Binding/DataTemplatingIntro).

## Windows-only boundary

COM/OLE integration, HWND hosting, registry access, Windows shell integration, and native Windows UI Automation peers require Windows and are intentionally excluded. A portable rendering or presentation feature that does not depend on those operating-system facilities is tracked as an RPF compatibility gap rather than labelled Windows-only.

This receipt establishes behavioral and close visual parity under WSLg's X11 and Wayland paths; it is not a claim of pixel-identical rendering across operating systems, display servers, or font stacks.
