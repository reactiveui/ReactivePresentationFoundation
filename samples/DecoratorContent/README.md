# Decorator content example

This desktop example shares unchanged C# and XAML between Portable RPF and Microsoft WPF. It demonstrates implicit and explicit inherited `Decorator.Child`, plus a custom `IAddChild` panel with mixed text and visual children. `VerifyContent` checks real logical/visual ownership, matching content entries and rendered-text order. The dashboard's control catalog also contains a Decorator around the live operator-summary binding.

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
