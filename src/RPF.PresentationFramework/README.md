# RPF.PresentationFramework

Portable application, window, control, layout, binding, style and template implementation.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Use `ReactiveUI.RPF.Sdk` with `<UseWPF>true</UseWPF>` so XAML compilation and runtime references are selected together. Application code continues to use `System.Windows` and `System.Windows.Controls`.

Add `<PackageReference Include="RPF.PresentationFramework" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with ReactiveUI.RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

The assembly is `PresentationFramework.dll`. Portable controls, binding and templates implement a defined subset. Validate external controls and review unsupported-feature diagnostics before deployment.

Auto-generated DataGrid enum columns use the runtime enum values on platforms with dynamic code. For Native AOT, or when `RPF.DataGridEnumDynamicCodeFallbackEnabled` is set to `false`, register each exact enum used by those columns before they are generated with `RPF.DataGridEnumValuesRegistration<MyEnum>.Register()`. The registration creates a fresh typed enum array in runtime order. Missing registrations fail explicitly. This covers enum-value creation only; it does not establish Native AOT support for the full DataGrid or application.

## Consumer documentation

- [Text change event data and current control payloads](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/text-change-events.md)
- [ResourceDictionaryInfo](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/resource-dictionary-info.md)
- [CalendarDateChangedEventArgs passive carrier and producer boundary](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/calendar-date-changed-event-args.md)
- [CollectionViewRegisteringEventArgs passive carrier and producer boundary](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/collection-view-registering-event-args.md)
- [InkCanvasSelectionEditingEventArgs passive carrier and producer boundary](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/ink-canvas-selection-editing-event.md)

- [Resource expression conversion to DynamicResourceExtension](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/resource-reference-expression-converter.md)
- [Internal accepted property-storage boundary](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/accepted-property-storage.md)
- [HeaderedContentControl layout overrides](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/guides/headered-content-layout-dispatch.md)
- [Computed header state and callback reentry](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/guides/headered-content-computed-flag.md)
- [Explicit-source OneTime bindings on nonvisual targets](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/nonvisual-one-time-bindings.md)
- [Explicit-source OneWay bindings on nonvisual targets](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/nonvisual-oneway-binding.md)
- [HeaderedItemsControl layout overrides](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/headered-items-control-layout-dispatch.md)
- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/control-compatibility.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

## Ink-canvas selection-editing event data

`System.Windows.Controls.InkCanvasSelectionEditingEventArgs` retains the original and proposed `Rect` values supplied by its internal constructor. `OldRectangle` is getter-only, `NewRectangle` remains mutable, and inherited `Cancel` state changes independently; `InkCanvasSelectionEditingEventHandler` supplies the nullable-oblivious typed delegate. Strict source and package builds complete with zero warnings and errors on .NET 8–11; four source callers, four package callers, the official-reference-compiled caller, 6/6 focused .NET 10 tests, 7/7 executable lines with zero branch points, exact WPF 10.0.13 public metadata, and exact runtime storage IL pass on technical commit `ccfcefd0`. RPF supplies no `InkCanvas`, selection engine, event producer, input pipeline, rendering, or routed-event behavior. See the [consumer guide](../../docs/ink-canvas-selection-editing-event.md), [dated validation dossier](../../docs/validation/ink-canvas-selection-editing-event-2026-10-20/README.md), and machine-readable manifest.


[Initializing-new-item callbacks](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/ready-delegate-contracts.md) provide `System.Windows.Controls.InitializingNewItemEventHandler` with the existing event-args payload. The linked managed evidence covers sender/item/argument identity and multicast behavior; it does not establish DataGrid item creation or event production.
