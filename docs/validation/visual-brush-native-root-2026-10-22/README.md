# VisualBrush presentation-root handling — 22 October 2026

An internal UIElement predicate now bridges presentation ownership across assembly boundaries. FrameworkElement supplies the actual presentation-connection state; Window also identifies an owned native host during reentrant Show, before connection notification. VisualBrush checks the predicate when scheduling and again before measuring and arranging detached content. Disconnected content is eligible for a new request without waiting for deferred Unloaded delivery. No public/protected declarations are added.

Linux net10.0 builds pass with zero warnings/errors. Forty-eight selected tests pass: VisualBrushNativeRootTests 6, VisualBrushLayoutTests 10, VisualBrushTests 4, DispatcherWindowLifetimeTests 14, FrameworkElementLifecycleTests 12 and FrameworkParentChangeLifetimeTests 2. Receipts accompany this file. The six new cases cover shown parentless windows, reentrant host Show, connection after queueing/during measure, disconnection before deferred Unloaded, and unshown windows.

Tests use the production Window and framework lifecycle with fake native hosts on isolated dispatcher threads. They validate ownership and layout decisions without opening a display window; they do not certify an external compositor or arbitrary HWND hosting. The final test-only build follows compilation of product changes through the complete project graph.

The [scoped VisualBrush declaration audit](surface.json) retains zero missing/extra symbols against Microsoft.WindowsDesktop.App.Ref 10.0.13 using the [existing C# auditor](../symbol-text-pointers-2026-10-22/SurfaceAudit.cs). Most attributes, recursive annotations, physical owner identity and runtime equivalence are outside this comparison.

```sh
dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/VisualBrushNativeRootTests/*'
```

Other classes use the same filter structure. Changes use C#, preserve SDK/settings-only migration, and require no new Rust interop. External HWND discovery, 3D visual sources and full WPF layout-manager parity remain outside this section. Historical inventory totals are unchanged.
