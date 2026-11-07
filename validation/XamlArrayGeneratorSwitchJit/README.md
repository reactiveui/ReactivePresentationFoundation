# Generated XAML array switch timing

This isolated TUnit fixture starts with the array fallback enabled, changes the switch after module initialization,
and verifies that the application must then explicitly register its element type.

```sh
dotnet test validation/XamlArrayGeneratorSwitchJit/XamlArrayGeneratorSwitchJit.csproj
```
