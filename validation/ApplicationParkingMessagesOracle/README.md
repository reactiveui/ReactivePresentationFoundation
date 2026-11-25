# WPF application parking-window messages

This Windows-only TUnit oracle sends messages to the hidden owner supplied by genuine WPF 11 to an ownerless `CommonDialog` during `Application.Run`. The probe dialog does not display UI, and the session queries are sent only to its captured HWND; they do not request a Windows logoff or shutdown.

On the tested Windows x64 .NET 11.0.0 runtime, two identical owner captures were nonzero and still alive after the dialogs returned. Two nonzero `WM_ACTIVATEAPP` values and two zero values raised two activation and two deactivation events. Canceled `WM_QUERYENDSESSION` calls with shutdown and combined logoff flags raised their respective events and returned zero. A final uncanceled shutdown query returned one while the owner was still alive and before `Exit`, then caused `Application.Run` to exit through `Exit`.

After that accepted query, a later `Shutdown(42)` does not replace the admitted zero exit code. `Show` leaves a new window's `Visibility` visible without creating a host, and `ShowDialog` returns null without displaying a window. The separate `ApplicationParkingReentrantOracle` and `ApplicationParkingReentrantCandidate` fixtures cover a `SessionEnding` handler that calls `Shutdown(42)` and cancels the query: the process exit code changes immediately to 42, the native query returns zero before `Exit`, and an `Exit` handler can change the eventual application and process codes to 43. Both comparisons pass on Windows x64.

Run the oracle on Windows using the .NET 11 SDK and Desktop runtime:

```powershell
dotnet run --project validation/ApplicationParkingMessagesOracle -c Release -- --minimum-expected-tests 1 --zero-tests-policy strict
```

The RPF application parking window now handles these messages and uses an owner-specific queue pump. Native broadcasts, real OS session changes, ownerless applications before `Run`, callback failures inside native modal loops, and visual parity are not established by this fixture.

The same test is compiled against RPF by `validation/ApplicationParkingMessagesCandidate`. The prior candidate received no callbacks instead of the seven observed with WPF; it now passes the same test on Windows x64. The candidate uses an explicit fallback shutdown only when the expected callbacks are missing so a failing test does not strand its application thread. The test skips on other operating systems. Run the comparison separately with:

```powershell
dotnet run --project validation/ApplicationParkingMessagesCandidate -c Release -- --minimum-expected-tests 1 --zero-tests-policy strict
```

`validation/ApplicationParkingQueuedOracle` and `validation/ApplicationParkingQueuedCandidate` separately test posted activation messages with no presentation windows. They use separate processes because WPF permits only one application per process.

`validation/ApplicationParkingNestedOracle` and `validation/ApplicationParkingNestedCandidate` cover a canceled session query whose handler requests shutdown and enters a nested dispatcher frame. Both observe `Exit` and frame unwinding before the native query returns; the later background frame-stop callback does not run. This fixture does not establish native OS broadcast or modal-dialog behavior.
