# Browser backend investigation

RPF has a partial portable `WebBrowser` implementation with a C# frontend and an independently written C# bridge around the external Servo engine. The current bridge lives in `src/RPF.Browser.Servo`; it calls the compatible engine C API directly and requires no separate `rpf_servo` adapter library or native cleanup shim. Genuine-engine execution and strict Native AOT probes passed on Linux x64 for .NET 10 and 11; see the [current validation receipt](../validation/current/linux.md). The investigation below records earlier Rust-adapter revisions. Native Windows builds continue to use Microsoft WPF. See the [current completion assessment](browser-compatibility.md) and [provider deployment guide](../src/RPF.Browser.Servo/README.md) for behavior, deployment requirements and remaining gaps.

## Historical investigation — 13 October 2026

The investigation and initial checkpoints below describe their recorded source revisions. Statements about pending implementation or tests are historical; use the current assessment above to determine today's support. They do not establish complete WPF compatibility or engine support on untested platforms.

The approved direction is an independently authored RPF C# control and versioned platform adapter around Servo as a separately licensed third-party dependency. Embedding Servo is not an independent implementation of the browser engine. RPF must retain the engine's notices and inventory the actual bundled dependencies before packaging it.

Windows COM document interfaces, ActiveX hosting and HWND interoperability may remain Windows-only, as approved on 13 October 2026. Native Windows builds retain Microsoft WPF behavior. Portable navigation, rendering, keyboard/mouse input, history and scripting remain compatibility goals; Windows-only dependencies must receive specific build diagnostics.

## Platform evidence

| Platform | Upstream evidence | RPF integration status |
| --- | --- | --- |
| Windows | Listed development target in the [Servo README](https://github.com/servo/servo) | Adapter builds and ABI/managed tests pass; actual engine rendering not run |
| Linux | Listed development target | Real managed-session HTML/RGBA and RPF Window visual-tree rendering tests pass on .NET 8–11; interactive input remains pending |
| macOS | Listed development target | No local host; adapter and engine integration unverified |
| Android | Development target; [release assets](https://github.com/servo/servo/releases/tag/v0.7.0) include Android distributions | No RPF mobile browser host or device verification |
| iOS | Not listed as an upstream development target | Separate feasibility work; no support claim |

The observed latest release is v0.7.0. Its existence does not establish a stable embedding ABI or support for each WPF browser feature. The [LTS policy](https://book.servo.org/embedding/lts-release.html) describes best-effort maintenance, an evolving API and no security guarantees. The first integration should exercise local, trusted application content.

## Interop and rendering

Upstream already supplies [servo-capi](https://github.com/servo/servo/tree/main/ffi/capi), a Rust `cdylib` wrapper. Its [README](https://github.com/servo/servo/blob/main/ffi/capi/README.md) describes stable ABI support as a goal, not a present guarantee. Evaluate this API before maintaining an entire duplicate wrapper. Pin an exact engine revision and place an RPF-owned, versioned adapter boundary around whichever upstream API is selected.

The inspected [v0.7.0 C API](https://github.com/servo/servo/tree/v0.7.0/ffi/capi) is still narrow: the WebView exports build, load, paint, screenshot and release; the delegate exposes load status and frame readiness. It does not provide the complete input, resize, history, navigation-cancellation and script-evaluation surface needed by the first gate below. Use the Rust embedding API for those operations, or add independently authored adapter exports around it. The [v0.7.0 assets](https://github.com/servo/servo/releases/expanded_assets/v0.7.0) do not list a desktop C API library package; do not assume the desktop demo executable is an embeddable library. Its pinned [toolchain](https://github.com/servo/servo/blob/v0.7.0/rust-toolchain.toml) is Rust 1.97.1. Local browser build prerequisites need separate verification from RPF's existing Rust window build.

C# should own WPF-facing dependency properties, reactive hooks, navigation state and event delivery. Rust should own native handles, the engine's thread-affine lifecycle, native surfaces and input translation. Queue work onto the owning UI sequencer; do not block it waiting for callbacks that require the same event loop. Preserve pointer/length ownership, explicit release and shutdown rules across the ABI, and prevent exceptions or unwinding from crossing it.

The renderer must integrate a real browser surface with clipping, DPI, resize, focus, keyboard and pointer input. Prefer GPU composition where the presentation host supports it; full-frame managed bitmap copies are a correctness fallback whose cost must be measured. Current RPF's pixel window host does not by itself provide a proven Servo GPU composition path.

Servo is not exclusively Rust internally. The [C API manifest](https://github.com/servo/servo/blob/main/ffi/capi/Cargo.toml) selects bundled FreeType and Windows EGL dependencies, and the [build policy](https://book.servo.org/embedding/lts-release.html) specifies a C/C++ toolchain requirement. Its JavaScript and graphics dependency graph also needs review. These remain third-party dependencies; any new first-party RPF native code must be Rust. [Embedding documentation](https://book.servo.org/embedding/overview.html) separately describes resources and optional desktop GStreamer media dependencies. Keep the browser package opt-in to avoid this cost for applications without a browser.

## WPF API boundary

| WPF capability | Implementation work or limitation |
| --- | --- |
| `Source`, `Navigate`, history, `Refresh` | Map actual engine requests and callbacks; verify redirects, failures and history ordering |
| `Navigating` cancellation | Decide navigation before it is accepted; test frame and redirect behavior |
| `Navigated`, `LoadCompleted` | Establish event ordering and URI semantics using executable fixtures |
| `NavigateToString`, `NavigateToStream` | Owned content origin, encoding, resource resolution and stream lifetime |
| `Document` | [WPF exposes the MSHTML COM document](https://learn.microsoft.com/en-us/dotnet/api/system.windows.controls.webbrowser.document?view=windowsdesktop-10.0); Servo does not supply that COM identity |
| `ObjectForScripting` | [WPF's COM-visible `window.external`](https://learn.microsoft.com/en-us/dotnet/api/system.windows.controls.webbrowser.objectforscripting?view=windowsdesktop-10.0) requires an independently implemented host-call transport and marshalling |
| `InvokeScript` | [Synchronous WPF return values](https://learn.microsoft.com/en-us/dotnet/api/system.windows.controls.webbrowser.invokescript?view=windowsdesktop-10.0) differ from Servo callback evaluation; async extension support cannot be described as exact synchronous parity |
| Stop, printing, ActiveX, IE-specific behavior | Unverified; arbitrary Windows COM/ActiveX implementations are not portable |

Portable browser compatibility diagnostics must identify unsupported usage. A managed DOM proxy or asynchronous scripting extension must not silently masquerade as the Windows COM implementation. Native WPF remains available for the Windows backend.

## First executable gate

The current source-build helper targets Servo v0.9.0 and is invoked from the repository root with `dotnet run tools/BuildServoEngine.cs`. It requires Servo's platform build dependencies and a Rust toolchain; `-- --system-rust` selects an existing matching toolchain. The helper places the engine, provenance and Servo's own notices under `artifacts/servo-engine/<rid>`. Windows builds also stage the ANGLE libraries. GStreamer and other transitive runtime dependencies and their notices must be supplied separately. A successful build alone does not establish browser behavior or a complete distributable dependency closure; run the genuine-engine tests on each target platform. The historical results below refer to earlier versions and do not establish v0.8.0 compatibility.

Set `RPF_SERVO_BUILD_CACHE` to an absolute directory to select the source and Cargo cache. On Windows, a short path can reduce native tool path and command-line lengths. The helper verifies the source revision and rejects a modified checkout before applying its temporary patches.

The source build restores WebGL user read and draw framebuffer bindings and default framebuffer read/draw routing after presentation and canvas resizing, including when the default drawing buffer is not retained. The separate `preserveDrawingBuffer` pixel-retention issue remains under investigation; binding restoration alone does not establish that retained color, depth, or stencil contents survive presentation.

A disposable Windows ANGLE probe reported RGBA8, depth 24, stencil 8 and zero samples for this host's default framebuffer; other selected driver configurations may differ. Two complete two-sample framebuffers produced `INVALID_OPERATION` when blitted to a multisampled draw target. A retention implementation therefore cannot assume that copying a resolved single-sample scratch buffer back to every OpenGL ES surface preserves multisampled content. The [OpenGL ES 3.1 specification](https://registry.khronos.org/OpenGL/specs/es/3.1/es_spec_3.1.pdf) documents the corresponding blit restrictions. A scratch-buffer prototype passes the current single-sample tests but still needs format and error-path handling before deployment.

The source build returns a missing WebGL swap chain as an error through Servo's resize reply channel instead of continuing to publish an image as though the resize succeeded. Servo currently logs that error internally; this is not a user-facing notification. Other resize and context-loss failure paths still need investigation, and this change does not implement WebGL context-loss recovery.

The `ServoShowcaseAudioEngineTests.RealToneContextStartsAndStops` test can keep its tone running for an external output observation. Set `RPF_SERVO_AUDIO_OBSERVE_SECONDS` to an integer from 1 through 20; the default is zero. The test checks the audio context state, not speaker output. On Linux, `tools/ObserveBrowserAudio.cs` can measure the selected process's PulseAudio stream without saving raw audio; it requires the owning process ID and sink-input ID.

In a Fedora 45 run with the v0.8.0 engine, the genuine-engine suite exposed a lost initial pointer move when hit testing raced scene publication at device scale 2. The focused scaled-input cases passed in isolation, but the full-suite failure remains unresolved. Do not treat a successful engine build or the isolated test as proof of complete input behavior.

### Servo v0.9.0 verification

On 13 December 2026 the v0.9.0 source build was verified with the genuine-engine suite (`tests/RPF.Browser.Servo.Engine.Tests`, net11.0), which passed 232 cases with 4 live-page cases skipped on both hosts:

- **Fedora 45 (WSL2, KWin session):** build with `--features servo/webgl,servo/media-gstreamer`; the aliased-engine-path case needs `RPF_SERVO_ENGINE_ALIAS_PATH` to name a hard link of the engine library.
- **Windows 11 x64:** MSVC build with Visual Studio's C++ workload and Windows SDK 10.0.26100, LLVM (`LIBCLANG_PATH`), pkgconf and the GStreamer 1.28.9 MSVC runtime and developer files (`GSTREAMER_1_0_ROOT_MSVC_X86_64`, `PKG_CONFIG_PATH`). The helper pins the Rust host to the MSVC triple; a GNU host compiles build scripts with MinGW and fails. The engine directory and GStreamer's `bin` must be on `PATH` when the engine loads, otherwise ANGLE's `libEGL` is not found and WebView creation fails. The five live-page cases (`RPF_SERVO_LIVE_PAGE_TESTS=1`) also passed on Windows.

Servo v0.9.0 requests `/favicon.ico` after each document, so loopback fixtures must answer it without counting it as a navigation request. Legacy pointer events carry the engine's shared keyboard modifier state; tests that press a modifier release it before finishing. macOS is not verified.

Create and destroy a real embedded WebView, load a local HTML fixture, render inside an RPF window, resize, send keyboard and pointer input, observe title/load/navigation changes, cancel a navigation and asynchronously evaluate a scalar function. Run this on Windows and Linux before expanding the control. macOS requires a host; Android requires a device or emulator; iOS requires a separately verified engine/host route. A fake engine, external browser launch or standalone screenshot is not embedded-control verification.

Before packaging, inspect the resulting native closure and size, include applicable [MPL 2.0](https://github.com/servo/servo/blob/main/LICENSE) and dependency notices, test disposal and callback races, and measure frame submission and allocations. No Servo implementation files have been imported into RPF as part of this investigation.

## Experimental adapter verification

The independently written adapter is in `native/rpf-servo`; `abi.md` defines its versioned boundary. The C# Native AOT replacement preserves this boundary; its migration and current validation status are recorded in [the migration report](rust-native-aot-migration.md). The C# session in `src/RPF.Browser.Servo` composes RPF's reactive property store for requested URI, raw native load status and owned RGBA frames. It requires an externally supplied engine library. The managed provider, its tests and the native adapter project are included in the solution; deployment still requires the separately supplied Servo engine.

On 13 October 2026, the adapter built with strict Clippy on Windows and Linux without warnings. Each host passed **52 TUnit cases across .NET 8–11**, covering ABI layout, argument validation, real native failure paths, frame ownership and notification recovery. Those unit cases do not load an engine. A regression first reproduced twelve delivery failures; the fix retains undispatched notifications when an observer throws and defers screenshot errors until the remaining batch is delivered. Fresh coverage reports no missed lines in `ServoNotificationQueue.cs` or `ServoFrame.cs`; other defensive and platform paths remain incompletely covered.

Build the first-party native adapter from the repository root with `dotnet run tools/BuildServoAdapter.cs`, then run `dotnet test --project` with the absolute path to `tests/RPF.Browser.Servo.Tests/RPF.Browser.Servo.Tests.csproj` and `-c Release`. An absolute project path avoids a relative-path discovery issue in the installed preview SDK. No embedded RPF browser control, WPF WebBrowser parity, macOS or mobile success is claimed by these interop tests.

For the initial Linux engine gate, `dotnet run tools/BuildServoEngine.cs` checks out the pinned release in the external `~/.cache/rpf/servo` cache, verifies its revision and clean state, installs the explicit minimal Rust toolchain, and builds with two Cargo jobs. Install the [upstream Linux compiler dependencies](https://book.servo.org/building/linux.html) first. The helper copies the resulting C API library and SHA256 provenance into ignored `artifacts/servo-engine/<rid>`; it does not alter the SDK package graph or bundle the engine's runtime dependency closure. An existing modified checkout is preserved and rejected.

The separate `tests/RPF.Browser.Servo.Engine.Tests` project requires `RPF_SERVO_ENGINE_PATH` to identify that absolute library path. Restore the project after changing its TFMs, then run `dotnet test --project` with its absolute project path and `-c Release`, after building both native libraries. The Linux headless test host uses `LIBGL_ALWAYS_SOFTWARE=1`, `GALLIUM_DRIVER=llvmpipe` and `EGL_PLATFORM=surfaceless` for Mesa software rendering. Its local HTML fixture checks completed loading, exact blue and red RGBA samples, a frame sequence and frame ownership after disposal. A missing engine fails the gate.

The pinned engine built locally in 12 minutes 38 seconds and produced a library of approximately **146 MiB**, plus system-library dependencies. Its upstream compilation emitted **26 warnings**; none were suppressed or patched in RPF. This external prototype build is separate from the warning-free RPF solution and native adapter builds. Engine distribution, notices, size and upstream diagnostics require further work before packaging.

The real Linux engine fixture passed on **all four runtimes, .NET 8–11**. It first reproduced white frames: immediate navigation was accepted by the C API but rejected internally because the browsing context did not yet exist. The independent adapter now retains the latest requested URL until the initial context completes and submits it from the owning pump thread. UTF-8/NUL validation is immediate; queued engine syntax errors surface from pump. Raw native load statuses include the initial blank document, so they are not WPF navigation-completion events for `RequestedUri`. Optional `RPF_SERVO_DIAGNOSTICS=1` initializes engine logging once per process, with filters in `RUST_LOG`.

The experimental `ServoFramePresenter` displays a session's owned frame through an RPF `Window` visual tree and Skia. Its dependency property has render-specific metadata: changes at the same dimensions preserve measurement, while changes in dimensions invalidate it. An immutable `RgbaBitmapSource` uploads pixels directly; no PNG encoding or decoding occurs in this path. Feed `session.LastFrame` to `presenter.Frame` after pumping on the owner UI thread. The presenter does not own or pump the session.

Real Linux engine frames pass through this complete drawing pipeline on .NET 8–11, including correct blue/red colors and use after session disposal. This is offscreen visual-tree evidence; it does not establish an interactive browser window or a WPF-shaped `WebBrowser` control.

The pinned public [Servo WebView API](https://raw.githubusercontent.com/servo/servo/v0.7.0/components/servo/webview.rs) exposes physical resize, DPI, engine history, current URI and reload. The independently authored `native/rpf-servo/engine-extension.rs` exports those operations from inside the external C API crate. This avoids passing Rust object layouts between separately compiled libraries. `BuildServoEngine.cs` temporarily includes that module, restores the verified clean checkout even after compilation fails, and records both engine and module hashes. Existing external engines can still render with the original ABI; missing extension operations fail explicitly.

Managed `Resize`, `CanGoBack`, `CanGoForward`, `CurrentUri`, `GoBack`, `GoForward` and `Reload` use actual engine state. `RequestedUri` continues to mean the last explicit load request. These APIs are experimental and are not yet a WPF navigation event mapping. Reload has no cache-bypass argument. The public Servo request API currently exposes additional headers without a POST body; POST navigation and WPF's `Refresh(true)` semantics require further work. The full delegate can only be supplied during WebView construction, so cancellable navigation and richer notifications need a new independent builder adapter.

The real Linux fixtures now verify actual current URI and history traversal, reloading changed HTML, resizing to 160×120 physical pixels with a device scale of two, concurrent distinct views, disposal while capture is pending, reopening after all views close, and owned frames after disposal. All three fixtures pass on .NET 8–11, and the hosts exit successfully. Static review is additional evidence, not a substitute for these engine runs.

Servo's process-global options require one runtime per loaded engine module. Views share that runtime on its owning thread. Another thread cannot create a second runtime for that module; use a common UI sequencer. Opaque callback tokens resolve through weak mailbox registrations, so callbacks arriving after disposal safely return. Close every view, then call `ServoBrowserSession.ShutdownCurrentThreadRuntime()` on the same thread before process exit. This final shutdown cannot be followed by a new engine initialization in the same process. Native Windows builds continue to use WPF and do not acquire this experimental lifecycle.

Windows/macOS engine runs, interactive input, string/stream navigation, WPF browser event mapping and SDK browser packaging remain required. The engine and all implementation sources remain external dependencies; no upstream implementation was copied into first-party RPF source. No claim that this path is faster than WPF has been measured.

## Saved scripting build checkpoint

At the requested pause on 13 October 2026, the optional managed adapter and both browser test projects build on Windows for .NET 8–11 with zero warnings and errors. The first-party Rust adapter builds with strict Clippy on Windows and Linux; the independent evaluation extension also compiled within the pinned external engine. Primitive kinds and length-delimited text use a separate 40-byte packet; frame/event ABI remains unchanged.

EvaluateJavaScriptAsync is experimental and requires owner-thread pumping for delivery. Cancellation abandons delivery and does not promise to stop script execution. Accepted navigation invalidates pending requests; disposal faults them. Composite/DOM reference results currently fail explicitly. WPF-compatible synchronous InvokeScript and its argument conversions are still required.

Six new real scripting fixtures, one engine-alias regression and four ABI/value unit fixtures compile but have not been executed. The earlier 12-pass real-engine gate predates these changes. The alias regression requires RPF_SERVO_ENGINE_ALIAS_PATH, a different hardlink to the engine identified by RPF_SERVO_ENGINE_PATH. See [the paused checkpoint](work-checkpoint.md) for verification commands and remaining work.

## Rust minimization audit against Servo v0.9.0

Every authored Rust module and pinned-source edit was compared with the v0.9.0 tree on 13 December 2026. None could be removed; the engine stays the same size.

- Delay (`engine-audio-delay.rs`, `engine-audio-delay-graph.rs`, `engine-dom-delay.rs`): v0.9.0 now ships its own `DelayNode` with a reader and writer. The delay extensions were removed in a trial build and the Web Audio engine tests rerun on Windows. Upstream failed 3 of 20: `DelayNaNModulationUsesStandardDefault`, `DelayFeedbackOfflineRenderingProducesDecayingEchoes` and `DelayFeedbackRetainsAudioAndParameterDependencyOrdering`. The patches stay.
- Compressor: upstream has no `DynamicsCompressorNode` (the factory is commented out in the IDL), so the module stays.
- WaveShaper: upstream has the audio-thread node but no DOM node. Its oversampling and zero-sample handling are still wrong, so the DSP fixes and the DOM adapter stay.
- Navigation payloads: upstream `UrlRequest` carries a URL and headers only, with no method or body. The payload modules stay.
- Pointer cancellation: upstream cancels only touch input, so the mouse cancellation module stays.
- Text input: upstream `ImeEvent::Commit` has no key-stroke correlation or cancellation semantics, so the commit path stays.
- C ABI shims (`engine-extension.rs`, dialogs, popups, frames): upstream's `servo-capi` exposes only options, preferences, rendering context, WebView create, load, paint, resize and screenshot, so every RPF entry point stays.

Re-run this audit when the pinned Servo revision changes. Rust is the only language that can patch the engine, so the managed (Native AOT C#) side keeps everything outside the engine.
