# Folder workspace genuine WPF 11 oracle

This bounded oracle source-links the actual showcase FolderDialogWindow, shutdown partial, dialog options/factory and support code. It tests the workspace without showing a window, opening a native chooser, or starting an isolated shutdown child.

Both projects link `tests/RPF.Presentation.Tests/FolderDialogWindowFixtureTests.cs` directly. A conditional `STAThreadExecutor` is enabled for the genuine WPF build. The shared fixture covers the veto explanation, invalid/reset/valid client GUID, ordered path/known-folder places, invalid entries, and null collection.

Run with a Windows .NET 11 SDK and WindowsDesktop 11.0.0 runtime:

```powershell
dotnet build validation/FolderWorkspaceWpf11Oracle/FolderWorkspaceWpf11Oracle.csproj -c Release --artifacts-path C:/Temp/rpf-folder-workspace-wpf11
& dotnet C:/Temp/rpf-folder-workspace-wpf11/bin/FolderWorkspaceWpf11Oracle/release/FolderWorkspaceWpf11Oracle.dll
```

Verified 2026-11-29 using C:/Temp/rpf-dotnet-11-ga/dotnet.exe, genuine Microsoft.WindowsDesktop.App 11.0.0: the shared-source build had 0 warnings/errors with repository analyzers enabled; tests 3 passed, 0 failed, 0 skipped. Isolated artifacts: C:/Temp/rpf-folder-workspace-wpf11-shared-1129. An earlier coverage run produced an empty Cobertura report (N/A); Mtpunittestmcp get_class_coverage could not find FolderDialogWindow. No line-coverage claim is made.

Snapshot SHA256 at verification:

- Shared fixture: 934577E665FD63A5795CF439649749E168C647374D132138F59DB122F4BA56FA
- FolderDialogWindow.cs: 922953D8B2F30DCCD800BD44E505A092B0F1648A253F00103438DFD0DDECAE59
- FolderDialogWindow.Shutdown.cs: 80BBE642FA3131E72EECF6BA6CA4A37F98C3F27BC43CCEED779260DC0BFFD7DA

The oracle targets Windows intentionally. It does not verify native picker behavior, visual layout, Linux/macOS behavior or Native AOT support.
