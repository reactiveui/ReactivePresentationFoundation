# DynamicResource Freezable parity validation

This validation proves WPF-compatible `DynamicResource` behavior inside a nested `Freezable` graph. The retained-drawing sample declares a compiled `Color` resource and a compiled `LinearGradientBrush` whose first `GradientStop.Color` is a dynamic-resource expression. The same source is built as native Microsoft WPF and Portable RPF.

The full scenario passed on all four targets:

| Target | Backend | Result |
| --- | --- | --- |
| Windows | Microsoft WPF | PASS |
| Windows | Portable RPF | PASS |
| WSL2/WSLg | Portable RPF over X11 | PASS |
| WSL2/WSLg | Portable RPF over native Wayland | PASS |

Each run reports `gradient-dynamic-resource=True`, the live replacement accent `#FF22C55E`, and `can-freeze=False` for the expression-bearing brush. The scenario also verifies that `Clone()` preserves the dynamic expression and follows a new owner scope, while `CloneCurrentValue()` snapshots the resolved color and can be frozen.

## WPF oracle

The behavior was checked directly against Microsoft WPF before the RPF implementation was changed:

- an attached nested gradient stop resolves the owner's resource and updates after replacement;
- detaching the brush produces transparent fallback and ignores changes in the old scope;
- reparenting resolves and follows the new owner's scope;
- `Clone()` keeps the expression, whereas `CloneCurrentValue()` captures a literal value;
- expression-bearing originals and expression-preserving clones cannot freeze, while the current-value clone can.

## Fixes exercised

- shared inheritance-context mentor resolution for bindings and resource references;
- live resource invalidation and on-read refresh for non-framework `Freezable` targets;
- weak subscriptions that do not retain abandoned consumers;
- expression-preserving Freezable graph cloning and WPF-compatible freeze behavior;
- portable XAML compiler emission for `Color`, `LinearGradientBrush`, nested `GradientStop`, and static or dynamic stop colors.

## Verification

The focused TUnit runs passed 14/14 presentation tests and 1/1 compiler test under Cobertura collection. The MCP coverage inspection reported 100% line and branch coverage for `FrameworkMentorResolver`, 81.51% line and 74.14% branch coverage for `ResourceReferenceExpression`, and exercised the new gradient resource emitter paths. The serial regression suites passed 759/759 WindowsBase, 2,298/2,298 PresentationFramework, 189/189 Skia, and 514/514 SDK tests on both .NET 10 and .NET 11; the single SDK symlink case was the existing expected Windows skip.

The screenshots in this directory are the full-scenario receipts from the four live hosts. Their hashes are recorded in `SHA256SUMS`.

## Platform boundary

`D3DImage`, HWND/`VisualTarget` hosting, Direct3D device sharing, Windows shell integration, COM/OLE, and Windows automation remain Windows-only because they require Windows OS services. General WPF rendering and object-model gaps are not classified as Windows-only and remain compatibility work.
