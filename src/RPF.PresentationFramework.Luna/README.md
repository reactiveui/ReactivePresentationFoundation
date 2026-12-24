# RPF.PresentationFramework.Luna

This package is the Luna theme, the Windows XP look in blue, olive green or silver.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable `UseWPF` projects.

## Use the theme

```csharp
var theme = new ResourceDictionary
{
    Source = new Uri("/PresentationFramework.Luna;component/themes/Luna.NormalColor.xaml", UriKind.Relative),
};
Application.Current.Resources.MergedDictionaries.Add(theme);
```

The other colors are `Luna.HomeStead.xaml` and `Luna.Metallic.xaml`.

## Limits

- Several theme packages declare the same type names in `Microsoft.Windows.Themes`, such as `ScrollGlyph`. Naming such a type can be ambiguous.

## Documentation

- [Themes](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/themes.md)

## License

MIT license. External libraries keep their own licenses.
Parts adapt source from [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation and Contributors).
The package holds the notices in `licenses/NOTICE.txt` and `licenses/DOTNET-WPF-LICENSE.txt`.
