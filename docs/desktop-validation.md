# Desktop control validation record

This record separates control semantics, compiler fixtures, retained raster checks, package inspection and native interaction. A result applies only to its named runtime, host and fixture. The earlier ListBox, TabControl and Separator checkpoint is retained below; the desktop interaction wave adds a new dated record rather than replacing its counts.

## Desktop interaction wave — 2026-10-14

The current wave covers repeated button actions, drag handles, grid resizing, masked input, transient help and popup ownership, plus the shared DesktopControlLab XAML compilation path. Local Linux evidence is:

| Check | Result | Scope |
| --- | --- | --- |
| Presentation contracts | **744/744 passed per runtime**, .NET 8, 9, 10 and 11 | Managed control semantics and lifetime fixtures; no physical operating-system input. |
| Rust platform contracts | **118 total per runtime: 116 passed, 2 skipped**, .NET 8–11 | Managed host and input fixtures. The skipped checks require Win32 native message ordering. |
| Skia contracts | **127/127 passed per runtime**, .NET 8–11 | Retained software-raster fixtures; these are not Microsoft WPF pixel-oracle comparisons. |
| SDK full suite | **184/184 passed**, .NET 10 | Full SDK contract suite on Linux. |
| Focused SDK compiler fixtures | **18/18 desktop-interaction and 19/19 linked-page checks passed on each of .NET 10 and 11** | Focused reruns; these are subsets, not additional tests to add to the .NET 10 full-suite total. |
| Native X11 popup protocol | **5/5 passed** under Xvfb | Native popup protocol checks; no physical keyboard or mouse demonstration. |
| SDK-only OperationsDashboard | **0 warnings, 0 errors**, strict Release build for .NET 8, 9, 10 and 11 | Local preview.0.89 packages and the shared lab source; compilation only, no fresh dashboard runtime interaction claim. |
| SDK-only DesktopControlLab | **0 warnings, 0 errors** in the Release build; **six scene PNGs and one report** from the Rust/X11 host | Local preview packages, .NET 10, real native hosting with programmatic scene changes and Skia capture of arranged content. |

The package inspection records **15 coherent local packages at 0.1.0-preview.0.89**. Their only native payloads are Linux x64 `librpf_native.so` and `librpf_window.so`. The inspection covers package versions, licensing, hashes, zip contents and exclusion of test helpers. It is not a complete six-RID distribution or release verification.

The published [validation manifest](validation/desktop-interaction-2026-10-14/validation.json) records exact evidence hashes and scopes. Full logs and package inspection remain ignored local artifacts:

- Presentation: `artifacts/interaction-presentation-scope-thumb-tests-net{8,9,11}.0-gate11.log` and `artifacts/interaction-presentation-scope-thumb-tests-net10-gate10.log`.
- Platform: `artifacts/interaction-platform-host-tests-net{8,9,10,11}.0-gate3.log`.
- Skia: `artifacts/interaction-skia-tests-net{8,9,10,11}.0-final.log`.
- SDK: `artifacts/interaction-sdk-full-tests.log`, `artifacts/interaction-sdk-DesktopInteractionCompilerTests-net{10,11}.0-final.log` and `artifacts/interaction-sdk-LinkedPageCompilerTests-net{10,11}.0-final.log`.
- Packages and sample: `artifacts/interaction-local-package-inspection.json`, `artifacts/interaction-local-pack-final.log`, `artifacts/interaction-sdk-lab-build.log` and `artifacts/interaction-sdk-dashboard-all.log`.

Earlier interaction logs with 735 presentation tests or 105 platform tests describe intermediate closures; they are not the latest counts above. No new broad-solution or twenty-application result is inferred from these selected suite runs.

### SDK lab captures

The six published captures are [baseline](validation/desktop-interaction-2026-10-14/baseline.png), [masked](validation/desktop-interaction-2026-10-14/masked.png), [alternate mask](validation/desktop-interaction-2026-10-14/alternate-mask.png), [resized](validation/desktop-interaction-2026-10-14/resized.png), [help](validation/desktop-interaction-2026-10-14/help.png) and [message](validation/desktop-interaction-2026-10-14/message.png). Review them with the [scene report](validation/desktop-interaction-2026-10-14/scenes.txt). The published copies preserve the local output bytes; they are not Microsoft WPF reference images.

The report records a six-code-unit password length, default mask U+25CF, configured Segoe UI at size 22, pane widths of approximately 629.33 and 314.67 DIPs, an 8-DIP divider, and open help/message states. It does not record plaintext or resolved fallback fonts. The probe assigns password, mask, grid width and open state directly. Its Skia captures show arranged control content, including the separate help/message content; they are not operating-system screenshots, physical typing/dragging evidence or WPF pixel comparisons.

## Historical ListBox, TabControl and Separator checkpoint

This earlier checkpoint is retained on **2026-10-14** for traceability. Its original run date was not recorded in this document. The following counts and package version describe that earlier source closure, not the current interaction wave.

### Completed evidence

| Check | Result | Scope |
| --- | --- | --- |
| Presentation contracts | Linux Debian 13 x64, .NET 8–11: **616/616 passed per runtime** | Headless presentation semantics, including selection, duplicate occurrences, callback failures and weak source lifetime; not OS input or native window interaction. |
| XAML compiler contracts | Linux Debian 13 x64, .NET 10.0.12: **40/40 passed** | Compiler fixtures only. |
| Microsoft WPF XAML compile | `net10.0-windows` dashboard XAML compiled on Linux with **0 warnings and 0 errors** | Compile-only evidence; the Windows-targeted application was not executed. |
| Control microbenchmarks | **27 cases**; preflight at 16, 128 and 1,024 items; A/B/B/A comparison recorded | The comparison is between two local RPF development closures, not WPF. See [control benchmark report](control-benchmarks.md) for method, full table and limits. |

The broader `FrameworkElement` API inventory covers **185** Microsoft .NET 10 desktop types: **40 partial, 145 missing, 0 complete**. This is a declared API/member inventory. It is not a count of controls with verified behavior. The [control ledger](control-compatibility.md) describes current partial ListBox, TabControl and Separator behavior and known limits.

### Repository and package checks

The Release solution build passed with zero warnings and errors across .NET 8–11. The broad solution run passed **3,834 semantic tests**, with **8 Windows-only skips**. Its five application checks initially failed because the virtual display had exited, so that `verify` invocation exited nonzero; it is not recorded as an end-to-end passing command. After restarting Xvfb in a persistent session and correcting the new catalog probe's pause/filter setup, `tools/Build.cs -- smoke` passed **20 published application checks**, five each on .NET 8, 9, 10 and 11.

The two subsequent source-lifetime regressions passed alongside the entire presentation suite on all four runtimes: **616 tests per runtime**. They keep an observable source alive while collecting an abandoned, realized control tree, check dead-listener removal with a null event sender, and verify live source updates and source replacement. The garbage-collection helper has a method-scoped performance-analyzer exception because this regression requires deterministic collection; production code does not force collection.

Fifteen local preview packages use version **0.1.0-preview.0.63**. They contain Linux x64 native assets only; the other five RIDs were unavailable and explicitly skipped through `--allow-partial-native`. These are development packages, not a complete six-RID distribution. The affected presentation package was refreshed after the lifetime fix and passed the same **20 published application checks**. A partial-package inspection verified the fifteen IDs/shared version, repository licence/icon bytes, absence of native test helpers, and byte equality of the two Linux x64 native payloads with their production inputs; it does not replace the six-RID release inspector.

Local logs are under `artifacts/`: `desktop-full-verify.log`, `desktop-presentation-net{8,9,10,11}.0-final.log`, `desktop-packaged-smoke-final.log`, `desktop-packaged-smoke-lifetime-final.log`, `desktop-lifetime-pack.log`, `desktop-partial-package-inspection.json`, and `desktop-wpf-final-compile.log`. These generated files are not committed. The [benchmark report](control-benchmarks.md) includes a committed CSV with its measured closures and sample ranges.

## Remaining platform gates

- Windows and macOS runtime execution remains **pending**. Win32 and Cocoa popup implementations exist; lack of runtime evidence is not the same as a missing implementation.
- Windows GNU cross-target Rust checking and strict Clippy passed. Supported MSVC native builds, native message ordering and Windows desktop interaction still require Windows validation.
- Both Apple architectures received Rust type/lint checks using an isolated dependency copy that bypassed foreign Objective-C compilation. These checks do not establish Apple SDK compilation, Objective-C ABI/linking or macOS execution. An earlier full cross-check was blocked by the unavailable macOS SDK.
- Linux hosting uses the real Rust/X11 path under Xvfb. Wayland transient surfaces remain unsupported. Desktop window-manager variations, physical keyboard/mouse delivery and theme parity remain pending.
- [Linux D-Bus transport](linux-dbus.md) is implemented and tested against private daemons. AT-SPI2 accessibility registration, the exported accessibility tree and complete WPF automation peers/providers remain unimplemented; desktop screen-reader validation is also pending. D-Bus transport support does not establish accessibility support.
- Earlier Microsoft WPF dashboard/probe compilation on Linux remains compile-only evidence; it provides no Windows execution or pixel-oracle result.
- CI attempts that fail before test or application steps begin provide no runtime evidence. Current results are local checks; unavailable hosted execution is not counted as a passing platform gate.

See [native popup validation](native-popups.md) for platform-specific scope and [desktop interaction controls](desktop-interaction-controls.md) for implemented behavior and limits.

## Input evidence boundary

The tests that call the C# `WindowInputDispatcher` ([source](../src/RPF.Platform.Rust/WindowInputDispatcher.cs)) inject synthetic packets into the managed dispatcher. They verify routing, hit testing and control behavior for those packets. Native protocol tests, the real X11 sample run and the programmatic scene captures add separate evidence, but none demonstrates physical mouse or keyboard delivery. Synthetic raster tests and sample images do not establish Microsoft WPF pixel parity.

## Scope

This record concerns desktop controls and does not claim complete WPF compatibility, native theme or accessibility parity, virtualization, or performance superiority. Browser, Android and iOS validation remain outside its scope. Work staged outside the live source projects is not included in the package or test evidence above.
