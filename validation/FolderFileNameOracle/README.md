# Folder picker existing-file oracle

This in-progress, opt-in Windows probe observes WPF 11 `OpenFolderDialog` when its initial folder name is an existing regular file. Run `file` and the `directory` positive control with `ValidateNames` set to both `true` and `false`; each run needs a new receipt path. The program creates an isolated temporary directory, an existing file and an existing folder, then opens the native picker with the selected path as `FolderName`.

The picker is interactive. Record whether the Shell displays a warning, navigates, accepts a selection or is cancelled, together with the resulting receipt. The receipt captures the callback count and paths but does not itself observe native warnings or navigation. Do not infer results from the configuration alone. The temporary fixture is not deleted by the probe.

Build with `dotnet build validation/FolderFileNameOracle/FolderFileNameOracle.csproj -c Release`. On 7 December 2026, WPF 11 on Windows rejected an existing file with an invalid-folder warning for both ValidateNames settings; no FolderOk callback occurred before cancellation. An existing directory was accepted with ValidateNames enabled and raised FolderOk once. The disabled-setting directory control remains to be run. It does not exercise RPF, Fedora or macOS and does not establish full dialog parity.
