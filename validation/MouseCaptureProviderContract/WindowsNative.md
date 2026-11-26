# Hidden Win32 capture bridge

`tests/RPF.Platform.Windows.Tests/WindowsMouseCaptureBridgeTests.cs` exercises the real `WindowsNativeWindowBackend`, `PlatformWpfWindow`, `WindowPresentationSource` and `MouseDevice` together. It follows the synchronous HWND ownership pattern in `WindowsMouseCaptureTests.cs` and uses TUnit assertions.

The fixture composes a backend adapter that delegates native operations, ordered events and capture provenance unchanged. Its prepared-show operation succeeds without showing the HWND, so `Window.Show` attaches a genuine presentation source to the real platform host while keeping the native surface hidden. There are no private-field changes or synthetic cancellation packets.

Another hidden Win32 HWND calls real `SetCapture`, causing Windows to deliver `WM_CAPTURECHANGED` to the first HWND. `PlatformWpfWindow.Pump` drains that native cancellation through the input dispatcher and presentation source. Current loss must clear logical capture and capture-within flags exactly once without releasing the thief's native capture. In the second case, same-owner explicit reacquisition occurs before draining that notification; its newer native generation must preserve logical and native capture with no loss event.

Both cases independently assert exactly one real `PointerCanceled` packet was dequeued by the host and exactly one ownership check occurred while dispatching that packet. Its nonzero capture generation must be current for ordinary theft and stale after reacquisition. These observations prevent the retained-capture case from passing merely because no cancellation was delivered.

These are programmatic native ownership and queued cancellation checks. They do not verify visible windows, physical pointer input, OS focus activation, native dialogs, macOS, Linux or Native AOT.

Run the focused TUnit fixture with the Windows test executable's `--treenode-filter '/*/*/WindowsMouseCaptureBridgeTests/*'` and `--coverage --coverage-output-format cobertura`, then inspect its Cobertura report with the Mtpunittestmcp server. That server currently provides coverage inspection tools rather than an execution tool.

Verified on Windows on 2026-11-26: 2 passed, 0 failed, 0 skipped, using the .NET 11.0.0 GA host `C:/Temp/rpf-dotnet-11-ga/dotnet.exe`. The test project compiled with 0 warnings and 0 errors against the existing `C:/Temp/rpf-mouse-capture-artifacts` Debug net11.0 dependency outputs, with project-reference builds disabled. This verifies those specific production binaries; it does not establish a clean full-repository build.

Local evidence lives under `results/windows-capture-e2e`: `1128d690-669a-442e-9e4e-18d2d6d55be5.cobertura.xml` and `provenance-sha256.json` record coverage and exact tested assembly/current source SHA256 hashes. The run log is `results/windows-capture-e2e-run.log`; the successful compile log is `results/windows-capture-e2e-ga-build.log`. These generated results are intentionally untracked. Mtpunittestmcp confirmed the source-qualified `MouseDevice.CancelProviderCapture` path was exercised. Direct XML inspection also confirmed native host capture dispatch, backend capture/provenance methods and the window source's capture/release adapter were hit; the MCP class lookup selects only the first matching partial class fragment.

The strengthened packet/dispatch/generation assertions were rerun successfully: 2 passed, 0 failed, 0 skipped. Updated evidence and SHA256 provenance are in `results/windows-capture-e2e-reviewed`, with the run log at `results/windows-capture-e2e-reviewed-run.log`.

Final review added explicit native-event category validation alongside dequeue status and cancellation kind. Both Windows cases passed again (2 passed, 0 failed, 0 skipped), with 0 build warnings/errors. The final coverage report is `results/windows-capture-e2e-final/f6cc534d-80af-4b5a-a83a-febb132e8b3e.cobertura.xml`; matching assembly/source hashes are in that directory's `provenance-sha256.json`. The run log is `results/windows-capture-e2e-final-run.log`.
