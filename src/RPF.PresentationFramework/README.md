# RPF.PresentationFramework

Portable application, window, control, layout, binding, style and template implementation.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Use `RPF.Sdk` with `<UseWPF>true</UseWPF>` so XAML compilation and runtime references are selected together. Application code continues to use `System.Windows` and `System.Windows.Controls`.

Add `<PackageReference Include="RPF.PresentationFramework" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

The assembly is `PresentationFramework.dll`. Portable controls, binding and templates implement a defined subset. Validate external controls and review unsupported-feature diagnostics before deployment.

## Consumer documentation

- [Text change event data and current control payloads](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/text-change-events.md)
- [ResourceDictionaryInfo](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/resource-dictionary-info.md)
- [CalendarDateChangedEventArgs passive carrier and producer boundary](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/calendar-date-changed-event-args.md)
- [CollectionViewRegisteringEventArgs passive carrier and producer boundary](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/collection-view-registering-event-args.md)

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


[Initializing-new-item callbacks](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/ready-delegate-contracts.md) provide `System.Windows.Controls.InitializingNewItemEventHandler` with the existing event-args payload. The linked managed evidence covers sender/item/argument identity and multicast behavior; it does not establish DataGrid item creation or event production.
