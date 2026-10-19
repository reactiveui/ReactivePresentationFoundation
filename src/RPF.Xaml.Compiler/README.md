# RPF.Xaml.Compiler

The first-party XAML compiler used by the Reactive Presentation Foundation SDK.

This executable is bundled in `RPF.Sdk`; applications should select that SDK rather than reference the compiler as a runtime dependency. It converts the supported XAML subset into C# during portable builds and reports unsupported constructs during compilation. Windows builds using Microsoft WPF retain Microsoft's XAML toolchain.

Portable compilation runs on .NET 10, independently of the application's target framework. Full WPF XAML and BAML compatibility remains in development. See the [consumer guide](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md) for SDK resolution, supported features and build options.

The compiler is independently implemented in C#. Its package metadata uses the canonical RPF icon and repository MIT LICENSE.

See [generated Resources population](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/xaml-resources-initialization.md) for dictionary capture, initialization and live template lookup behavior.

The grouping grammar supports keyed `GroupStyle`, header templates and selectors, header string formats, container styles and selectors, `HidesIfEmpty`, ordered `ItemsControl.GroupStyle` property elements (inline styles or `StaticResource ResourceKey` objects), and `GroupStyleSelector` attributes supplied by `x:Static` or a static delegate resource. Delegates cannot be constructed by a property element or used with `DynamicResource`.

`CollectionViewSource` resources support `Source="{StaticResource Rows}"`, `Culture`, a named `Filter` handler, and ordered `SortDescriptions` and `GroupDescriptions`. Sort descriptions use a CLR namespace mapping for `System.ComponentModel.SortDescription`; group descriptions use `PropertyGroupDescription`, optional resource converters, `StringComparison`, `CustomSort`, ordered sort descriptions and `x:String` explicit `GroupNames`. Source and configuration writes occur inside the existing balanced `ISupportInitialize` lifecycle.

`Binding Source="{StaticResource ViewSource}"` and its markup form resolve ordinary resource sources. For a lexically declared `CollectionViewSource`, generated binding paths observe `View` (or `View.<original path>`) on the source object, preserving updates when application code assigns or replaces its source after initialization. Resources in merged or external dictionaries are not statically classified; use an explicit `Path=View` for those collection-view sources. Runtime type substitution for arbitrary external resource values remains a gap.

Unsupported declarative forms receive source-located diagnostics. `ItemsPanelTemplate`, `GroupStyle.Panel`, `GroupStyle.AlternationCount`, bound `CollectionViewSource.Source`, arbitrary group-name object values and custom group-description resource subclasses remain outside this bounded grammar. Group alternation is portable compatibility work rather than a Windows-only limitation. See the [shared grouping sample](../../samples/CollectionViewWorkspaceSample/README.md) and [platform receipt routes](../../validation/CollectionViewWorkspaceSample/README.md).
