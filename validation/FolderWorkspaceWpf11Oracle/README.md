# FolderWorkspaceWpf11Oracle

Runs the showcase folder dialog window code on real WPF 11, without showing a window or a file chooser.
It links the sample sources, so it checks the same code that the showcase ships.

## Run it

```sh
dotnet test --project validation/FolderWorkspaceWpf11Oracle/FolderWorkspaceWpf11Oracle.csproj -c Release
```

A failure means the sample workspace sets up dialog options differently than expected.

You need Windows with the .NET 11 Desktop runtime.
