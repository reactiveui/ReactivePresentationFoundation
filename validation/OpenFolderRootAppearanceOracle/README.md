# WPF folder navigation-root appearance oracle

This manual Windows desktop probe uses the installed WPF 10.0.13 runtime and creates a unique temporary parent directory. The default run opens a folder dialog with a missing `RootDirectory`; after 20 seconds a dispatcher timer creates that directory and a child. Inspect the navigation pane and the folder list before and after creation, then cancel the dialog. Passing `existing` creates the same root before the dialog opens as a control. The program removes its temporary directory after the dialog closes.

```powershell
dotnet run --project validation/OpenFolderRootAppearanceOracle/OpenFolderRootAppearanceOracle.csproj -c Release
dotnet run --project validation/OpenFolderRootAppearanceOracle/OpenFolderRootAppearanceOracle.csproj -c Release -- existing
```

On an interactive Windows desktop on 2026-11-07, WPF 10.0.13 showed the newly created root in the ordinary contents list but kept the default navigation pane. With the root present before showing the dialog, the navigation pane instead showed that root. The probe observes one local filesystem scenario; it does not establish behavior for slow, remote, renamed or replaced roots. RPF GTK's asynchronous initial probe can observe filesystem changes before it completes, so its timing is not identical to the synchronous WPF setup.
