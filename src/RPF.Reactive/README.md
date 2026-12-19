# RPF.Reactive

Observable dependency-property and dispatcher adapters for portable RPF and native Microsoft WPF.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Add this package to a ReactiveUI.RPF.Sdk application or library and import `RPF.Reactive`. `ObserveValue` emits the current effective dependency-property value followed by changes. Keep subscription disposal and UI access on the owning dispatcher.

The package also generates a typed observable for every public dependency property and event of the WPF assemblies, as extension members in the namespace of the observed type: `border.ObserveOpacity()`, `Grid.ObserveRow(button)`, `toggle.ObserveChecked()` and `Mouse.ObserveMouseDown(element)`. They are built at compile time on ReactiveUI.Primitives without reflection, so they are safe for trimming and Native AOT. See [reactive programming](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/consumer/reactive-programming.md).

Handlers that take arguments by reference, return a value or have more than two parameters are observed as a tuple of their argument values, such as `ComponentDispatcher.ObserveThreadFilterMessage()` and `host.ObserveMessageHook()`; observing never handles the message. Events of interfaces are extension members on the interface, such as `inputElement.ObserveKeyDown()` on `IInputElement`. The ribbon has its observables in `RPF.Reactive.Ribbon`, and each theme assembly in its own `RPF.Reactive.Themes.*` package, because the theme assemblies declare the same type names.

## Coverage

The public WPF 11.0.1 reference assemblies and the native Windows assets of `RPF.Reactive`, `RPF.Reactive.Ribbon` and the six `RPF.Reactive.Themes.*` packages, compared member by member:

| WPF assembly | Dependency properties | Routed events | Instance CLR events | Static CLR events | Interface events |
|---|---|---|---|---|---|
| WindowsBase | 2 of 2 | 0 | 16 of 16 | 5 of 5 | 2 of 2 |
| PresentationCore | 543 of 543 | 312 of 312 | 339 of 339 | 6 of 6 | 49 of 49 |
| PresentationFramework | 1002 of 1002 | 82 of 82 | 204 of 204 | 8 of 8 | 0 |
| System.Xaml | 0 | 0 | 0 | 0 | 1 of 1 |
| ReachFramework | 0 | 0 | 5 of 5 | 0 | 0 |
| System.Printing | 0 | 0 | 4 of 4 | 0 | 0 |
| System.Windows.Input.Manipulations | 0 | 0 | 5 of 5 | 0 | 0 |
| System.Windows.Controls.Ribbon | 439 of 439 | 11 of 11 | 8 of 8 | 0 | 0 |
| PresentationFramework.Aero, Aero2, AeroLite, Classic, Luna, Royale | 144 of 144 | 0 | 0 | 0 | 0 |
| Total | 2130 of 2130 | 405 of 405 | 581 of 581 | 19 of 19 | 52 of 52 |

A routed event counts as covered by the observable of its CLR accessor or of its attached `Add*Handler` method. An event that overrides a base event, such as the events of `XpsDocumentWriter`, has its own observable on Windows. The portable assets cover every member of the same assemblies of RPF (2128 dependency properties, because RPF's `ContentPresenter` does not yet declare the four `Content*Property` fields that WPF declares). The first-stage RPF `System.Printing` that the portable assets compile against does not declare `XpsDocumentWriter`, which comes with the second-stage assembly; on portable RPF its events are observed through the `SerializerWriter` observables. The test `GeneratedObservableCoverageTests` checks this coverage on every build.

Add `<PackageReference Include="RPF.Reactive" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with ReactiveUI.RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

Portable and Windows-specific assets cover .NET 10 and 11. The Windows assets use Microsoft WPF; portable assets use the RPF presentation engine. Select the asset matching the application's backend.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

Verified on Linux. Not verified on Windows or macOS.
