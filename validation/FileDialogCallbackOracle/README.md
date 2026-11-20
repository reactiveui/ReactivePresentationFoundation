# WPF file callback oracle

This opt-in TUnit fixture uses genuine WPF 11.0.0, not RPF. It checks the expected result when a `FileOk` handler mutates the selected name and filter index and then throws. The expected close-and-rollback behavior is inferred from WPF's shared item-dialog callback and a prior folder-dialog observation; it has not yet been observed for open or save dialogs.

On an interactive Windows desktop with .NET and Windows Desktop 11.0.0 installed, build the project, set `RPF_WPF_FILE_CALLBACK_ORACLE=1`, and run its executable. Each dialog's title identifies the requested path: select `chosen.txt` for open and enter `new.txt` for save, then accept. The tests check the result, callback count, observed selected name, restored name and filter index, and whether the save target was created. Cancelling is not a substitute for accepting the requested path. The fixture creates and removes its own temporary directory.

Both runtime frameworks and reference packs are pinned to 11.0.0, with patch selection and roll-forward disabled. A cross-build does not establish Windows runtime behavior; record the actual result before treating this expectation as an observation.

The fixture cross-built on Fedora 45 against the pinned WPF 11.0.0 references with no warnings or errors, and the generated TUnit registration includes its tests. It has not been executed on Windows.

`FileDialogVetoCancellationTests` is also linked into the RPF `FocusedTests` fixture. On an interactive Windows desktop, set `RPF_WINDOWS_FILE_VETO_TESTS=1` and run that class once against WPF 11 and once against RPF. For each open/save chooser, select the path shown in its title, accept once, then cancel after the handler vetoes the selection. The shared cases check the observed selected name, callback count, final result, restored name and filter index, and whether the target file exists. Both implementations require Windows runtime execution; a Fedora skip or Windows cross-build does not establish the result.
