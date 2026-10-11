# WPF edited existing-file comparison

This in-progress TUnit oracle uses genuine WindowsDesktop 11.0.0 and opens one
public `OpenFolderDialog` per process. Select the exact test filter and set
`RPF_WPF_EDIT_CASE` to one of `file-false`, `file-true`, `folder-false`, or
`folder-true`. The fixture writes the requested absolute path to its scratch
stage file before showing the uniquely titled dialog. It must be run under an
independent bounded process-tree supervisor; its managed wait alone does not
guarantee native-window cleanup.

On 10 December, all four direct-click cases passed without skips. In each file
case the operator verified the edited path, observed and dismissed the native
invalid-folder warning, confirmed the chooser remained open, and cancelled it.
Each directory case accepted the edited path with one `FolderOk` callback. The
matching RPF Windows and Fedora GTK cases also passed. Windows input was
injected; GTK input was programmatic. The Windows warning observation is an
operator observation in addition to the TUnit assertions. Physical input,
visual parity, other edited-name syntax and macOS remain unverified.

In one additional WPF run with `ValidateNames` false, Return on a typed
relative child navigated into that child while leaving the picker open; a later
Select Folder click accepted it. The current GTK X11 recent-response test
instead accepts the typed child on Return when recent history is disabled and
the callback does not veto. This interaction difference remains open.

Receipts and screenshots are under `artifacts/wpf-edited-existing-20261210`.
The temporary Windows job supervisor and its launcher are outside the repository.
Catalog the completed observation and remove this in-progress harness in the
same commit as its associated batch.
