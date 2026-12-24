# RPF.PresentationFramework.Classic

This package is the Classic theme, the gray Windows look. RPF uses it when the system is in high contrast mode.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable `UseWPF` projects.

## Use the theme

```csharp
var theme = new ResourceDictionary
{
    Source = new Uri("/PresentationFramework.Classic;component/themes/Classic.xaml", UriKind.Relative),
};
Application.Current.Resources.MergedDictionaries.Add(theme);
```

## Documentation

- [Themes](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/themes.md)

## License

MIT license. External libraries keep their own licenses.
Parts adapt source from [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation and Contributors).
The package holds the notices in `licenses/NOTICE.txt` and `licenses/DOTNET-WPF-LICENSE.txt`.
