# Controls, XAML, bindings, resources and templates

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/rpf-logo-light.png">
  <img alt="RPF logo" src="../../assets/branding/rpf-logo-light.png" width="160">
</picture>

[Home](../../README.md) · [Guide index](README.md) · [API and examples](api-and-examples.md)

## Implemented UI features

The table describes the portable preview. Native Windows builds retain Microsoft WPF's implementation.

| Area | Implemented behavior and examples | Limits/source |
| --- | --- | --- |
| Application and XAML | `App.xaml`, `x:Class`, `x:Name`, `InitializeComponent`, `StartupUri`, event hookups, CLR namespace types, generated resource factories | [Compiler](../../src/RPF.Xaml.Compiler/Compiler.cs); portable compilation uses evaluated `Page`/`ApplicationDefinition` items, preserving removals, updates and linked resource paths; see [XAML inputs](../sdk-xaml-inputs.md) |
| Controls and containers | `Window`, layout panels, `Decorator`, `Border`, text and button controls, content controls, `ItemsControl`, range controls, headered controls, `ComboBox`, `ScrollViewer`, `RichTextBox`, `Image` and `Separator` | Exact [compiler type subset](../../src/RPF.Xaml.Compiler/XamlTypes.cs); ItemsControl is a nonselecting base and does not virtualize; the guarded ProgressBar feature overlay on base commit `f56d8fde` provides partial indeterminate feedback for default horizontal and vertical tracks while preserving `Value`; see the [ProgressBar guide and scoped evidence](../progressbar.md) |
| Layout and drawing | Measure/arrange, margins, padding, alignment, nested offsets, ordered panel child insertion/replacement, solid colors/brushes, rectangles, text, opacity and reactive `ClipToBounds` | [PresentationFramework](../../src/RPF.PresentationFramework), [Skia renderer](../../src/RPF.Wpf.Skia); invalid child replacements preserve the existing visual; full WPF layout/rendering parity is incomplete |
| Resources | Element/ancestor/application lookup, merged dictionaries, relative/component dictionary URIs, StaticResource and DynamicResource replacement | [Resource compiler](../../src/RPF.Xaml.Compiler/ResourceEmitter.cs), [CompatibilityControls themes](../../samples/CompatibilityControls/Themes) |
| Styles | Explicit and implicit styles, WPF-shaped setter collections, automatic sealing, property/data triggers and multi-condition variants | [Setter guide](../style-setters.md); local values outrank template/style layers, not the full WPF precedence model |
| Templates | ControlTemplate, DataTemplate, TemplateBinding, ContentPresenter, named template trigger targets | [Dashboard gallery](../../samples/OperationsDashboard/OperationsDashboard.App/ControlGallery/MainWindow.xaml); no arbitrary markup-extension support; the [`XData` API guide](../xdata.md) covers its public data contract and XML reader, not portable `x:XData` parser integration |
| Binding | BindingBase/BindingExpressionBase hierarchy, markup services, DataContext, INPC updates, nested paths, source-object binding, TwoWay, OneWay, OneTime, OneWayToSource, Default; source updates, converters and bounded C# fallback/null/format policies | [Binding](../../src/RPF.PresentationFramework/Binding.cs), [current contract limits](../validation/setbinding-current/README.md), [markup parser](../../src/RPF.Xaml.Compiler/BindingMarkupParser.cs); supported markup options listed below |
| Collections | Observable item updates, item templates, nested ItemsControl and reusable UserControls | [Dashboard task board](../../samples/OperationsDashboard/README.md) filters application collections; the [collection-view workspace](../../samples/OperationsDashboard/CollectionViews/README.md) exercises filtering, sorting, currency and grouping within its documented limits |
| Lifetime and layout | Loaded/Unloaded events, multiwindow shutdown policies and ownership, Visibility, content Padding and read-only dependency properties | [OperationsDashboard](../../samples/OperationsDashboard); native ownership/activation and general tunneling routes remain incomplete |
| Framework initialization | [`ISupportInitialize`, `Initialized`, retained attachment/layout completion and scoped ambient resources](../framework-initialization.md) | Partial portable contract; [guarded managed validation](../validation/framework-initialization/README.md) records 4,902 passing cases, with separately scoped [allocation observations](../framework-initialization-final-allocation.md) and native clock/CPU raster checks. |
| Headers and selection | Header templates/selectors/formatting, directional expansion and named radio groups | [Control catalog](../control-compatibility.md); anonymous radio grouping currently uses the visual parent |
| Lists and tabs | `ListBox`/`ListBoxItem` single, multiple and extended selection; `TabControl`/`TabItem` selected-content presentation, four header placements and keyboard/pointer navigation | [Live dashboard catalog](../../samples/OperationsDashboard) with selection, live item updates, tab content and separator probes; eager containers, no list virtualization/automatic scrolling or tab multirow overflow; [scoped contracts](../control-compatibility.md) |
| Input | Routed click/checkbox events, pointer hit testing, key events, committed Unicode text, focus traversal, TextBox selection/insertion/deletion | [Input host](../../src/RPF.Platform/WindowInputDispatcher.cs); incomplete clipboard, undo, wrapping, IME and text-layout parity |
| Reactive integration | Effective-property streams, portable routed-event streams, core property storage, dispatcher sequencers | [RPF.Reactive](../../src/RPF.Reactive), [RPF.Core](../../src/RPF.Core); preserve UI thread ownership |
| Headless rendering | Render PNG frames from composable frame rectangles without a window | [Reactive frame workspace](../../samples/OperationsDashboard/README.md), [headless fixture](../../validation/ReactiveFrame), [rendering notes](../rendering-options.md) |
| Existing WPF binaries | Isolated loading, compatible identities/type forwarding, supported BAML hydration and connections | [Compatibility architecture](../architecture-and-compatibility.md); fixture coverage, not arbitrary assembly parity |

The XAML compiler also recognizes `Application`, `ResourceDictionary`, `Style`, `Setter` and `DataTemplate`, with specialized handling for trigger/property elements. The larger [WPF control inventory](../wpf-control-compatibility.json) records the upstream surface; listed names alone do not mean the portable engine implements them.



### Bindings, resources and templates in practice

Keep ordinary INPC view models and observable collections. A TextBox can update the source as text changes:

```xml
<TextBox Text="{Binding Draft, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}" />
<TextBlock Text="{Binding Draft}" />
```

The portable Binding markup parser accepts `Path` (or a positional path), `Mode`, `UpdateSourceTrigger`, `RelativeSource`, `Converter` and `ConverterParameter`. `UpdateSourceTrigger` supports `Default`, `PropertyChanged`, `LostFocus` and `Explicit`. Relative sources support `Self`, `TemplatedParent`, `PreviousData` and `FindAncestor`, including `AncestorType={x:Type Border}` and `AncestorLevel`; see the [relative-source guide](../relative-source.md). Converters must use `{StaticResource Key}`, and converter parameters are string literals. The C# Binding object additionally exposes `Source`, `ConverterCulture` and the common base `FallbackValue`, `TargetNullValue` and `StringFormat` options; their presence does not imply matching markup options. Unsupported options produce diagnostics.

Use a merged dictionary for shared themes and a component URI for library resources:

```xml
<ResourceDictionary>
  <ResourceDictionary.MergedDictionaries>
    <ResourceDictionary Source="/CompatibilityControls;component/Themes/Colors.xaml" />
  </ResourceDictionary.MergedDictionaries>
</ResourceDictionary>
```

The [gallery XAML](../../samples/OperationsDashboard/OperationsDashboard.App/ControlGallery/MainWindow.xaml) provides complete implicit/explicit styles, focus triggers, TemplateBinding and a named template target. The [task board](../../samples/OperationsDashboard/OperationsDashboard.App/TaskBoard/MainWindow.xaml) adds converter resources and nested item templates. Prefer these complete source examples when migrating a feature, then verify your application's behavior on each backend.

For default `ContentControl` presentation, a `DataTemplate` using `VisualTree`, runtime-deferred XAML, or portable compiled XAML is applied by a `ContentPresenter`. Elements created by that template receive the presenter as their `TemplatedParent`.

RPF also provides the additive C# `DataTemplate.Factory` property; WPF does not expose this property. Its delegate receives the content item and must return a non-null, unowned `FrameworkElement`; RPF assigns the item to the returned root's `DataContext`. When a manually supplied factory template provides a `ContentControl`'s initial default presentation, RPF attaches the returned root directly. An existing presenter can remain in use after a template change, so applications should not rely on a fixed visual parent when switching templates. Use WPF-style templates for source shared with WPF.

Portable compiled XAML registers generated data and control templates through the compiler-facing `System.Windows.Markup.CompiledTemplate.SetFactory` service. This service is an additive RPF API, not part of WPF. Before a template is sealed, assigning its `Factory` property replaces its generated registration with the manually supplied factory.

### Control and event options

StackPanel supports horizontal or vertical orientation. Border supports padding, thickness, solid brushes and uniform corner radii; nonuniform corner radii throw rather than silently matching WPF. TextBox exposes `Text`, `IsReadOnly`, `AcceptsReturn`, `AcceptsTab`, `MaxLength`, `CharacterCasing`, caret/selection offsets and selected text. [CharacterCasing](../textbox-character-casing.md) applies Normal, Lower or Upper to committed user input while preserving programmatic text. CheckBox supports checked, unchecked and indeterminate state. Common supported scalar attributes include width/height, margin, alignment, font size, opacity and enabled state; these are a subset of the WPF property surface.

The portable attribute compiler recognizes event hookups for `Click`, `KeyDown`, `KeyUp`, `TextInput`, `TextChanged`, `LostFocus`, `GotFocus`, `Checked`, `Unchecked` and `Indeterminate`. Event declarations preserve WPF names and delegate contracts where implemented; that does not mean every native WPF event has portable input behavior. See [attribute/event support](../../src/RPF.Xaml.Compiler/AttributeEmitter.cs) and the individual [control implementations](../../src/RPF.PresentationFramework).

### Text and fonts

Portable rendering uses CPU Skia frames with bounded, grapheme-aware font fallback shared by measurement and drawing. On Ubuntu, install `fonts-dejavu-core` and `fonts-dejavu-extra` for regular, bold, italic and bold-italic text, plus the Noto fallback fonts described in [text and documents](text-and-documents.md). Set the matching `RPF_FONT_*_PATH` variables when supplying font files directly. Characters absent from the installed fonts can still display missing-glyph boxes. Complete Unicode coverage and WPF text-metric parity remain further work.

## Runtime XAML node pipelines

For managed runtime node processing, use the [object writer](../xaml-object-writer.md) to construct graphs, [XAML services](../xaml-services.md) for Parse/Load/Save/Transform, and the [XML writer](../xaml-xml-writer.md) to serialize nodes, including the recorded markup-extension forms. These APIs have [bounded actual-product validation](../validation/xaml-object-writer-services-2026-10-17/README.md); their presence does not expand the portable compiler's supported markup or establish arbitrary WPF graph support.

## Runtime binding and compiled XAML

Portable XAML is compiled into generated C# initialization code. A `{Binding ...}` expression still creates a runtime binding with source subscriptions and property transfer; this does not provide typed compiled bindings. The optional portable `x:Bind` and `x:DataType` extension provides typed compiled bindings within its documented scope; see [compiled bindings](../compiled-bindings.md) and its sample. Ordinary WPF bindings remain available.

For shared themes, retain WPF resource keys and component URIs; for custom controls, see [Control layout overrides](../control-layout-dispatch.md), [Decorator content](../decorator-content.md), [logical content ownership](../content-logical-ownership.md), [style setters](../style-setters.md), [template parents](../templated-parent.md) and [resource hooks](../resource-dictionary-value-hooks.md). [Scoped compatibility evidence](compatibility-evidence.md) maps the remaining property, markup, event and lifetime contracts without implying full WPF parity.

### Duplicate Binding assignments and nested converter resources

A supported Binding property element cannot assign the same dependency property as an attribute or another sibling property element. For example, `Grid.Row="1"` together with `<Grid.Row><Binding Path="Row" /></Grid.Row>` produces `RPF1001` at the conflicting Binding property element, preserving the source file, line and column. Detection uses the declared owner and dependency-property identity. Distinct properties such as `TextBox.Text` and `TextSearch.Text`, or TextBox and ScrollViewer scrollbar policies, remain distinct. Framework `ToolTip` and `ToolTipService.ToolTip` share an identity; the resolved ScrollViewer type also shares its three instance scrollbar-policy identities with the corresponding ScrollViewer attached forms. An application's own ToolTip property remains independent. This adds no attached owner or property support.

For a dependency-property object element such as `<TextBlock.Visibility><Binding Path="IsEnabled" RelativeSource="{RelativeSource Self}" Converter="{StaticResource VisibilityConverter}" /></TextBlock.Visibility>`, the converter uses the nearest lexical resources during generated initialization. A same-key `Grid` resource shadows the enclosing `UserControl` resource; without that key on the `Grid`, lookup falls back to the `UserControl`. The compiler groups the complete conditional lookup before casting it to `IValueConverter`, avoiding a generated C# cast applied to the Boolean condition.

The [compiler follow-up evidence](../validation/binding-compiler-followups-2026-10-18/README.md) records 50 passing attached-assignment cases and two passing generated-consumer compile-and-execute cases for root fallback and intermediate-scope shadowing. The latter verify converter identity, initial `Collapsed` visibility and an update to `Visible`. These portable checks do not extend the supported Binding option set or add `<Binding.Converter>` child-property syntax.

### Default binding conversion and static Parse

When no application converter is supplied, forward string conversion to a nonprimitive custom type now tries a compatible public static `Parse` method before its `TypeConverter`, matching the existing reverse-transfer order. For a type whose `Parse("alpha")` produces `parse:alpha` and whose converter produces `converter:alpha`, forward binding previously selected `converter:alpha`; the corrected path selects `parse:alpha`.

The preferred overload order is `Parse(string, NumberStyles, IFormatProvider)`, `Parse(string, IFormatProvider)`, then `Parse(string)`. The richest overload receives `NumberStyles.Any` and the binding culture. If the selected reflected invocation throws, conversion falls back directly to the existing TypeConverter path; it does not try shorter Parse overloads. A type without an applicable Parse method still uses its converter. Primitive pairs owned by `System.Convert` retain forward `ChangeType` and reverse Parse-before-`ChangeType` behavior, including their different handling of grouped integer text.

The focused correction packet separates the six new binding cases, pinned upstream source and measured focused verification from the earlier four-host validation receipts. This correction adds no markup option or public API.
