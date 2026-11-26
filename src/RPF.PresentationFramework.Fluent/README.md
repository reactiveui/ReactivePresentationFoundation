# RPF.PresentationFramework.Fluent

The Fluent theme of WPF 9 and later in the canonical `PresentationFramework.Fluent` assembly. Like the assembly of WPF, it has no public types: it holds the theme dictionaries that `Application.ThemeMode` and `Window.ThemeMode` load.

The dictionaries are the ones of WPF (`Themes/Fluent.xaml`, `Themes/Fluent.Light.xaml`, `Themes/Fluent.Dark.xaml`, `Themes/Fluent.HC.xaml`, `Resources/Theme/Light.xaml`, `Resources/Theme/Dark.xaml` and `Resources/Theme/HC.xaml`). They are built in code by the generator in `tools/ThemeDictionaryGenerator` from the XAML of dotnet/wpf v11.0.0 into `Themes/Fluent` (see [Theme styles](../../docs/theme-styles.md)); no XAML is read at run time. Applications load them by setting `Application.ThemeMode` or `Window.ThemeMode`, or by merging `<ResourceDictionary Source="pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.Light.xaml"/>`.

Attribution is in [NOTICE.txt](NOTICE.txt); the complete upstream MIT license is in [DOTNET-WPF-LICENSE.txt](DOTNET-WPF-LICENSE.txt). It is verified on Linux only.
