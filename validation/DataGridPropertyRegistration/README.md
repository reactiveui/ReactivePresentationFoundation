# DataGrid property registration checks

This focused TUnit project links existing DataGrid and binding-group behavior tests and checks representative property types, defaults and read-only metadata, registered values for nullable and non-nullable enum columns, ComboBox styles, original editing-value selection, scoped cancellation and shared proposal transfer. On Fedora 45 with .NET 10, all twenty-nine cases passed against the source-built framework. Automatic row-group creation, one-way and incompatible proposal handoff and generic content replacement remain incomplete. A strict folder-dialog Native AOT publish still fails on other diagnostics; Windows and macOS execution and visual parity remain unverified.

```sh
dotnet run --project validation/DataGridPropertyRegistration/FocusedTests.csproj -c Release -f net10.0
```
