# RPF.PresentationFramework.Aero2

This package is the Aero2 theme, the default look of controls on Windows, Linux and macOS.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable `UseWPF` projects. RPF applies it without any code from you.

Trimmed and Native AOT publishes through the SDK keep this assembly, because RPF loads it by name.

## Limits

- Several theme packages declare the same type names in `Microsoft.Windows.Themes`, such as `ScrollGlyph`. Naming such a type can be ambiguous.

## Documentation

- [Themes](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/themes.md)

## License

MIT license. External libraries keep their own licenses.
Parts adapt source from [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation and Contributors).
The package holds the notices in `licenses/NOTICE.txt` and `licenses/DOTNET-WPF-LICENSE.txt`.
