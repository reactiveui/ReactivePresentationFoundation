# OpenFolderSidebarNativeOracle

Records the order of custom places in the sidebar of the real WPF 11 `OpenFolderDialog`.
It opens a real chooser, reads the accessibility tree, and closes only that chooser.

## Run it

Set the opt-in variable, then run on an interactive Windows desktop.

```powershell
$env:RPF_FOLDER_SIDEBAR_ORACLE = '1'
dotnet test --project validation/OpenFolderSidebarNativeOracle/OpenFolderSidebarNativeOracle.csproj
```

The observation log goes to `%TEMP%/rpf-sidebar-<run-id>/observation.log`.

A failure means the chooser was not found, or the places do not appear as expected.

You need Windows with the .NET 11 Desktop runtime.
