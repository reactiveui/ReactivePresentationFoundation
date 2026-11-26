# Window resource retirement during dispatcher-only shutdown

Observed on Windows on 26 November 2026 using the GA .NET/WPF 11.0.0 runtime and SDK at `C:\Temp\rpf-dotnet-11-ga`, with roll-forward disabled. The retained TUnit oracle is `WindowShutdownOrderingOracleTests.cs`.

Three separate processes exercise a shown real WPF Window with no explicit close: direct `Dispatcher.InvokeShutdown`, shutdown from an existing `Dispatcher.Run` callback, and shutdown from an `Application.Run` callback. Each process owns its own STA thread. Codex Computer Run launched the exact GA executable and test arguments; no input or cancellation was needed.

| Observation | Direct call | Dispatcher.Run | Application.Run |
| --- | --- | --- | --- |
| Visible/native HWND alive inside ShutdownStarted | true/true | true/true | true/true |
| Visible/native HWND alive inside ShutdownFinished | true/true | true/true | true/true |
| Flags immediately after InvokeShutdown | true/true | true/false | true/false |
| Visible/native HWND alive immediately after InvokeShutdown | false/false | true/true | true/true |
| Visible/native HWND alive after outer Run returns | n/a | false/false | false/false |
| Window.Closing or Window.Closed observed | neither | neither | neither |
| Application.Exit observed | n/a | n/a | absent |
| Application.Windows count after Run | n/a | n/a | 0 |

Flag pairs above mean `HasShutdownStarted/HasShutdownFinished`. Inside Started both flags were false; inside Finished they were true/false. The exact captured HWND was checked with Win32 `IsWindow`, independently of managed visibility.

Final strengthened runs passed 3/3 TUnit cases with no skips. Native journals are `%TEMP%\rpf-window-shutdown-26324-direct.log`, `%TEMP%\rpf-window-shutdown-25080-frame.log`, and `%TEMP%\rpf-window-shutdown-25576-app.log`. TRX files are `bin/Debug/net11.0-windows/TestResults/window-shutdown-{direct,frame,app}.trx`. The build passed with zero warnings/errors.

These observations distinguish dispatcher-native resource retirement from explicit `Window.Close` or `Application.Shutdown`. They do not establish behavior for explicit application shutdown, every Window property after dispatcher termination, browser hosts, or macOS/Linux native windows.
