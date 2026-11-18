# Compiled bindings

RPF provides opt-in `{x:Bind ...}` bindings. Existing `{Binding ...}` markup keeps its WPF behavior and public API. Compiled bindings are an RPF extension and require the portable backend.

```xml
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:local="clr-namespace:MyApp"
        x:Class="MyApp.MainWindow" x:DataType="local:Workspace">
    <StackPanel>
        <TextBox Text="{x:Bind Name}" />
        <TextBlock Text="{x:Bind Address.City, FallbackValue=No city}" />
    </StackPanel>
</Window>
```

`x:DataType` declares the expected DataContext type. It must name an accessible reference type; it does not create an instance or assign DataContext. The compiler checks paths against application sources and referenced assemblies and emits direct C# accessors. Changing DataContext replaces the expression's source and subscriptions.

## Paths and notifications

Paths support accessible instance properties and fields, nested members, and constant integer or string indexers, such as `People[0].Name` and `PeopleByKey['active'].Name`. Missing or null intermediate objects and missing collection entries produce an unavailable value, allowing `FallbackValue` to apply. A null leaf value uses `TargetNullValue` when supplied.

Observable models should implement `INotifyPropertyChanged`. Raise the affected property name, or an empty/null name to invalidate all properties. Indexer owners can notify with `Item[]` and observable collections can use `INotifyCollectionChanged`. Intermediate replacements rebuild the path's subscriptions. Ordinary fields can be read directly but cannot independently report edits.

Each `DataTemplate` or `ControlTemplate` must declare its own `x:DataType`; it does not inherit the surrounding view's source type. Each instantiated target owns its own binding expression and subscriptions.

## Direction and source updates

The defaults follow WPF dependency-property metadata. `Mode=Default` resolves to TwoWay for properties with `BindsTwoWayByDefault`, and OneWay otherwise. `UpdateSourceTrigger=Default` resolves against the target metadata. For example, `TextBox.Text` writes back on LostFocus unless another trigger is selected.

Supported modes are `Default`, `OneWay`, `TwoWay`, `OneTime`, and `OneWayToSource`. Supported triggers are `Default`, `PropertyChanged`, `LostFocus`, and `Explicit`. An explicit trigger requires calling the target's binding expression `UpdateSource()` method. A mode requiring source writes rejects a read-only path. `OneTime` does not subscribe to source property changes.

`OneWayToSource` preserves the initial target value and writes it to the source. Subsequent source notifications do not overwrite it or trigger another source write. This follows WPF's direction flags and conditional path subscriptions in [BindingExpressionBase](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/BindingExpressionBase.cs) and [PropertyPathWorker](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Data/PropertyPathWorker.cs).

```xml
<TextBox Text="{x:Bind Name, UpdateSourceTrigger=PropertyChanged}" />
<TextBlock Text="{x:Bind SessionLabel, Mode=OneTime}" />
```

An explicit `Source={StaticResource MyModel}` overrides DataContext; `Source={x:Null}` selects an explicitly null source. The lexical `x:DataType` still declares the expected type. Converters use `Converter={StaticResource MyConverter}` with optional `ConverterParameter` and `ConverterCulture`. `FallbackValue`, `TargetNullValue`, and `StringFormat` share the framework binding value policies. Value options accept literals, StaticResource and x:Null where applicable.

Targets can be dependency properties on controls, framework content elements such as `Run`, and other dependency objects such as brushes. Nonvisual objects use their framework mentor's DataContext unless an explicit Source is supplied. A Freezable shared by different owners follows WPF's ambiguous inheritance-context rules; use an explicit Source when a shared resource needs an unambiguous model.

```xml
<Border>
    <Border.Background>
        <SolidColorBrush Color="{x:Bind Accent}" />
    </Border.Background>
    <TextBlock><Run Text="Name: " /><Run Text="{x:Bind Name}" /></TextBlock>
</Border>
```

Each nonvisual target owns its subscriptions and transfer state. Removing or replacing its binding detaches the exact listeners. Freezable `Clone()` creates an independent expression; `CloneCurrentValue()` snapshots the current value. An active binding prevents freezing. Template instances construct separate objects and expressions, including nonvisual children. Resource options resolve through the lexical resource dictionary or the attached object's framework scope.

`TextBlock.Inlines` maintains logical ownership and projects live inline text into `Text`. Layout also captures effective inline font family, weight, style, stretch, size and foreground rather than applying one uniform appearance to the projection. Equal adjacent ranges coalesce for whole-range measurement, and wrapping uses grapheme boundaries across run boundaries. Mixed-size fragments share a measured baseline. The portable backend contract `RPF.Media.ITextBaselineProvider` supplies the canonical `FormattedText.Baseline`; Skia uses the shaped layout's ascent. Legacy measurement backends without that contract use their measured bottom edge and cannot establish WPF baseline equivalence.

Embedded `InlineUIContainer.Child` elements have their actual logical container as parent and use lazily materialized `ContainerVisual` islands for visual hosting. TextBlock measures, positions and paints those children with the surrounding text. Replacement and removal retire old ownership, and callback revisions prevent obsolete measurement results from replacing newer content. The insertion-position constructor uses the existing document insertion operation. The new `InlineCollection.FirstInline` and `LastInline` properties expose the collection endpoints without forcing a text projection; `Add(UIElement)` creates the implicit inline container in WPF's insertion order. Editor history captures non-owning embedded-element identities, retains live elements across unrelated text edits and recreates deleted elements through XAML when undoing a deletion.

The island dependency also adds real `ContainerVisual` and `VisualCollection` contracts, including empty collection slots, actual visual-parent transitions, enumeration invalidation, retained resources, transforms, clips, opacity and opacity masks. DrawingVisual now inherits that container contract, with canonical protected point/geometry hit-test methods and transformed child traversal; see the [scoped API and native geometry receipt](compatibility-receipts/drawingvisual211/README.md). The abstract `Effect` foundation includes WPF's frozen implicit-input marker and clone/mapping contract; this does not implement concrete modern shader effects.

TextBlock.Background now paints the full host content area, while effective inline backgrounds paint positive-advance glyph rectangles relative to each run's baseline. Nearest span backgrounds, inner overrides, mixed-size wrapping, live changes and callback reentry have command/pixel coverage in the [background receipt](compatibility-receipts/inline200/background212.md). Host fill stays separate from character formatting.

TextBlock and nested inline decorations now render in scope order, preserving defining-scope foregrounds and explicit pens. Font-recommended placement uses typed backend metrics and ideal-unit quantization. Non-generic InlineCollection additions wrap strings and UI elements. See the [decoration and collection receipt](compatibility-receipts/decorations215/README.md) for 2,429 selected passing cases, raster assertions and the scoped JIT/native probe.

Inline.BaselineAlignment now positions glyphs, backgrounds, decorations and embedded controls using WPF's automatic-line ascent/descent rules. Explicit Baseline values reset enclosing span scopes, including equal-default current values and bindings. See the [baseline receipt](compatibility-receipts/decorations215/baseline-alignment.md) for 47 new layout cases, the 2490-case selected regression cohort and JIT/native probe evidence.

TextBlock text effects now partition glyph runs at symbol-aware boundaries and apply foreground, transforms and clips in collection order. Effects remain scoped to the actual text leaf and glyph pass. See the [text-effect receipt](compatibility-receipts/decorations215/effects233/README.md) for 34 new unit cases, five independent pixel comparisons, 2529 selected passing regressions and the JIT/native probe.

The `textblock-inline-formatting` task remains partial. RichTextBox text effects and explicit line-height support still need rendering work. Full WPF TextFormatter shaping, bidirectional text, Unicode line-breaking, matched-font decoration placement and trailing-whitespace background equivalence are not established by the portable range formatter. Intermediate physical-island cleanup timing during a Child replacement also needs a WPF runtime oracle; lazy creation and fresh replacement islands follow the pinned source. See [WPF TextBlock](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextBlock.cs), [InlineUIContainer](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/InlineUIContainer.cs) and the [scoped Linux validation receipt](compatibility-receipts/inline200/README.md). These additions do not establish complete WPF or Native AOT parity.

Unknown options and unsupported path syntax produce build errors instead of falling back to reflective binding. Function calls, arbitrary C# expressions and WinUI's complete x:Bind language are outside this path-binding grammar.

## Native AOT

The generated getters, setters and notification routes use typed C# delegates. The Core binding engine is designed for trimming and Native AOT; Roslyn is a build-time compiler dependency, not a generated application's binding dependency. Scalar conversion uses known managed types rather than reflective property discovery.

This does not establish Native AOT support for every WPF-compatible application or the entire presentation stack. Existing runtime-XAML and backend restrictions still apply. Keep ordinary WPF bindings when their dynamic behavior is required; SDK-only migration does not require replacing them with this extension.

See [the sample](../samples/OperationsDashboard/CompiledBindings/README.md) for editable and read-only paths, source replacement, templates and update triggers. Validation evidence is recorded with the tested implementation commits.

## Foundation validation on 23 October 2026

The control-target foundation in commit `de6df97b` was checked with the pinned .NET 11 RC2 SDK and .NET 10/11 runtimes:

| Check | Result |
| --- | --- |
| Parallel full solution Release build in fresh artifact output | Zero warnings/errors |
| Core TUnit suite, managed .NET 10 and 11 | 51 passed per target |
| Presentation TUnit suite, .NET 10 and 11 | 4,001 passed per target; one existing native-dialog opt-in skip |
| WindowsBase TUnit suite, .NET 10 and 11 | 776 passed per target |
| Skia TUnit suite, .NET 10 and 11 | 363 passed per target |
| Agent work-queue TUnit cohort, .NET 10 and 11 | Five passed per target, including real subprocess and linked-worktree contention |
| Remaining SDK/compiler TUnit suite, .NET 10 and 11 | 642 passed per target, including 13 compiled-binding cases |
| Core TUnit suite published as Linux x64 Native AOT, .NET 10 and 11 | 51 passed per target |
| Exact sample sources through the source SDK, Debug and Release .NET 10 and 11 | Zero warnings/errors |

The presentation runs select all tests except `SymbolicLinksRespectDereferenceOption`, whose Linux validation is retained in the [framework migration record](optimization-net10-net11-2026-10-23.md). This Windows account lacks symlink creation privilege. No new analyzer exemption or assertion suppression was added. Lifetime tests use deterministic listener/disposal checks, as requested; they do not claim forced-GC evidence.

Fresh local managed reports are under `artifacts/compiled-binding-reports/`; the full build log is `artifacts/compiled-binding-full-build.log`. Mtpunittest inspected these Cobertura reports: the Core controller has 90.52% line coverage, the presentation expression has 88.80%, and the compiler path generator has 97.59%. These are scoped managed coverage figures, not Native AOT machine-code coverage or proof of full WPF compatibility.

To reproduce native publication on Linux, use the pinned SDK, a .NET 10 runtime and GCC:

```sh
dotnet publish tests/RPF.Core.Tests/RPF.Core.Tests.csproj -c Release -f net10.0 -r linux-x64 \
  -p:PublishAot=true -p:CppCompilerAndLinker=gcc -p:PublishDocumentationFile=false \
  -o artifacts/core-aot/net10.0
./artifacts/core-aot/net10.0/RPF.Core.Tests
```

Repeat with `net11.0`. Isolated `UseArtifactsOutput`/`ArtifactsPath` values avoid sharing intermediate outputs with Windows builds. A validation-only `MinVerVersionOverride=0.1.0-preview.0` avoids slow Git version discovery through WSL; it does not alter binding behavior.

## Nonvisual extension validation on 23 October 2026

The subsequent extension adds Run, Freezable and other dependency-object targets, generated resource/template consumers, and TextBlock inline ownership with live text projection. The Release validation includes:

| Check | Result per .NET 10 and 11 |
| --- | --- |
| Presentation TUnit suite | 4,038 passed; one existing native-dialog opt-in skip |
| Compiled runtime/inline cases within that suite | 59 cases |
| SDK/compiler TUnit suite excluding queue cohort | 643 passed, including 14 compiled-binding cases |
| Queue cohort in concurrent framework hosts | Five passed, including six actual claim contenders across two working directories |
| WindowsBase / Skia / Core TUnit suites | 776 / 363 / 51 passed |

The Windows symlink exclusion and existing Linux receipt remain as described above. The full parallel solution Release build and exact sample source builds in Debug/Release pass without warnings or errors. Core source is unchanged by this extension; the Linux Native AOT acceptance above remains the applicable native evidence.

Full-suite validation exposed and fixed duplicate TextBlock text during runtime XAML serialization. `ShouldSerializeText` and the designer inline decision follow the [WPF TextBlock implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextBlock.cs); regression tests round-trip simple and complex content twice. An actual Windows WPF oracle also confirmed whitespace replacement behavior. Concurrent queue tests exposed shared file-application build caches, now isolated per fixture while retaining contention against shared claim storage.

Fresh Release reports are under `artifacts/nonvisual-final-reports/`, with build output in `artifacts/nonvisual-full-build.log`. Mtpunittest inspected the Release reports: the nonvisual expression has 91.08% line coverage and 84.85% branch coverage; all executable lines in `TextBlock.Serialization.cs` are covered. Focused tests also check measurement invalidation and the retained drawing command after a compiled Run update. These checks establish the documented binding contract, while the inline rendering limitation remains explicitly queued.

## Main integration validation on 23 October 2026

Compiled bindings now use the upstream XmlReader-based XAML node model, including native source-line diagnostics and source rebasing. Factory-created templates retain inherited compiled expressions; mixed literal text appends to TextBlock.Inlines instead of replacing a live Run. Standalone DataTemplate factory loading composes with canonical FrameworkTemplate content without changing its public signature.

The integration also isolates an application-style test on its own dispatcher and restores its singleton. Ordinary visual-parent hook tests use a visual-only owner, preserving their repeated-base assertions after panels adopted joint logical/visual publication. Agent handoffs validate merge changes against the first parent; a genuine Git regression accepts owned merges and rejects unrelated merges.

The final parallel Release solution build has zero warnings/errors. Each .NET 10/11 runtime passed 4,324 Presentation cases (plus the existing native-dialog skip), 776 WindowsBase, 363 Skia and 51 Core cases. The SDK run covered 768 cases per runtime: 767 passed together; the semantic-input setup exceeded its original 30-second deadline while sample compilation overlapped, then passed separately in one to two seconds with that deadline unchanged. After the final compiler-only update, all 530 affected compiler cases passed per runtime, including the semantic-input check and generated consumers. Both exact-source sample Release targets built without warnings/errors. The Windows symlink exclusion and previous Linux receipt remain applicable.

Reports are under artifacts/merge-main-reports; the final build log is artifacts/merge-main-full-build.log. Mtpunittest inspected coverage for the merged FrameworkTemplate and agent handoff paths. Existing Native AOT boundaries and the queued inline-formatting renderer work remain unchanged.

## Compiled bindings in styles

A compiled binding can be the value of a setter of a style, like a `Binding` with a path. The setters of style triggers (`Trigger`, `DataTrigger`, `MultiTrigger`) and of control template triggers evaluate it through the same code and are covered by the same tests: the binding has its value while the trigger is active, follows its source, is given up when the trigger stops being active, and a two-way one writes back while the trigger is active.

```csharp
var isSelected = CompiledBinding.Create<Item, bool>(
    static item => CompiledBindingValue.From(item.IsSelected),
    static (item, value) => { item.IsSelected = value; return true; },
    static (item, observer) => observer.Observe(item, nameof(Item.IsSelected)));
isSelected.Mode = BindingMode.TwoWay;

var style = new Style(typeof(ListBoxItem));
style.Setters.Add(new Setter(ListBoxItem.IsSelectedProperty, isSelected));
listBox.ItemContainerStyle = style;
```

- The binding definition is shared by the style. Each element the style applies to gets accessors of its own, applied to its data context, or to `Source` when the binding names one, and follows a change of its data context.
- The value has the precedence of the style. A local value takes its place.
- A two-way binding writes a value the element gives itself with `SetCurrentValue` back to the source, at once, when the element loses the keyboard focus, or never, as `UpdateSourceTrigger` and the target property say. `Converter` is applied both ways.
- No reflection is involved, so this is the form to prefer for an item container style in a trimmed or Native AOT application.
