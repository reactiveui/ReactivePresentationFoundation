# BitmapCacheBrush contract validation — 22 October 2026

The new sealed brush matches the pinned Microsoft.WindowsDesktop.App.Ref 10.0.13
under the [scoped declared-symbol comparison](surface.json), including canonical
protected overrides. The comparison also retains zero differences for VisualBrush.
The auditor is [C#](../symbol-text-pointers-2026-10-22/SurfaceAudit.cs); most attributes,
recursive annotations, physical assembly identity and runtime equivalence are
outside its scope.

The Linux net10.0 Presentation test build passes with zero warnings/errors.
BitmapCacheBrushTests passes five cases and BitmapCacheTests passes six cases.
Receipts cover dependency properties, exact coercion, typed clones, target identity,
freeze behavior and cache child ownership. See [managed behavior and remaining
backend work](../../bitmap-cache-brush.md). Only the two documented WPF contract
conflicts receive narrow analyzer suppressions; ordinary diagnostics are fixed.

This C# section preserves SDK/settings-only migration. It does not implement brush
rendering or detached target layout and does not establish complete WPF parity.
Historical inventory counts remain unchanged.

```sh
dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/BitmapCacheBrushTests/*'
```
