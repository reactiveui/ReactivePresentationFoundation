# WPF folder edit and navigation oracle

This interactive probe uses the installed WPF 10.0.13 runtime and an isolated temporary directory. Run it on Windows:

```powershell
dotnet run --project validation/FolderEditNavigationOracle -c Release
```

Replace the folder entry's `original-name` with `edited-name`, then open `Destination`. Observe the folder entry before accepting or cancelling. The program reports the final result and removes its temporary fixture after the dialog closes.

On 2026-11-08, the WPF dialog displayed `Destination` after the typed edit and subsequent navigation. This is an observation for a local directory and does not establish behavior for every Shell location or concurrent navigation request.
