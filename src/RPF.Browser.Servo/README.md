# RPF.Browser.Servo

Portable WebBrowser provider for an externally deployed Servo engine. The repository contains a managed C# bridge; the compatible Servo engine and its dependencies are built and deployed separately. ReactiveUI.RPF.Sdk selects this provider for portable WPF executable projects by default. Set `RPFEnableWebBrowser` to `false` to omit the reference and automatic registration.

The bridge enables Servo's WebGL 2 preference when creating the runtime. It requires the upstream preferences C API and reports a missing export if the supplied engine does not provide it. WebGL and audio also depend on the deployed engine and platform drivers.

Factory registration does not load native libraries. Creating a WebBrowser backend resolves the engine from `RPF_SERVO_ENGINE_PATH` (an absolute file path), then `runtimes/<current-rid>/native/<engine-library>` under the application directory, then beside the application. The engine filename is `libservo_capi.so` on Linux, `servo_capi.dll` on Windows, or `libservo_capi.dylib` on macOS. Missing engines produce a deployment diagnostic.

No engine or adapter binaries are included in the packages. Deploy the ABI-compatible external engine, its native dependencies, resources, licenses, and notices separately. The RPF MIT license covers the managed provider; it does not relicense Servo or its dependencies.

The engine must include RPF's independently written extension exports, including `rpf_servo_engine_capture_live`. A missing required export produces a deployment error.

For development diagnostics, set `RPF_SERVO_DIAGNOSTICS=1` before creating a browser. The engine writes console messages as JSON lines to standard error, tagged with the owning view token. Each view emits at most 128 records, each containing at most 8,192 UTF-8 bytes of message text. Normal operation performs no console formatting or output. Diagnostic text comes from the visited page and should be treated as untrusted; disable this option for routine deployment.

## Popup hosting

Portable hosts can opt into new windows with `SetBrowserNewWindowPolicy(true)` and poll `TryTakeBrowserPopup(width, height, out child)` on the owning UI thread. An adopted child retains its actual native document, opener and security context. Place that child in an independent `Window` or retained `TabControl` content; do not navigate it during initialisation. Observe `ObserveBrowserClosure()` or query `GetBrowserClosedState()` after pumping. Dispose a permanently removed child; temporary tab switching keeps it alive. Adoption does not make a child inherit the parent's new-window or dialog policy.

Synchronous script calls also publish child closure while pumping the engine. If a child closes before its result is available, the call throws `ObjectDisposedException` promptly instead of waiting for the script deadline. A result already delivered by the engine remains available. The parent browser stays usable, and closure observers receive the transition once. Linux genuine-engine gate `519` verifies both session evaluation and public `WebBrowser.InvokeScript` self-closure across .NET 8–11.

The engine retains at most sixteen unadopted children per parent. Disabling acceptance affects later requests and preserves accepted children. An optional `rpf_servo_engine_popup_pending` export lets the adapter avoid temporary native child setup during empty polls; older engines retain the existing take path. A [controlled local comparison](../../docs/browser-benchmarks.md) resolves an improvement for this path on .NET 10 and 11. Native allocation totals and overall application/browser performance remain unverified.

## Script dialog callbacks

Portable alert/confirm/prompt callbacks are verified in Linux genuine-engine gate `519`: 536 cases across .NET 8–11, no skips, with a clean managed build. This includes public WebBrowser handler registration, prompt data, callback failures, reentry guards, cleanup, self-closing scripts and execution deadlines. Windows `524` builds this engine-test project on all four TFMs; actual Windows/macOS engine execution remains unverified. Add `RPF.Presentation` through a project `<Using>` item to access `SetBrowserDialogHandler`. The handler receives a `BrowserDialogRequest` with `Kind`, untrusted `Message` and `DefaultValue`, and returns a `BrowserDialogResponse` with `Accepted` and optional prompt `Text`. Accepted empty text is distinct from cancellation. Unicode and embedded NUL are represented as UTF-8 data, rather than terminated strings.

Handlers execute synchronously on the owning thread during normal pumping and `InvokeScript`. They must not reenter, navigate, pump, evaluate scripts, dispose the same browser, close its owner or an ancestor, or request application/dispatcher shutdown. Handler failures cancel the current dialog before propagation. Presenter time is excluded from synchronous script deadlines. A null handler acknowledges alerts and cancels confirms/prompts; it does not present a default graphical dialog. Each native view has a bounded queue of sixteen requests and a 1 MiB packet/answer limit. Navigation or disposal retires old responders. The low-level session also exposes `DialogHandlingStates` through RPF's ReactiveUI.Primitives-backed property store.

This capability requires the optional dialog engine exports consumed by the managed bridge. It does not implement file pickers, permission prompts, authentication UI, a portable COM scripting object or complete browser dialog conformance.

This is an incomplete browser integration. Validate navigation, rendering, input, scripting, and security requirements against your actual deployment. It does not provide Internet Explorer COM compatibility or a general guarantee of WPF WebBrowser parity.

The dedicated [Native AOT smoke test](../../tests/RPF.Browser.Servo.Engine.Tests/AotSmoke/README.md) has been published and executed against the real Linux x64 engine on .NET 10 and .NET 11. It verifies rendered pixels, Unicode and embedded-NUL script callbacks, and frame ownership after deterministic view and runtime destruction. This is scoped evidence for the managed bridge; network navigation and broader browser conformance require their integration gates.

The provider calls the external Servo engine directly through its managed C# bridge. Deploy the compatible engine library and pass its absolute path; a separate `rpf_servo` adapter library is not required. The bridge keeps validated engine modules resident, owns each view and its buffers on the creating thread, and isolates unmanaged callback failures in the owner-thread mailbox.

Dispose every `ServoBrowserSession` on its creating thread, then call `ServoBrowserSession.ShutdownCurrentThreadRuntime()` on that same thread before it exits. Runtime shutdown rejects live views and prevents restarting that engine runtime. The provider does not run native resource destruction from a managed finalizer or promise cleanup of abandoned owner threads. The application browser runtime lifetime and engine test teardown perform this deterministic shutdown.
