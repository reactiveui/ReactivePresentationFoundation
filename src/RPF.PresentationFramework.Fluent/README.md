# RPF.PresentationFramework.Fluent

This package is the Fluent theme, a modern look with light and dark modes. It has no public types.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable `UseWPF` projects.

## Turn on the theme

```csharp
#pragma warning disable WPF0001 // ThemeMode is experimental, as in WPF.
Application.Current.ThemeMode = ThemeMode.System;
#pragma warning restore WPF0001
```

`Window.ThemeMode` sets one window.

## Limits

- The window backdrop needs Windows, or a Linux desktop that supports blur, such as KDE.
- After you switch modes, parts of a control that copy a color from the control may keep the old color.

## Documentation

- [Themes](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/themes.md)

## License

MIT license. External libraries keep their own licenses.
Parts adapt source from [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation and Contributors).
The package holds the notices in `licenses/NOTICE.txt` and `licenses/DOTNET-WPF-LICENSE.txt`.
