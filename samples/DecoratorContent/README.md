# Shared desktop content example

This desktop example shares unchanged C# and XAML between Portable RPF and Microsoft WPF. It demonstrates implicit and explicit inherited `Decorator.Child`, a custom `IAddChild` panel with mixed text and visual children, and an ordinary custom `UserControl` using inherited `Content`. The custom view accepts implicit visual content, implicit text and an explicit `CustomView.Content` element without redeclaring the markup interface or content attribute.

`CustomView` overrides the canonical protected `OnContentChanged` hook and calls its base implementation. Its small verifier reads the inherited protected `LogicalChildren` enumerator. `VerifyContent` checks Decorator logical/visual ownership, matching mixed-content entries and text order, and the custom views' actual Content, logical Parent, single logical child, displayed visual ancestry and positive bounds.

A fourth custom view uses a real XAML ControlTemplate and ContentPresenter. The window records logical ownership, inherited context and resource lookup before requesting Measure, then requires that observation during CPU and native validation. The dashboard's control catalog also checks inherited resources and a live operator-summary binding inside a custom UserControl before Measure.

The dashboard's `DashboardStatusView` overrides DataContext metadata with a parameterless `FrameworkPropertyMetadata` that supplies only a coercion callback. Its checks require the omitted `Inherits` flag to remain effective, the callback to observe the actual inherited model, and the live binding to update after an operator-name edit.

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

Current RPF name lookup can miss named content before it joins the visual tree. The before-Measure checks read the templated view's actual Content directly; that separate namescope limitation remains.

See the [validation guide](../../validation/DecoratorContent/README.md) for actual sample/dashboard PNG checks and optional bounded native startup/shutdown. The verified images use software Skia on Linux; genuine WPF compilation is separate from native Windows execution or pixel parity.
