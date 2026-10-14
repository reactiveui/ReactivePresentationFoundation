# Desktop compatibility backlog

RPF is a development preview with a growing WPF-shaped API, not a drop-in implementation of all desktop WPF. This backlog prioritizes application-visible behavior and records the evidence required before raising compatibility claims. The [control ledger](control-compatibility.md) remains the detailed per-type record; its API inventory is a declared-member comparison, not proof of runtime behavior.

## Priorities

1. **Close and verify the existing desktop slice.** Complete editing and binding, selection, scrolling, resizing, templates and item lifetime against native WPF and RPF's portable backend on Windows, then Linux and macOS. `ListBox`, `TabControl`, `Separator`, `RepeatButton`, `Thumb`, `GridSplitter`, `PasswordBox`, `Popup` and `ToolTip` have scoped partial implementations; see the [interaction guide](desktop-interaction-controls.md) and [validation record](desktop-validation.md). Full templates, automation and native input/platform parity remain pending.
2. **Finish shared resource and media contracts.** Genuine [Freezable](freezable.md), [Media3D mathematics](media3d-mathematics.md) and the [media lifecycle foundation](media-lifecycle.md) are published foundations. Portable `MediaPlayer`, `MediaElement`, native provider registration and `Viewport3D` remain separate, staged integration work. Correct public resource ancestry, animation, template lifecycle and command/input contracts before relying on them in migrated controls.
3. **Add common desktop shell controls.** Prioritize `HeaderedItemsControl`, `MenuBase`, `MenuItem`, `Menu` and `ContextMenu`, using the existing popup host for nested placement, focus and dismissal. Tooltips already have a partial implementation. Menus need keyboard/access-key behavior, command routing, item containers and owner teardown.
4. **Build scalable item and editing infrastructure.** Collection views, item generators, `ItemsPresenter`, logical scrolling and virtualization are prerequisites for fuller list controls, `ListView`/`GridView`, `TreeView` and `DataGrid`. Preserve the existing occurrence identity, callback cleanup and weak source lifetime contracts. Extend text editing, binding validation and modal window behavior; then add calendar/date selection and toolbar/status surfaces.
5. **Address specialist surfaces after the common path.** Document viewers, pagination/printing, navigation, Ribbon, ink and effects require separate scoped contracts. The [WPF element inventory](wpf-control-compatibility.json) records their remaining element gaps; supporting non-element APIs also need an inventory. Keep WPF-facing control, layout, rendering and input behavior in independently authored C# over the existing platform abstractions.

## Evidence and platform gates

For each feature, record its public surface, supported XAML shape, observable behavior, tests, and platform/runtime evidence. Keep API presence, compilation, headless semantics, rendered output and native OS interaction as separate evidence. A feature can remain partial when any of those contracts are incomplete.

- **Windows reference:** compile and exercise the same application source with Microsoft WPF, then with RPF's portable backend on Windows. Compare behavior to the installed WPF runtime and record the runtime version. The default Windows SDK path remains Microsoft WPF.
- **Portable desktop:** validate the RPF backend on Linux and macOS when those runners or machines are available. A Windows portable run does not prove behavior on those hosts. Record missing platform runs explicitly; packaged native assets alone are not execution evidence.
- **Visual and input features:** capture output where rendering matters and exercise pointer, keyboard, focus, resize and lifecycle behavior through the real host. Synthetic input-pipeline tests establish dispatch semantics, not OS keyboard injection.
- **Compatibility host:** test unchanged-source migration and, separately, each precompiled binary or BAML fixture. A successful fixture proves that fixture only; it does not prove arbitrary third-party controls or the complete BAML protocol.

The current inventory records **185 public `FrameworkElement`-derived entries: 48 partial, 137 missing, none complete**, compared with Microsoft .NET 10.0.12 Windows desktop references, matching the current [control ledger](control-compatibility.md). The broad catalog compares type names and declared public/protected member names. Scoped four-type media and single-type Viewport3D audits add signatures, ancestry and interfaces for those slices; runtime behavior remains separately validated. This is not a full WPF API or behavioral audit. Refresh it after control/API work and reconcile statuses with source and evidence. Historical `WebBrowser` inclusion does not put browser work in this backlog. The [desktop validation record](desktop-validation.md) separates Linux programmatic/catalog evidence from pending Windows/macOS and physical-input gates. GitHub Actions credits are exhausted; unavailable platform runs remain pending while local validation continues.

## Implementation boundary

Keep WPF-facing dependency properties, controls, layout, templates, XAML loading, selection and input semantics in independently authored C#. Keep Rust limited to native windowing, OS input/clipboard integration and the fixed-width native ABI needed by managed platform services. Use the existing composition boundary documented in [architecture and compatibility](architecture-and-compatibility.md); do not move control behavior into Rust or import Microsoft implementation code. Skia remains the rendering dependency, and platform-specific native behavior must be tested through the host.

## SDK-only migration check

Use [WpfSdkSwitch](../samples/WpfSdkSwitch) as the first migration fixture: swap the SDK while retaining the application XAML, code-behind, `UseWPF`, target framework and references. Verify XAML compilation, startup, binding, routed input, templates and a published run. Repeat with [CompatibilityApp](../samples/CompatibilityApp) and its separately compiled [CompatibilityControls](../samples/CompatibilityControls) library to cover resources and a reusable control library. Run `dotnet run tools/Build.cs -- verify` for the configured solution, package-consumer and sample checks; record skipped native/package checks. Test precompiled assembly loading and genuine BAML only as distinct, bounded fixtures. Inventory Windows-only packages, interop and unsupported controls before deployment.

## Performance evidence

Correctness and platform gates come before optimization. Use the [dashboard benchmark guide](dashboard-benchmarks.md) and [profile record](dashboard-profile.md): compare shared application source in separate Microsoft WPF and RPF closures, validate captures and equivalent work, and report binding, layout, software raster and dispatch separately at the documented sensor counts. Use the same machine configuration and an A/B/B/A repeat for performance claims; report uncertainty and unresolved cases. Treat EventPipe allocations as sampled attribution, not exact per-operation totals. These dashboard measurements do not establish universal speed, GPU presentation, pixel identity, or all-platform performance parity.

## Scope exclusions

This backlog is for desktop compatibility. Portable `WebBrowser` and the optional Servo work are excluded; see the separate [browser investigation](browser-backend.md). Mobile targets are deferred. Neither exclusion changes the desktop compatibility gates above.
