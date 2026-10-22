# VisualBrush detached layout — 22 October 2026

VisualBrush now schedules eligible detached UIElement content at Normal dispatcher priority, measures with infinite available size and arranges at DesiredSize. Successful outermost UIElement arrangement also completes pending requests through an internal dispatcher-scoped hook. Either path retires both subscriptions before executing layout, preventing repeated or recursively published notifications. See [behavior and remaining limits](../../visual-brush.md).

Content replacement, clearing, disabling automatic layout, operation abortion and dispatcher shutdown retire pending requests. Execution rechecks visual parent and request identity before measurement and again before arrangement. Dispatcher operation publication can synchronously reenter brush setters; an obsolete operation cannot overwrite the newer request. Failed normal arrangement restores nesting without reporting successful completion.

Linux net10.0 builds pass with zero warnings/errors. Fifty-five selected tests pass: VisualBrushLayoutTests 10, VisualBrushTests 4, ContentBrushTests 4, CanvasLayoutTests 8, DockPanelLayoutTests 11, ContentLayoutDispatchTests 16 and FrameworkInitializationDirtyLayoutTests 2. The final test-only build follows compilation of changed product sources through the project graph; the last added case verifies arrangement failure and subsequent recovery. Receipts accompany this file.

The [declared-symbol comparison](surface.json) reports no missing/extra VisualBrush symbols against Microsoft.WindowsDesktop.App.Ref 10.0.13 using the [existing C# audit](../symbol-text-pointers-2026-10-22/SurfaceAudit.cs). It excludes most attributes, recursive annotations, physical assembly identity and runtime equivalence. OnPropertyChanged now performs real work, so the former SST1181 API-preservation suppression is removed. Public/protected declarations are unchanged.

```sh
dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/VisualBrushLayoutTests/*'
```

Other selected test classes use the same filter form. Tests own isolated dispatchers or separate processes; builds were serialized. Changes use C# and preserve SDK/settings-only migration. The hook does not add the public LayoutUpdated API or a complete WPF layout manager. Native HWND-root recognition, 3D visual sources, complete bounds equivalence and VisualBrush rendering remain open. Historical inventory totals are unchanged.
