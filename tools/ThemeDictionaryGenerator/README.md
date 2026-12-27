# Regenerating the Fluent dictionary

Use the [WPF 11.0.0 Fluent.xaml](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.xaml) source and the matching Windows Desktop assemblies. Generate into a fresh scratch directory. The generator replaces matching files in its output directory.

```powershell
dotnet run --project tools/ThemeDictionaryGenerator -c Release -- `
  --xaml "$scratch/Fluent.xaml" --out "$scratch/generated" `
  --class FluentDictionary --namespace Microsoft.Windows.Themes `
  --assembly PresentationFramework.Fluent --resource themes/fluent `
  --source-label 'src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.xaml' `
  --uri '/PresentationFramework.Fluent;component/Themes/Fluent.xaml' `
  --uri '/PresentationFramework.Fluent;component/themes/fluent.xaml' `
  --refs "$desktopAssemblies;$netReferenceAssemblies" `
  --theme-assembly PresentationFramework.Fluent --named-control PasswordBox
```

Set `$scratch`, `$desktopAssemblies` and `$netReferenceAssemblies` to the scratch, Windows Desktop 11 and .NET 11 reference directories. Compare the output with `src/RPF.PresentationFramework.Fluent/Themes/Fluent` before copying the generated files. Run `tests/RPF.Themes.Tests` after regeneration.

Each `--named-control` selects repeated resource keys starting with the control name or its `Default` prefix. The generated `ResourceKeys` class uses `nameof` to preserve the original spelling of those identifiers. Other controls retain the existing constant names.
