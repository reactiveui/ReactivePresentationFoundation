# RPF.PresentationFramework

This package is RPF's `PresentationFramework` assembly: applications, windows, controls, layout, data binding, styles and templates.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable `UseWPF` projects. Use the SDK rather than adding the package by hand, so XAML is compiled too.

```xml
<Project Sdk="ReactiveUI.RPF.Sdk/VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

`VERSION` is the version of the SDK package you installed.

## Limits

- RPF is a development preview. Some WPF behavior is partial.
- The portable XAML compiler accepts a subset of XAML. It reports what it does not accept when you build.
- Native AOT: register each enum used by auto-generated `DataGrid` columns with `RPF.DataGridEnumValuesRegistration<TEnum>.Register()`.

## Documentation

- [Getting started](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/README.md)
- [Fundamentals](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/README.md)
- [Data](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/data/README.md)
- [Documentation home](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/README.md)

## License

MIT license. External libraries keep their own licenses.
