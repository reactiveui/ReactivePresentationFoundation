# WPF API expansion — 21 October 2026

This note records four bounded families developed from exact base `8aed6d0fa385923fe7e18fbc45b29cb2466b0b2e`. The [parity worklist](api-parity-worklist.md) retains its pinned WPF 10.0.13 inventory and historical counts; those counts are not recomputed by this expansion and are not feature-completion percentages.

## Accepted: CompositeCollection and CollectionContainer

`System.Windows.Data.CompositeCollection` and `CollectionContainer` are implemented in `RPF.PresentationFramework`. The bounded validation reported for this slice includes strict `net10.0` production and test builds and a focused test result of 1/1. This supports the bounded API/behavior slice covered by that test. It does not establish complete collection-view integration, native WPF equivalence, behavior on other target frameworks, cross-platform UI behavior, or package-consumption evidence. Those claims require their own recorded gates.

## Accepted: Calendar and DatePicker

`Calendar`, `DatePicker`, blackout-date and selected-date collections, and related event arguments are implemented in `RPF.PresentationFramework`. Strict `net10.0` production and test builds pass with zero warnings/errors, and three focused tests pass on Linux. The tests cover range selection with blackout dates, display bounds, and culture-formatted date text and validation events. Stock calendar/popup visuals, template interactions, dedicated automation peers, exhaustive WPF differential behavior, exact API/owner comparison, and package consumption remain open.

## Accepted: TreeView and TreeViewItem

`TreeView` and `TreeViewItem` are implemented in `RPF.PresentationFramework`. Strict `net10.0` production and test builds pass with zero warnings/errors, and three focused tests pass on Linux. The tests cover generated item containers and selected-value projection, exclusive nested selection and removal, and visible-hierarchy keyboard traversal. The [TreeView note](tree-view.md) records behavior and limitations. Hierarchical data templates, virtualization, theme rendering, exact API ownership, package consumption, and native Windows behavior need separate validation.

## Accepted: Path segment data

Nine path-segment data types in `RPF.PresentationCore` provide line, Bézier, quadratic, arc, and poly-segment state and collections. Strict `net10.0` production and test builds pass with zero warnings/errors, and three focused tests pass on Linux. They cover clone isolation, descendant change notification, recursive freezing, and constructor defaults. The [path segment note](path-segment-data.md) describes the API and its limits. Path figures, path geometries, flattening, bounds, transforms, and rendering remain unimplemented in this slice.

## SDK/settings-only migration example

For an existing WPF-shaped application, the initial migration can be limited to selecting the RPF SDK and backend settings. Keep the application's target framework, `UseWPF`, XAML, code-behind, and project references for the first evaluation. Replace the version placeholder with the actual `ReactiveUI.RPF.Sdk` package version present in the chosen package set.

```xml
<Project Sdk="ReactiveUI.RPF.Sdk/ACTUAL_PACKAGE_VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <RPFBackend>Portable</RPFBackend>
  </PropertyGroup>
</Project>
```

Select `RPFBackend=WindowsWpf` for a native Windows WPF build, or use the SDK's Windows host selection. The portable backend is intended for Linux and macOS. The repository's [consumer guide](consumer/getting-started.md) covers package sources, SDK version resolution, and compiler/runtime prerequisites.

Changing SDK/backend settings does not certify an arbitrary application or control library. The portable XAML compiler and BAML loader implement bounded subsets, so unsupported markup or APIs can fail during build or load. Reference compilation checks signatures and generated markup; it does not prove native Windows runtime behavior. These bounded controls and data types are not validated as a complete application migration, and no Windows/macOS behavior claim follows from the Linux focused builds.

## Evidence boundary

All four families pass strict integrated `net10.0` production/test builds and ten focused Linux tests in total: 1 CompositeCollection, 3 TreeView, 3 Calendar/DatePicker, and 3 path-segment tests. The full `RPF.slnx` Release build with `TargetFrameworks=net10.0` also passed on Fedora 45 with zero warnings and errors on 21 October 2026 (about 16:52 UTC).

A local declaration audit against Microsoft.WindowsDesktop.App.Ref 10.0.13 matched the new class owners and class shapes. It still reported missing or differing declarations in the control/collection families, including TreeView protected hooks, `TreeViewItem`'s hierarchical-virtualization interface, and extra declared interfaces on `CompositeCollection` and `PathSegmentCollection`. It does not establish exact API parity. Coverage, package consumption, and Windows/macOS runtime behavior have not been established. Extend this note with those gates only after running them against an exact source revision.

## Subsequent geometry expansion

The [managed geometry note](geometry-compatibility.md) records the subsequent geometry family, path markup, Pen/dash contracts and portable renderer integration. Its validation section describes this newer work separately from the four-family baseline above. Historical inventory totals are unchanged; this expansion is not a declaration of complete WPF application compatibility.
