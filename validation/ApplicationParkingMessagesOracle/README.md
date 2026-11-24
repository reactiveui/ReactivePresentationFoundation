# WPF application parking-window messages

This Windows-only TUnit oracle sends messages to the hidden owner supplied by genuine WPF 11 to an ownerless `CommonDialog` during `Application.Run`. The probe dialog does not display UI, and the session queries are sent only to its captured HWND; they do not request a Windows logoff or shutdown.

On the tested Windows x64 .NET 11.0.0 runtime, two identical owner captures were nonzero and still alive after the dialogs returned. Two nonzero `WM_ACTIVATEAPP` values and two zero values raised two activation and two deactivation events. Canceled `WM_QUERYENDSESSION` calls with shutdown and combined logoff flags raised their respective events and returned zero. A final uncanceled shutdown query returned one and caused `Application.Run` to exit through `Exit`.

Run the oracle on Windows using the .NET 11 SDK and Desktop runtime:

```powershell
dotnet run --project validation/ApplicationParkingMessagesOracle -c Release -- --minimum-expected-tests 1 --zero-tests-policy strict
```

This is a WPF baseline, not an RPF parity test. RPF's parking HWND still lacks these hooks. A complete implementation must reconcile the separate Windows host notifications, dispatch queued messages when no presentation windows exist, preserve callback exceptions and lifetime, and avoid stealing messages from native modal loops. Native broadcasts, real OS session changes, ownerless applications before `Run`, and visual parity are not covered.
