# RPF preview release: status and known limitations

This is a **preview** for Windows 11 x64 and Fedora 45 x64. It is not a claim of full WPF 11 parity. macOS is not part of this preview; macOS code compiles where a host or workload is available but has never been run.

## What was verified

Verified on 16 December 2026 at commit `36a68650a` (Release, `net10.0` and `net11.0`):

| Project | Windows 11 | Fedora 45 |
|---|---|---|
| RPF.Presentation.Tests | 21,051 total, 0 failed, 179 skipped | 42,102 total (both runtimes), 0 failed, 242 skipped |
| RPF.Platform.Windows.Tests | 746 total, 0 failed, 4 skipped | 746 total, 0 failed, 98 skipped (Windows only cases) |
| RPF.Browser.Servo.Engine.Tests (real Servo engine, alias and live page tests on) | 472 of 472 | 472 of 472 (236 for each runtime) |
| RPF.Media.Tests | 9,250 total, 0 failed | 9,250 total, 0 failed |
| RPF.WindowsBase.Tests | 6,150 total, 0 failed | 6,150 total, 0 failed |
| RPF.Sdk.Tests | 3,010 total, 0 failed (one case failed once under load and passed alone) | 3,010 total, 0 failed |

The remaining test projects passed on both hosts; the per-project counts are in the commit history and in the inventory.

Genuine WPF 11 on the same Windows host was the oracle for imaging, fonts, interop, popups, window chrome, message boxes, the print dialog, session end, stylus gestures and RichTextBox clipboard behavior.

## Known limitations

These are listed in detail in [missing-api-by-assembly.md](missing-api-by-assembly.md).

- **Not implemented:** JPEG XR (WMP) encode (decoding is described in [jpeg-xr-decoding.md](jpeg-xr-decoding.md)); `System.Printing`, Ribbon and `ReachFramework` declared-only members. The text and item container patterns of native automation providers are wrapped but run only against in-process fakes on Linux, not against a native provider on Windows.
- **Needs services this project could not run:** rights management that requires an AD RMS server (seven entries); everything that requires macOS.
- **Behavior that differs from WPF or is unverified:** text shaping and hinting differ from WPF's native engine; some drawing differs at 96 DPI; `InkPresenter` high contrast, OLE data objects across processes, and some `DragDrop` payloads (Color, `BinaryFormatter`) are not verified.
- **Native AOT:** strict Native AOT publish of an application that uses the framework fails analysis (reflection and generic code paths). Do not rely on AOT support in this preview.
- **Performance:** benchmark and allocation evidence exists for selected areas only; it is not a general claim.
- **Additions to the WPF API:** RPF adds `IPopupWindowHost.TryGetPointerPosition`, an "HTML Format" clipboard entry for rich text, and other documented extras. Each is additive.

## How the engine tests are run

- **Windows:** put the folder of `servo_capi.dll` and the GStreamer 1.0 MSVC `bin` folder on `PATH` (the engine loads `libEGL.dll` and the GStreamer plugins by name), set `RPF_SERVO_ENGINE_PATH`, and for the alias and live page cases `RPF_SERVO_ENGINE_ALIAS_PATH` (a hard link of the engine) and `RPF_SERVO_LIVE_PAGE_TESTS=1`.
- **Fedora:** run one runtime at a time with `-f net11.0` and `-f net10.0`. Each test process held more than 12,000 threads during the run, so running both runtimes at once reached the thread limit of the host. Whether those threads are a leak in the engine tests or in the bridge has not been investigated.

Verified on Linux. Not verified on Windows or macOS.
