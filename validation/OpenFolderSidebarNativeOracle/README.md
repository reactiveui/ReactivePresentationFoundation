# OpenFolderSidebarNativeOracle

Records the order of custom places in the sidebar of the real WPF 11 `OpenFolderDialog`.
It opens a real chooser and measures the visible rows of the navigation tree. It activates each row in screen order, reads the selected path in `FolderOk` and vetoes the selection. The observer cancels only the chooser with the exact run title and process ID.

Each selected folder must match the corresponding registration through `IShellItem.Compare` with canonical and filesystem comparison. The expected item comes from the supplied literal path or the known-folder GUID. Both forward and reverse cases run with literal folders alone and with Roaming and Local interleaved. A separate test rejects two folders with identical leaf names in different parents.

## Run it

Set the opt-in variable, then run on an interactive Windows desktop.

```powershell
$env:RPF_FOLDER_SIDEBAR_ORACLE = '1'
dotnet run --project validation/OpenFolderSidebarNativeOracle -c Release -- --treenode-filter '/*/*/OpenFolderSidebarOrderingOracleTests/*' --minimum-expected-tests 8 --zero-tests-policy strict
```

The observation log goes to `%TEMP%/rpf-sidebar-<run-id>/observation.log`.

A failure means the chooser was not found, or the places do not appear as expected.

You need Windows with the .NET 11 Desktop runtime.
