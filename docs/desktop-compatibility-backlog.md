# Desktop compatibility backlog

RPF is a development preview with a growing WPF-shaped API, not a drop-in implementation of all desktop WPF. This backlog prioritizes application-visible behavior and records the evidence required before raising compatibility claims. The [control ledger](control-compatibility.md) remains the detailed per-type record; its API inventory is a declared-member comparison, not proof of runtime behavior.

## Priorities

1. **Close and verify the existing desktop slice.** Complete the catalog scenarios in the [control ledger](control-compatibility.md), including editing and binding, selection, scroll input, resizing, templates, item insertion/removal and themed rendering. Current implementations of `ItemsControl`, `Selector`, `ComboBox`, `ScrollViewer`, text controls and layout panels provide useful foundations, but their presence does not establish WPF parity. Run each scenario against native WPF on Windows and RPF's portable backend on Windows; keep Linux desktop checks for the portable path. The catalog rows are intended scenarios until results are recorded.
2. **Complete common collection and navigation controls.** `ListBox`/`ListBoxItem` and `TabControl`/`TabItem` now have scoped partial implementations with Linux contract and packaged-catalog evidence. List selection covers single, multiple and extended modes; tab presentation covers four header placements and selected content. Container ownership, duplicate occurrences, callback failure cleanup and weak source lifetime have regressions. Remaining work includes scrolling, virtualization, full template/automation contracts and Windows/macOS execution. Next, prioritize popup-dependent menus, context menus and tooltips because they are frequent desktop shell features and depend on placement, focus and host integration.
3. **Add focused controls with reusable semantics.** `Separator` is a small, isolated control; `RepeatButton` and `GridSplitter` are bounded follow-ons once repeat timing and drag/layout contracts have regression coverage. These additions should use C# control, layout, rendering and input behavior over the existing platform abstractions.
4. **Address specialist surfaces after the common path.** Password entry, calendar/date selection, tree and data-grid selection/virtualization, document viewers, Ribbon, navigation and printing require separate scoped contracts. Their entries are missing in the [WPF control inventory](wpf-control-compatibility.json); they should not be represented by placeholder types as supported features.

## Evidence and platform gates

For each feature, record its public surface, supported XAML shape, observable behavior, tests, and platform/runtime evidence. Keep API presence, compilation, headless semantics, rendered output and native OS interaction as separate evidence. A feature can remain partial when any of those contracts are incomplete.

- **Windows reference:** compile and exercise the same application source with Microsoft WPF, then with RPF's portable backend on Windows. Compare behavior to the installed WPF runtime and record the runtime version. The default Windows SDK path remains Microsoft WPF.
- **Portable desktop:** validate the RPF backend on Linux and macOS when those runners or machines are available. A Windows portable run does not prove behavior on those hosts. Record missing platform runs explicitly; packaged native assets alone are not execution evidence.
- **Visual and input features:** capture output where rendering matters and exercise pointer, keyboard, focus, resize and lifecycle behavior through the real host. Synthetic input-pipeline tests establish dispatch semantics, not OS keyboard injection.
- **Compatibility host:** test unchanged-source migration and, separately, each precompiled binary or BAML fixture. A successful fixture proves that fixture only; it does not prove arbitrary third-party controls or the complete BAML protocol.

The present inventory was generated from Microsoft .NET 10 Windows desktop reference assemblies. Its 13 October refresh records 185 types: 40 partial, 145 missing, none complete. Refresh it after control/API work and reconcile every status with current source and behavioral evidence; the initial audit found a stale `UniformGrid` entry, which the subsequent upstream update corrected. Do not count a type as supported solely because its class or members exist. The [desktop validation record](desktop-validation.md) separates Linux programmatic/catalog evidence from the pending Windows/macOS and physical-input gates.

## Implementation boundary

Keep WPF-facing dependency properties, controls, layout, templates, XAML loading, selection and input semantics in independently authored C#. Keep Rust limited to native windowing, OS input/clipboard integration and the fixed-width native ABI needed by managed platform services. Use the existing composition boundary documented in [architecture and compatibility](architecture-and-compatibility.md); do not move control behavior into Rust or import Microsoft implementation code. Skia remains the rendering dependency, and platform-specific native behavior must be tested through the host.

## SDK-only migration check

Use [WpfSdkSwitch](../samples/WpfSdkSwitch) as the first migration fixture: swap the SDK while retaining the application XAML, code-behind, `UseWPF`, target framework and references. Verify XAML compilation, startup, binding, routed input, templates and a published run. Repeat with [CompatibilityApp](../samples/CompatibilityApp) and its separately compiled [CompatibilityControls](../samples/CompatibilityControls) library to cover resources and a reusable control library. Run `dotnet run tools/Build.cs -- verify` for the configured solution, package-consumer and sample checks; record skipped native/package checks. Test precompiled assembly loading and genuine BAML only as distinct, bounded fixtures. Inventory Windows-only packages, interop and unsupported controls before deployment.

## Performance evidence

Correctness and platform gates come before optimization. Use the [dashboard benchmark guide](dashboard-benchmarks.md) and [profile record](dashboard-profile.md): compare shared application source in separate Microsoft WPF and RPF closures, validate captures and equivalent work, and report binding, layout, software raster and dispatch separately at the documented sensor counts. Use the same machine configuration and an A/B/B/A repeat for performance claims; report uncertainty and unresolved cases. Treat EventPipe allocations as sampled attribution, not exact per-operation totals. These dashboard measurements do not establish universal speed, GPU presentation, pixel identity, or all-platform performance parity.

## Scope exclusions

This backlog is for desktop compatibility. Portable `WebBrowser` and the optional Servo work are excluded; see the separate [browser investigation](browser-backend.md). Mobile targets are deferred. Neither exclusion changes the desktop compatibility gates above.
