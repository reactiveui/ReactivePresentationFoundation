# DataGrid property registration checks

This focused TUnit project links existing DataGrid behavior tests and checks representative property types, defaults and read-only metadata. On Fedora 45 with .NET 10, all nine cases passed against the source-built framework. A strict folder-dialog Native AOT publish still fails on other diagnostics; Windows and macOS execution and visual parity remain unverified.

```sh
dotnet run --project validation/DataGridPropertyRegistration/FocusedTests.csproj -c Release -f net10.0
```
