# DataGrid property registration checks

This focused TUnit project links existing DataGrid behavior tests and checks representative property types, defaults and read-only metadata, registered values for nullable and non-nullable enum columns, ComboBox styles, original editing-value selection and scoped binding-group cancellation. On Fedora 45 with .NET 10, all seventeen cases passed against the source-built framework. Automatic row-group transactions and other cancellation behavior remain incomplete. A strict folder-dialog Native AOT publish still fails on other diagnostics; Windows and macOS execution and visual parity remain unverified.

```sh
dotnet run --project validation/DataGridPropertyRegistration/FocusedTests.csproj -c Release -f net10.0
```
