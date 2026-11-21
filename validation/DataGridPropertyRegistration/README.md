# DataGrid property registration checks

This focused TUnit project links existing DataGrid behavior tests and checks representative property types, defaults and read-only metadata, registered values for nullable and non-nullable enum columns, and ComboBox default and explicitly null styles. On Fedora 45 with .NET 10, all twelve cases passed against the source-built framework. A strict folder-dialog Native AOT publish still fails on other diagnostics; Windows and macOS execution and visual parity remain unverified.

```sh
dotnet run --project validation/DataGridPropertyRegistration/FocusedTests.csproj -c Release -f net10.0
```
