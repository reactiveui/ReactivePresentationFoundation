# Shared desktop content example

This desktop example shares unchanged C# and XAML between Portable RPF and Microsoft WPF. It demonstrates implicit and explicit inherited `Decorator.Child`, a custom `IAddChild` panel with mixed text and visual children, and an ordinary custom `UserControl` using inherited `Content`. The custom view accepts implicit visual content, implicit text and an explicit `CustomView.Content` element without redeclaring the markup interface or content attribute.

`CustomView` overrides the canonical protected `OnContentChanged` hook and calls its base implementation. Its small verifier reads the inherited protected `LogicalChildren` enumerator. `VerifyContent` checks Decorator logical/visual ownership, matching mixed-content entries and text order, and the custom views' actual Content, logical Parent, single logical child, displayed visual ancestry and positive bounds.

A fourth custom view uses a real XAML ControlTemplate and ContentPresenter. The window records logical ownership, inherited context and resource lookup before requesting Measure, then requires that observation during CPU and native validation. The dashboard's control catalog also checks inherited resources and a live operator-summary binding inside a custom UserControl before Measure.

The dashboard's `DashboardStatusView` overrides DataContext metadata with a parameterless `FrameworkPropertyMetadata` that supplies only a coercion callback. Its checks require the omitted `Inherits` flag to remain effective, the callback to observe the actual inherited model, and the live binding to update after an operator-name edit.

Both examples compile the same classed `ShiftThemeDictionary` Page and code-behind. Each explicitly constructs and merges its own instance, then uses its ordinary keyed brushes through `DynamicResource` on an existing frame. The dictionary's instance `SetAccent` method replaces its keyed brush; validation checks the actual frame update, an independent instance and palette restoration. Its canonical `OnGettingValue` override calls base and counts real requests. The portable probe checks requests from brush consumers before its own direct lookup; no dictionary `Source` URI is involved. See the [hook contract and validation limits](../../docs/resource-dictionary-value-hooks.md).

For a repository checkout, build the actual SDK wrapper:

```sh
dotnet build validation/DecoratorContent/SourceSdk/DecoratorContent.SourceSdk.csproj -c Release -p:RPFBackend=Portable
```

For genuine Microsoft WPF Page/BAML compilation, use an isolated output tree:

```sh
dotnet build validation/DecoratorContent/SourceSdk/DecoratorContent.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf -p:ArtifactsPath="$PWD/artifacts/decorator-wpf-sample" -p:UseArtifactsOutput=true
```

The standalone application project uses `RPF.Sdk`; its `.csproj.before` differs only in the original Microsoft SDK attribute. The repository wrapper imports the local SDK and defaults to Portable before SDK props are evaluated. An explicit WindowsWpf selection is preserved.

OrderedPanel's content collection and `IAddChild` methods share one initial-append policy. Meaningful text is trimmed for visual presentation; whitespace-only text produces no visual. Runtime editing of the sample's content sink and general XAML whitespace-tokenizer parity are outside this example.

The compiled Page registers its root and named descendants before layout. The before-Measure checks use the window's actual `FindName` for templated logical content, verify the returned object identities, and temporarily change `Name` while requiring the original registration aliases to remain valid. Names are restored in `finally`. The dashboard also binds an earlier visible text element to a later named element inside unmaterialized logical content, then checks its live update. These checks cover the compiled Page examples, without asserting general runtime-XAML or cross-template namescope behavior.

See the [validation guide](../../validation/DecoratorContent/README.md) for actual sample/dashboard PNG checks and optional bounded native startup/shutdown. The verified images use software Skia on Linux; genuine WPF compilation is separate from native Windows execution or pixel parity.
