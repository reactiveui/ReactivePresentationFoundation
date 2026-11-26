# Modal native drop validation

Validated on 2026-11-26 against capture and text change-block commit `383f62034fef46b1b16f078ce8b7cb91a1834fae`, then showcase commit `e7bcd057d55225030d7fe3e0309e99cffeb5cf4c`, plus the pending modal native drop changes. The showcase commit did not change framework source. This receipt does not establish complete WPF API parity or Native AOT support.

WPF source comparison baseline: [dotnet/wpf v11.0.0 DragDrop.cs, lines 828–1105](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/DragDrop.cs#L828-L1105). This is a source comparison, not a native WPF runtime oracle.

## Rebuilt source and platforms

The official `tests/RPF.Platform.Tests` project and dependencies were rebuilt from the shared current checkout on Windows x64 and Fedora 45 WSL2 x64 (`RPF-Fedora45-Dev`). Both builds passed with zero warnings and errors. Existing artifact directories were reused, without copying source trees or deleting build trees. Windows used `C:/Temp/rpf-dotnet-11-ga/dotnet.exe`; Fedora used `/opt/rpf/dotnet/dotnet`; SDK 11.0.100 and runtime 11.0.0. Environment: `RuntimeFrameworkVersion=11.0.0`, `RollForward=Disable`, `MinVerVersionOverride=11.0.0`, explicit `DOTNET_HOST_PATH`, `DOTNET_PROCESSOR_COUNT=4`. Build flags: `-f net11.0 --no-restore -p:UseSharedCompilation=false -m:4`.

Windows artifacts: `C:/Temp/rpf-modal-drop-artifacts`. Fedora artifacts: `/home/rpf/modal-drop-artifacts`. Windows build log: `C:/Temp/rpf-modal-postcapture-build-ga.log`; Fedora build log: `/home/rpf/modal-postcapture-build.log`. The first Windows invocation through the default preview SDK failed generator bootstrap with NU1903; the explicit GA host/environment resolved it without disabling diagnostics.

The following source SHA-256 values were captured during compilation and checked unchanged afterward. Portable PDB document checksums from the freshly built Core, Framework, Platform and Platform.Tests assemblies were read on both hosts and matched these current source hashes: 10/10 documents per host. Evidence: `C:/Temp/rpf-modal-postcapture-pdb-provenance.json` (Fedora PDBs read directly via the WSL filesystem, without copying source trees):

| Source | SHA-256 |
| --- | --- |
| src/RPF.PresentationCore/NativeDropTarget.cs | `5a494a38744b7cdb4703bffd714b4306d5025f2e59349a0399619c5bc9d4ef43` |
| src/RPF.PresentationCore/DragDropTarget.cs | `37e0274f1d9663648d5b2af30d0fd398e1d9c48b13c5da14b2ec9caf4d8958b8` |
| src/RPF.PresentationCore/DragEventArgs.cs | `eede6904216c8f19d6184f636046a0d82e31a7e56dea10e8a0af77b84dfd537b` |
| src/RPF.PresentationCore/RoutedEventRouteEntry.cs | `8889cedef0f9dc9d1167cfd85c5212084760c90bfb885993d97b712c234b74dc` |
| src/RPF.PresentationCore/IDragDropTargetCleanup.cs | `3578842545b294d956b213954eaa1475c1e7e6e68fa98de3f8bce1c558d511b2` |
| src/RPF.Platform/PlatformWpfWindow.DragDrop.cs | `594513b174cce204e91727f7b026b5ded6310de90373f71868dbb1764a4b6b60` |
| src/RPF.Platform/PlatformWpfWindow.cs | `351ce5187093a6ab3a45afacdd9a54a39f0feb7aba14120da4ced46c697be81a` |
| src/RPF.PresentationFramework/TextBox.DragDrop.cs | `f8e9d776b4e555928071c448bb890e63d67a2386af90faffd0232f914491e9fb` |
| src/RPF.PresentationFramework/RichTextBox.DragDrop.cs | `d345c3f00435ad36a49dff492213a203ff021f4d0d240611bad2dadb4fa489bf` |
| tests/RPF.Platform.Tests/ModalNativeDropTests.cs | `73948d8b742346da97da954e006e7cfeb6031d63dd0fc7fbfd7adea4bfba0b08` |

## Test results

All tests use TUnit and TUnit assertions. Tests run through the official test executable. The Mtpunittestmcp server exposes coverage inspection, not test execution; it inspected fresh Cobertura output from both platforms.

| Official project / filter | Windows | Fedora |
| --- | --- | --- |
| RPF.Platform.Tests / ModalNativeDropTests | 17 passed | 17 passed |
| RPF.Platform.Tests / *Drop* | 23 passed | 23 passed |
| RPF.Presentation.Tests / *Drag* | 40 passed | 40 passed |
| RPF.Presentation.Tests / TextBoxTests | 19 passed | 19 passed |
| RPF.Presentation.Tests / RichTextBoxTests | 18 passed | 18 passed |
| RPF.Presentation.Tests / TextChangeBlockTests | 55 passed | 55 passed |
| RPF.Presentation.Tests / *Rout* (initial run) | 164 passed, 1 failed | 164 passed, 1 failed |
| RPF.Presentation.Tests / *Rout* (fixture fixed) | 165 passed | 165 passed |

The 23-case filter includes the 17 modal cases, native data-object tests and dashboard drag cancellation tests; these totals overlap. Modal cases cover suppressed native callbacks, hover route completion and caret retirement, copy/move effects after an in-flight drop, independently reentrant sessions and their feedback ownership, target-switch leave cleanup, throwing deferred leave, preserved original exceptions, and rejecting a new native source drag while modal.

Results: Windows `C:/Temp/rpf-modal-postcapture-win` and `C:/Temp/rpf-modal-postcapture-platform-drop`; Fedora `/home/rpf/modal-postcapture-linux` and `/home/rpf/modal-postcapture-platform-drop`. Fresh coverage XML is in the modal result directories. Coverage confirms execution through PlatformWpfWindow's native drop session boundary; whole-project percentages are not completeness claims.

The official Presentation test project was rebuilt on both hosts after correcting seven analyzer findings in FolderDialogDemoTests and the shared TextChangeBlockTests, without suppressions. These builds used `BuildProjectReferences=false` against the freshly rebuilt framework artifacts and a separately rebuilt NamespaceFixture; both passed with zero warnings/errors. Framework binary copies in the Presentation executable matched the current built project outputs. Logs: `C:/Temp/rpf-modal-postcapture-presentation-build-fixed.log` and `/home/rpf/modal-postcapture-presentation-build-fixed.log`. Presentation result paths use the same `rpf-modal-postcapture-` (Windows) / `modal-postcapture-` (Fedora) prefixes with `presentation-drag`, `presentation-routed`, `textbox`, `richtextbox`, and `textchange` suffixes.

The initial broad routing filter failed `PopupControlOpenedClosedRoutingTests.ContextMenuEventsStayInTheContextMenu` on both hosts with `InvalidOperationException: Register a text measurer before measuring text.` This is retained as a failed run, not counted as passing validation. The test fixture was corrected to install deterministic text measurement and restore the previous service, then the official test project and routing filter were rebuilt/rerun. Final logs and results use the `presentation-build-routed-fixed` and `presentation-routed-fixed` suffixes. Both final builds passed with zero warnings/errors; the broad routing filter passed all 165 tests on each platform. Portable PDB SHA-256 checks also matched the three corrected test fixture files on each host (6/6 matches); evidence: `C:/Temp/rpf-modal-postcapture-fixtures-pdb-provenance.json`.

## Limits

These are deterministic callback-boundary tests with fake native backends and editor measurement. They do not establish real OLE, X11, Wayland compositor, GTK dialog, or macOS drag-loop behavior, physical desktop input, or visual caret correctness. No new native WPF runtime comparison was run for this change. Fedora execution is Linux managed coverage under WSL2, not native Wayland desktop validation. macOS native execution and Native AOT publication were not verified in this receipt. C: free space was monitored throughout (about 23 GiB initially, more than 22 GiB afterward).

## Compiled binary provenance

The platform test executable's copies were compared with freshly built project output and matched SHA-256 on each host. Platform-specific hashes differ because each host compiled its own target and source paths.

| Assembly | Windows SHA-256 | Fedora SHA-256 |
| --- | --- | --- |
| PresentationCore.dll | `431009545ebf837641f081c86edd55107bfc57f67d39a18779a4e1aef1d75142` | `9f386fdda0d22012cba6e6ebe2bd43b65c41c5cb0684727afaba3233c18cd8b7` |
| PresentationFramework.dll | `130efe9a50dd68ba995334b72c65e9bb8e0ed710d004360dbc1c2c9b4e733651` | `3c50f317f7076c537a2bc8edde69e2828b8f74f346aa04d6055a483e8650efcf` |
| RPF.Platform.dll | `4eb9a18f2aedfbfa94f6b8ec66d22fd0782aa9520ab9777d2e0e28db8ee84cc3` | `2b23bb7309271d2b1d90644ebc6d5a261c5e3d6345617cc9288b73e72a0caae4` |
