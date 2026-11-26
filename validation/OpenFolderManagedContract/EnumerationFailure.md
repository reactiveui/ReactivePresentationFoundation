# Reentrant Shell enumeration failures

The WPF `OpenFolderCallbackTransactionOracleTests.Enumeration.cs` cases and the
RPF `WindowsFolderDialogCallbackTransactionTests.Enumeration.cs` and
`WindowsFileDialogEventTests.Enumeration.cs` cases extend their existing synthetic
COM fixtures. They do not open a chooser. All assertions use TUnit.

Each failing Shell method first changes the public selection. File methods also
change the public filter index. Nine cases cover folder and open-file `GetCount`,
`GetItemAt` and `GetDisplayName`, save-file `GetDisplayName`, and open/save
`GetFileTypeIndex`. Save dialogs use the single-result fallback.

The WPF 11.0.0 observations are:

| Failure | Selection after callback | File filter after callback |
| --- | --- | --- |
| Folder enumeration | Snapshot captured after `GetWindow` | Not applicable |
| File name enumeration | Mutation from the failing Shell method | Mutation from that method |
| File filter read | Snapshot captured after `GetWindow`, before result reading | Mutation from result reading, before filter reading |

All failures return S_OK from the native event callback and prevent the public
acceptance notification. The file filter cases differ from the existing filter
failure scenario by also changing the selection during the failing filter call.

On 26 November 2026, the analyzer-enabled WPF project built with SDK 11.0.100,
zero warnings/errors, and all 70 callback oracle cases (including these nine)
passed without skips on Windows. The runtime configuration pins both core and
Windows Desktop frameworks to 11.0.0 with roll-forward disabled. Artifacts and
TRX: `C:/Temp/rpf-enumeration-review-wpf-windows`.

A focused project compiling the two current tracked RPF fixture families with
the repository analyzer packages also built with SDK 11.0.100 and zero
warnings/errors. All 45 cases, including the nine new cases, passed without
skips on Windows .NET 11.0.0 and Fedora 45 .NET 11.0.0. This focused project
reused RPF dependencies from the earlier isolated source build at
`C:/Temp/rpf-shell-failure-tests/bin/RPF.Presentation.Tests/debug_net11.0`; it
does not constitute a fresh current-source framework build or a Fedora source
build. A fixed `MinVerVersionOverride=0.1.0-preview.0` was used because the
temporary project is outside the checkout.

Windows artifacts and TRX are in
`C:/Temp/rpf-enumeration-review-rpf-windows`; Fedora artifacts and
TRX are in `/home/rpf/enumeration-review/results`. Fedora executes
a copy of the Windows-built portable output without changing its runtime
configuration. Mtpunittestmcp inspected the Windows Cobertura output from this
focused fixture: `OpenFolderDialog` has 33/93 executable lines and 9/40 branches
covered. These values describe the full focused fixture, not only the new cases.

Reproduce through `Wpf/Wpf.csproj` using the fixture build instructions in
`README.md`, filtering to
`/*/*/OpenFolderCallbackTransactionOracleTests/EnumerationFailurePreservesTransactionBoundary`.
The RPF cases are automatically included in `tests/RPF.Presentation.Tests`:
filter to `WindowsFolderDialogCallbackTransactionTests/EnumerationFailureRestoresWindowSelection`
and `WindowsFileDialogEventTests/EnumerationFailurePreservesTransactionBoundary`.

These tests establish synthetic callback observations only. Real Shell failure
timing, chooser interaction, macOS, Native AOT and complete API parity remain
unverified. No production implementation changed because no mismatch was found.
