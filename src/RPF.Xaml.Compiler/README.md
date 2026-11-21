# RPF.Xaml.Compiler

The first-party XAML compiler used by the Reactive Presentation Foundation SDK.

This executable is bundled in `RPF.Sdk`; applications should select that SDK rather than reference the compiler as a runtime dependency. It converts the supported XAML subset into C# during portable builds and reports unsupported constructs during compilation. Windows builds using Microsoft WPF retain Microsoft's XAML toolchain.

Portable compilation runs on .NET 10, independently of the application's target framework. Full WPF XAML and BAML compatibility remains in development. See the [consumer guide](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md) for SDK resolution, supported features and build options.

The compiler is independently implemented in C#. Its package metadata uses the canonical RPF icon and repository MIT LICENSE.

`Image.Source` supports the space-delimited `{ColorConvertedBitmap image source-profile destination-profile}` form, including a presentation-namespace prefix, the full `ColorConvertedBitmapExtension` name, and the canonical `clr-namespace:System.Windows;assembly=PresentationFramework` mapping. Generated code supplies an application-package URI based on the compiled page's logical path and assembly, so relative image and profile paths use the page's resource context. Other targets, CLR namespace spellings and markup forms remain unsupported or unverified. The gallery demonstrates both namespace forms with application content files.

Keyed `ImageBrush` resources support that same color-converted form or a nonempty URI literal on `ImageSource`. Literal `Opacity`, `Stretch`, `TileMode`, `Viewport`, `ViewportUnits`, `Viewbox`, `ViewboxUnits`, `AlignmentX` and `AlignmentY` are supported; the enum properties accept case-insensitive names and defined numeric values. URI literals resolve against the compiled page and create a `BitmapFrame`, while rectangle literals are parsed during initialization. Other image-source markup forms, brush properties and property elements are not yet supported by this resource compiler. The inspection gallery applies converted, URI-based and tiled resources to a visible swatch.

An `ImageBrush` with the same supported attributes can also appear inline in `Border.Background`, `Border.BorderBrush`, `Grid.Background`, `StackPanel.Background`, `Button.Background` or `Button.BorderBrush`. Generated template content uses template value storage. The Fedora showcase checks local override and restoration for both `Border` template brush properties, and renders the `Grid` and `Button` forms outside templates. Windows runtime and inline brush properties on other owners remain unverified or unsupported.

Command attributes on supported controls, `CommandBinding` and `KeyBinding` accept unqualified command names and namespace-qualified owner/member names, as well as `x:Static`. Generated code calls the additive `RPF.CompiledCommandResolver`, which uses `CommandConverter` and registers the resolved owner's public static metadata for registered-only lookup. Key bindings are populated through their properties, allowing empty or omitted commands and unmodified keys. Unknown owner types must be resolvable at build time; exception wrapping has not been established as equivalent to WPF.

See [generated Resources population](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/xaml-resources-initialization.md) for dictionary capture, initialization and live template lookup behavior.

The grouping grammar supports keyed `GroupStyle`, header templates and selectors, header string formats, container styles and selectors, `HidesIfEmpty`, ordered `ItemsControl.GroupStyle` property elements (inline styles or `StaticResource ResourceKey` objects), and `GroupStyleSelector` attributes supplied by `x:Static` or a static delegate resource. Delegates cannot be constructed by a property element or used with `DynamicResource`.

`CollectionViewSource` resources support `Source="{StaticResource Rows}"`, `Source="{Binding ...}"`, `Culture`, a named `Filter` handler, and ordered `SortDescriptions` and `GroupDescriptions`. Sort descriptions use a CLR namespace mapping for `System.ComponentModel.SortDescription`; group descriptions use `PropertyGroupDescription`, optional resource converters, `StringComparison`, `CustomSort`, ordered sort descriptions and `x:String` explicit `GroupNames`. Direct source/configuration writes and generated `BindingOperations.SetBinding` calls occur inside the existing balanced `ISupportInitialize` lifecycle.

`Binding Source="{StaticResource ViewSource}"` and its markup form resolve ordinary resource sources. At run time, a `CollectionViewSource` binding source supplies its `View` by default, including sources found through merged or external dictionaries, and observes replacement views after the source changes. Set `BindsDirectlyToSource=True` when the binding must instead address the `CollectionViewSource` object itself. The compiler preserves declared property paths; portable binding implements WPF's dot/slash drill-in semantics, including `/`, `/Title`, and nested current-item paths.

`Binding` markup and object attributes accept `FallbackValue` and `TargetNullValue` as string literals, escaped brace literals (`{}{literal}`), `StaticResource` references and namespace-qualified `x:Null`. Policy values remain objects so the runtime binding engine can convert them for the target property. Quoted option values retain commas and equals signs; quoted string indexers in ordinary and compiled bindings also retain those delimiters.

Ordinary `Binding` markup and object attributes also accept a non-negative `Delay` in milliseconds and the Boolean `IsAsync`, `NotifyOnSourceUpdated` and `NotifyOnTargetUpdated` options. Delay coalesces property-changed source updates; the notification options request the corresponding routed transfer events.

`MultiBinding` object attributes also accept a non-negative `Delay` in milliseconds for coalesced property-changed source updates.

`Binding` markup and object attributes accept an `XPath` expression. An omitted CLR path is preserved separately from an explicitly empty path, so the runtime can choose the corresponding XML value. XML provider and XPath behavior remain under development.

Unsupported declarative forms receive source-located diagnostics. `ItemsPanelTemplate`, `GroupStyle.Panel`, `GroupStyle.AlternationCount`, arbitrary group-name object values and custom group-description resource subclasses remain outside this bounded grammar. Group alternation is portable compatibility work rather than a Windows-only limitation. See the [dashboard collection-view workspace](../../samples/OperationsDashboard/CollectionViews/README.md), [platform receipt routes](../../validation/CollectionViewWorkspaceSample/README.md), and [four-route evidence](../../docs/validation/collection-view-master-detail-2026-10-19/README.md).
