# RPF.PresentationFramework.Aero

This package is the Aero theme: the Windows Vista and 7 look for controls.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable `UseWPF` projects.

## Use the theme

```csharp
var theme = new ResourceDictionary
{
    Source = new Uri("/PresentationFramework.Aero;component/themes/Aero.NormalColor.xaml", UriKind.Relative),
};
Application.Current.Resources.MergedDictionaries.Add(theme);
```

## Limits

- Several theme packages declare the same type names in `Microsoft.Windows.Themes`, such as `ScrollGlyph`. Naming such a type can be ambiguous.

## Documentation

- [Themes](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/themes.md)

## License

MIT license. External libraries keep their own licenses.
Parts adapt source from [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation and Contributors).
The package holds the notices in `licenses/NOTICE.txt` and `licenses/DOTNET-WPF-LICENSE.txt`.
