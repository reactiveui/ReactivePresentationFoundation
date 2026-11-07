# WPF file-dialog navigation-root oracle

This interactive probe uses the installed WPF 10.0.13 runtime and an isolated temporary directory. Run each command separately. With `inside`, use Alt+Up to inspect navigation above the displayed root. With `rootonly`, inspect the initial location without an explicit initial directory. Without either, inspect the outside initial directory and select `outside.txt` (open) or enter a new filename (save). The console reports `FileOk`, the result and the selected path; closing the dialog removes the temporary fixture.

```powershell
dotnet run --project validation/FileDialogRootOracle -c Release -- open
dotnet run --project validation/FileDialogRootOracle -c Release -- open inside
dotnet run --project validation/FileDialogRootOracle -c Release -- save
dotnet run --project validation/FileDialogRootOracle -c Release -- save inside
dotnet run --project validation/FileDialogRootOracle -c Release -- open rootonly
dotnet run --project validation/FileDialogRootOracle -c Release -- save rootonly
```

On 2026-11-07, an equivalent WPF 10.0.13 probe showed the outside initial directory and accepted an outside file for both dialog types. Alt+Up from the root displayed its parent for both; with only the root set and a fresh client identifier, both opened Documents rather than the root. These observations cover local filesystem paths and do not establish Shell behavior for all namespace items.
