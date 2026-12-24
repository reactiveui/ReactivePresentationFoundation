# WpfEditedExistingFileOracle

Records what real WPF 11 does when a user types an existing file or folder name in `OpenFolderDialog`.
Each process opens one dialog.

## Run it

Set `RPF_WPF_EDIT_CASE` to `file-false`, `file-true`, `folder-false` or `folder-true`.

```powershell
$env:RPF_WPF_EDIT_CASE = 'file-true'
dotnet test --project validation/WpfEditedExistingFileOracle/WpfEditedExistingFileOracle.csproj
```

The test writes the path to type into a stage file before it shows the dialog.
Something outside the test must type it and press the button, and must stop the process if it hangs.

A failure means the dialog result differs from the expected WPF behavior.

You need an interactive Windows desktop with the .NET 11 Desktop runtime.
