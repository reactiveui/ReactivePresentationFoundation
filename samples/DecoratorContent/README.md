# Shared desktop content example

This desktop example shares unchanged C# and XAML between Portable RPF and Microsoft WPF. It demonstrates implicit and explicit inherited `Decorator.Child`, a custom `IAddChild` panel with mixed text and visual children, and an ordinary custom `UserControl` using inherited `Content`. The custom view accepts implicit visual content, implicit text and an explicit `CustomView.Content` element without redeclaring the markup interface or content attribute.

`VerifyContent` checks Decorator logical/visual ownership, matching mixed-content entries and text order, and the custom views' actual Content, displayed visual ancestry and positive bounds. The dashboard's control catalog contains both a Decorator and a custom UserControl around the live operator-summary binding. ContentControl logical Content adoption is not covered by this slice; the custom view checks do not assert the Content visual's logical Parent.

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

See the [validation guide](../../validation/DecoratorContent/README.md) for actual sample/dashboard PNG checks and optional bounded native startup/shutdown. The verified images use software Skia on Linux; genuine WPF compilation is separate from native Windows execution or pixel parity.
