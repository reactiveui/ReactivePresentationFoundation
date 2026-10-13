# Desktop control validation record

This record covers the current ListBox, TabControl and Separator desktop batch. It separates implementation tests, compilation, benchmark evidence and native interaction. A successful check below applies only to the named runtime, host and fixture; it does not establish general WPF parity.

## Completed evidence

| Check | Result | Scope |
| --- | --- | --- |
| Presentation contracts | Linux Debian 13 x64, .NET 8–11: **616/616 passed per runtime** | Headless presentation semantics, including selection, duplicate occurrences, callback failures and weak source lifetime; not OS input or native window interaction. |
| XAML compiler contracts | Linux Debian 13 x64, .NET 10.0.12: **40/40 passed** | Compiler fixtures only. |
| Microsoft WPF XAML compile | `net10.0-windows` dashboard XAML compiled on Linux with **0 warnings and 0 errors** | Compile-only evidence; the Windows-targeted application was not executed. |
| Control microbenchmarks | **27 cases**; preflight at 16, 128 and 1,024 items; A/B/B/A comparison recorded | The comparison is between two local RPF development closures, not WPF. See [control benchmark report](control-benchmarks.md) for method, full table and limits. |

The broader `FrameworkElement` API inventory covers **185** Microsoft .NET 10 desktop types: **40 partial, 145 missing, 0 complete**. This is a declared API/member inventory. It is not a count of controls with verified behavior. The [control ledger](control-compatibility.md) describes current partial ListBox, TabControl and Separator behavior and known limits.

## Repository and package checks

The Release solution build passed with zero warnings and errors across .NET 8–11. The broad solution run passed **3,834 semantic tests**, with **8 Windows-only skips**. Its five application checks initially failed because the virtual display had exited, so that `verify` invocation exited nonzero; it is not recorded as an end-to-end passing command. After restarting Xvfb in a persistent session and correcting the new catalog probe's pause/filter setup, `tools/Build.cs -- smoke` passed **20 published application checks**, five each on .NET 8, 9, 10 and 11.

The two subsequent source-lifetime regressions passed alongside the entire presentation suite on all four runtimes: **616 tests per runtime**. They keep an observable source alive while collecting an abandoned, realized control tree, check dead-listener removal with a null event sender, and verify live source updates and source replacement. The garbage-collection helper has a method-scoped performance-analyzer exception because this regression requires deterministic collection; production code does not force collection.

Fifteen local preview packages use version **0.1.0-preview.0.63**. They contain Linux x64 native assets only; the other five RIDs were unavailable and explicitly skipped through `--allow-partial-native`. These are development packages, not a complete six-RID distribution. The affected presentation package was refreshed after the lifetime fix and passed the same **20 published application checks**. A partial-package inspection verified the fifteen IDs/shared version, repository licence/icon bytes, absence of native test helpers, and byte equality of the two Linux x64 native payloads with their production inputs; it does not replace the six-RID release inspector.

Local logs are under `artifacts/`: `desktop-full-verify.log`, `desktop-presentation-net{8,9,10,11}.0-final.log`, `desktop-packaged-smoke-final.log`, `desktop-packaged-smoke-lifetime-final.log`, `desktop-lifetime-pack.log`, `desktop-partial-package-inspection.json`, and `desktop-wpf-final-compile.log`. These generated files are not committed. The [benchmark report](control-benchmarks.md) includes a committed CSV with its measured closures and sample ranges.

## Remaining platform gates

- Windows and macOS execution of this batch is **pending**; neither runtime host was available here. Earlier repository checkpoints concern earlier source revisions.
- The Microsoft WPF dashboard and the same injected probe compiled for `net10.0-windows` on Linux with zero warnings/errors. They were not executed on Windows.
- Linux application hosting uses a real Rust/X11 window path on Xvfb. Programmatic catalog checks and synthetic input tests do not prove physical mouse/keyboard delivery or visual/theme parity.
- CI attempts that fail before test or application steps begin provide no runtime evidence. Do not count them as passed or failed control scenarios.

## Input evidence boundary

The tests that call the C# `WindowInputDispatcher` ([source](../src/RPF.Platform.Rust/WindowInputDispatcher.cs)) in `tests/RPF.Platform.Rust.Tests` inject synthetic pointer packets into the managed input dispatcher. They verify routing, hit testing and control behavior for those packets. They do not inject a physical mouse event, validate operating-system input delivery, or prove the complete `RustWpfWindow` native-host path. Record those as separate checks when exercised on a desktop host.

## Scope

This batch contains no browser changes. Portable `WebBrowser` and the optional Servo adapter are outside this record; Android and iOS validation are deferred. The evidence here concerns desktop controls and does not claim complete WPF compatibility, native theme parity, accessibility parity, virtualization, or performance superiority.
