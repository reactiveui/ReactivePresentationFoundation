# Empty results and failed window queries

On 26 November 2026, nine additional synthetic callback cases were added to
`Wpf/OpenFolderCallbackTransactionOracleTests.Empty.cs` and the matching
`WindowsFolderDialogCallbackTransactionTests.Empty.cs` RPF fixture. Every
assertion uses TUnit. No production discrepancy was observed.

Six cases return S_OK from `GetResults` and `GetCount`, with zero items. They
cover accept, veto and throwing handlers, each with and without a handler
replacement of the selection. `FolderOk` runs once and observes `FolderName`
as the empty string and `FolderNames` as an empty array. Acceptance retains
that empty selection or the handler replacement. Veto and throwing handlers
restore the selection captured after `GetWindow`, before `GetResults` reentry.
The callback returns S_FALSE for veto and S_OK for both acceptance and a
throwing handler.

Three cases return E_FAIL from the PreserveSig `IOleWindow.GetWindow` method
while writing a zero handle and changing the model selection. Successful result
retrieval and `FolderOk` still occur. Acceptance publishes the selected item;
veto and throwing handlers restore the window-query mutation. In these cases,
WPF proceeds despite E_FAIL, matching the existing RPF implementation.

Both analyzer-enabled fixtures built with SDK 11.0.100 with zero warnings and
errors. Genuine WPF ran with core and Windows Desktop runtime frameworks pinned
to 11.0.0 and roll-forward disabled. All 79 WPF callback cases passed without
skips on Windows. All 23 RPF folder callback cases passed without skips on
Windows and Fedora 45 with .NET 11.0.0.

The focused RPF test project compiled the current tracked folder/file callback
fixture sources but reused framework dependencies from
`C:/Temp/rpf-shell-failure-tests/bin/RPF.Presentation.Tests/debug_net11.0`.
Fedora ran a copy of the Windows-built portable output. These runs are not
fresh framework source builds on either host. A fixed
`MinVerVersionOverride=0.1.0-preview.0` and `UseSharedCompilation=false` were
used. The temporary focused project was
`C:/Temp/rpf-enumeration-persist-rpf/Probe.csproj`.

Final reports are in `C:/Temp/rpf-empty-folder-wpf-final`,
`C:/Temp/rpf-empty-folder-rpf-final` and
`/home/rpf/empty-folder-oracle/final-results`. Build artifacts are under
`C:/Temp/rpf-empty-folder-wpf` and `C:/Temp/rpf-empty-folder-rpf`.
Mtpunittestmcp inspected the earlier Windows 20-case folder callback run's
Cobertura report in `C:/Temp/rpf-empty-folder-rpf-results` and reported
`OpenFolderDialog` coverage of 33/93 lines and 11/40 branches. This coverage
includes the six empty-result cases, but precedes the three failed-window-query
cases.

Reproduce the WPF cases through `Wpf/Wpf.csproj` and filter to
`/*/*/OpenFolderCallbackTransactionOracleTests/EmptyFolderResultsUseAcceptanceTransaction`
or `/*/*/OpenFolderCallbackTransactionOracleTests/FailedWindowQueryContinuesAcceptance`.
The RPF cases are included by `tests/RPF.Presentation.Tests`; use the same method
names under `WindowsFolderDialogCallbackTransactionTests`.

The synthetic Shell interfaces share an identity and inert reference counting.
The WPF fixture invokes its COM callable wrapper; the RPF fixture invokes its
event interface through reflection and does not verify RPF COM marshalling.
The cases do not show a chooser, establish whether real Shell selection ever
produces an empty result array, verify COM ownership/lifetimes, exercise GTK or
macOS choosers, establish Native AOT support, or establish complete API parity.
The failed-window-query cases use folder dialogs and a zero output handle;
file dialogs and nonzero handles returned with a failure HRESULT remain
unverified here. No API inventory entry was removed.
