# GTK folder file-list input

The `RPF_FOLDER_FILE_LIST_INPUT_TESTS=1` scenario exercises the composed GTK folder chooser's native file list.
It locates GTK 3's `browse_files_tree_view`, verifies that the list owns GTK focus, then uses XTest Home to select
its sole child. It verifies the native selection before sending either XTest Return or a contiguous XTest double-click
at the row's GTK-derived coordinates. No GTK row-activation signal or selection API substitutes for those inputs.
The test uses GTK template identifiers and therefore is specific to the tested GTK implementation.

Both inputs must navigate into the child without completing the dialog or raising `FolderOk`. The test then uses
the Select button and checks the exact result, a veto's rollback to the prior name, event count and independent XBEL
application-registration counts. Six chooser presentations cover Return and double-click with recent history enabled,
disabled and vetoed. An initial name that does not match the selected child must not override file-list intent.

GTK 3.24.52's [file-list keyboard and row-activation handlers](https://github.com/GNOME/gtk/blob/3.24.52/gtk/gtkfilechooserwidget.c)
treat selecting a folder as navigation rather than final acceptance. The exercised current RPF behavior matched that
contract; no production behavior mismatch was demonstrated and no framework implementation was changed in this batch.

## Verification on 12 November 2026

The source-linked `FocusedTests` fixture was rebuilt on Windows in Release for `net11.0` with zero warnings/errors.
It reused the source-built production dependencies at `C:/Temp/rpf-folder-composition-build` from `85da41996`;
those production sources were unchanged. This was a fixture-only rebuild, not a fresh full-framework compilation.
The native fixture ran copied portable binaries on Fedora 45 WSL with .NET 11 RC3, changing only the copied runtime
configuration to its installed runtime version.

| Host | Check | TUnit result |
|---|---|---:|
| Windows .NET 11 | Managed `OpenFolderDialogTests` | 5/5, zero skips |
| Fedora 45 WSL .NET 11 RC3 | Same managed tests | 5/5, zero skips |
| Fedora 45 Xvfb/X11, GTK 3.24.52 | Native file-list input, six chooser presentations | 1/1, zero skips |
| Windows, portable RPF dashboard with fresh STA compiler and local framework packages | Shell file-list Enter, then cancellation | 1/1 |
| Windows, same RPF dashboard | Shell file-list double-click, then cancellation | 1/1 |
| Windows, genuine WPF `net11.0-windows` dashboard | Enter into parent and double-click into child, then cancellation | 1/1 |
| Fedora 45 private headless KWin/Wayland | Dashboard opens real chooser and receives synthetic GTK cancellation | 1/1 |

The Windows Shell navigation was observed through CodexComputerRun before the dashboard cancellation assertion.
The Fedora dashboard used the source-built `85da41996` framework DLLs over local packaged dependencies; this is a
documented mixed-runtime check, not complete current-source package validation. The native file-list test ran on X11;
the separate Wayland dashboard smoke does not establish Wayland file-list input behavior.

Native input here means server-injected XTest keyboard and mouse events delivered to real GTK widgets. It does not
mean physical hardware, nor arbitrary keyboard/mouse sequences, multi-selection, touch, native macOS or complete
dialog parity. Full-framework Native AOT was not verified. The inventory entry remains partial.

Subsequent [multi-selection and nested Wayland-seat verification](MultiselectVerification.md) covers keyboard range
and select-all transactions; it does not expand this earlier run into physical hardware or arbitrary input coverage.

Two exploratory native runs failed before the final pass. The first lacked detailed stage diagnostics; the second
proved all keyboard cases completed and identified that the mouse helper returned before injection because a null
GTK column did not provide usable row geometry. The helper now uses `list_name_column`, validates geometry and native
handles, and sends both click pairs contiguously. The final pass retained the exact focus, selection, navigation,
result and history assertions. No timeout was increased and no assertion was weakened.

Receipts: `C:/Temp/rpf-file-list-native-results`, `C:/Temp/rpf-file-list-windows-managed`,
`C:/Temp/rpf-file-list-fedora-managed`, `C:/Temp/rpf-folder-list-enter-windows`,
`C:/Temp/rpf-folder-list-example-windows`, `C:/Temp/rpf-folder-list-wpf-oracle`, and
`/home/rpf/rpf-folder-physical-results` in Fedora. The current native run replaces the failed exploratory receipt
at its result path; the failure diagnoses above are retained here rather than relabelled as passes.

Mtpunittestmcp inspected the Windows managed Cobertura report: `OpenFolderDialog` has 22/61 executable lines and
15/40 branch paths covered. These managed cases do not enter GTK, and the native run did not collect a coverage
report. No native or patch-coverage claim is made for this test-only batch.
