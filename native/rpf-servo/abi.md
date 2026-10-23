# Experimental RPF Servo adapter ABI v1

This is an independently written Native AOT C# adapter for the published Servo v0.7.0 C API and the guarded RPF engine extensions. The portable WebBrowser provider packages the first-party adapter; the upstream Rust engine remains an externally deployed, separately licensed dependency.

The managed provider owns validation, observable state through RPF.Core/ReactiveUI.Primitives, UI scheduling and managed pixel lifetimes. The Native AOT adapter owns engine handles, callbacks, thread affinity and the native frame mailbox. The native exports, packet layouts and ABI version remain unchanged. No upstream implementation is copied into the adapter.

Build the adapter on the target operating system with `dotnet run tools/BuildServoAdapter.cs`; it stages the existing platform-specific `rpf_servo` filename and a source/binary provenance manifest. Native AOT libraries must remain loaded for process lifetime. The original Rust adapter is retained only as a differential test oracle under `tests/fixtures/servo-adapter-rust`. Historical genuine-engine gates below used the Rust adapter; they do not establish genuine-engine execution of its C# replacement.

## Exports

All functions use the C calling convention. Strings are strict UTF-8 pointer/length pairs, with no embedded NUL. Lengths and capacities use native `size_t` (`nuint` in C#). Handles use `uint64_t`; zero is invalid. Caller-provided pointers must address valid memory for the stated size.

| Export | Parameters | Result |
| --- | --- | --- |
| `rpf_servo_abi_version` | none | `uint32_t`, currently 1 |
| `rpf_servo_event_size` | none | `uint32_t`, currently 32 |
| `rpf_servo_open` | path pointer, path length, `uint32_t` width, height, output handle pointer | status |
| `rpf_servo_close` | handle | status |
| `rpf_servo_popup_enable` | handle, `uint32_t` enabled (0 or 1) | status; optional engine capability is required |
| `rpf_servo_popup_take` | parent handle, `uint32_t` width, height, output child handle pointer | 1 transfers a child, 0 means empty, negative means failure |
| `rpf_servo_is_closed` | handle | 1 means native closure, 0 means open, negative means failure |
| `rpf_servo_load` | handle, URL pointer, URL length | status |
| `rpf_servo_pump` | handle | status |
| `rpf_servo_next_event` | handle, ABI version, packet size, output event pointer | 1 for an event, 0 if empty, negative on error |
| `rpf_servo_copy_frame` | handle, output bytes pointer, capacity, output written length pointer | 1 for a copied frame, 0 if empty, negative on error; insufficient capacity retains the frame |
| `rpf_servo_resize` | handle, uint32 width, height, float scale | status |
| `rpf_servo_history_flags` | handle, output uint32 flags pointer | status; bit 0 back, bit 1 forward |
| `rpf_servo_traverse` | handle, int32 direction (-1 back, +1 forward) | status; unavailable traversal is -8 |
| `rpf_servo_reload` | handle | status |
| `rpf_servo_current_url` | handle, output bytes pointer, capacity, output required size_t pointer | status; strict UTF-8 without trailing NUL |
| `rpf_servo_last_error` | output UTF-8 bytes pointer, capacity | required capacity including trailing NUL; null/zero queries the size |

Open/load/pump/close return zero on success. Negative statuses: invalid argument -1, missing engine -2, missing export -3, invalid handle -4, wrong thread -5, rendering context failure -6, insufficient buffer -7, engine failure -8, screenshot already pending -9, queue overflow -10, caught adapter panic -11. Error text is retained per thread.

Engine paths must be absolute. Width and height are between 1 and 4096 inclusive. Engine libraries must come from the pinned upstream release; symbol presence alone cannot prove binary provenance. Library loading must use an explicit path. Keep initialized engine libraries resident while their native threads/TLS may still refer to them.

Popup support starts disabled for each view. Accepted children are created synchronously through Servo's opaque auxiliary builder, retaining its document, origin and opener rules. Each parent holds at most sixteen unadopted children in minimal 1×1 software contexts. Disabling policy affects subsequent requests; overflow denies the new request while retaining accepted children. Adoption resizes the existing context and transfers an independent handle on the same owner thread, sharing the runtime. The caller must close adopted handles. Parent disposal releases unadopted children. Engine closure leaves an adopted handle available for closure queries and explicit disposal, while paint/capture/input are stopped. These new lifecycle paths require their separate actual-engine verification; ordinary operation does not require older engines to expose popup capability.

Creating a WebView does not synchronously create its browsing context. Until the initial context completes, load accepts and owns the latest requested URL; pump submits it after readiness. UTF-8 and NUL validation remains immediate; an engine URL-syntax rejection for a queued request is reported by pump. Native load notifications include the initial blank document and must not be equated with completion of the managed requested URI.

`RPF_SERVO_DIAGNOSTICS=1` enables the engine's own logging initializer once per process. `RUST_LOG` controls its filters. This experimental diagnostic assumes RPF owns logging initialization; callers must not independently initialize the same engine logger.

## Event packet

Sequential C layout, 32 bytes: `uint32_t version`, `uint32_t kind`, `int32_t status`, `uint32_t width`, `uint32_t height`, `uint32_t sequence`, `uint64_t byte_length`. Kind 1 is an unchanged native load status; kind 2 is an available RGBA frame; kind 3 is a screenshot error. Do not invent WPF navigation-completion semantics from these notifications.

Pixels are tightly packed RGBA8888, width × height × 4 bytes, with bounded dimensions and checked arithmetic. The mailbox holds at most the latest frame. Frame events must describe that frame; replace obsolete frame events when replacing pixels. Preserve load-event ordering. Bound queued events and report overflow explicitly.

## Lifecycle

Create, load, pump, read and close occur on the same owning UI thread. Cross-thread operations return an error without accessing a thread-affine engine. C# observers run after native calls return. Pump invokes the actual engine event loop, paints invalidated content and requests a screenshot when no capture is pending; no fabricated frames or fake engine fallback.

One Servo runtime is cached per canonical engine library on its first owning thread. All WebViews for that engine share it, including sequential opens after the last view closes. A second thread cannot create a runtime for the same engine and receives -5. The runtime stays alive until its owning thread exits; its permanent owner registration prevents reinitialization after thread exit because Servo's process-global options cannot be reset. A successful engine initialization is retained even if subsequent WebView setup fails.

Callback user data is a monotonic opaque identifier resolved through an owning-thread weak mailbox registry, never an allocation pointer. Close marks its mailbox closed, releases the WebView while that mailbox remains alive, then removes its callback registration and releases mailbox storage immediately. Late delegate or screenshot callbacks safely miss the registration, including cancelled captures that never complete. Thread-local teardown also rejects callbacks after the registry is destroyed. Copy callback-owned pixels before returning. Do not hold mailbox borrows while invoking engine functions that can call back. Pumping one session advances the shared engine and can enqueue notifications for other views. Reject stale handles and duplicate closes safely. Catch adapter panics at exported boundaries; upstream failures crossing their own C ABI are outside that guarantee.

## Initial scope

Software rendering, URI loading and native load/frame notifications form the first implementation slice. Optional resize, history, reload and current URL queries use the separately compiled first-party engine extension described below. Keyboard/pointer input, cancellation, title and script evaluation require additional upstream Rust API integration. No complete browser compatibility or performance claim follows from compilation or missing-library tests. A real engine/HTML/frame fixture remains required on each claimed platform.

API references: [C API](https://github.com/servo/servo/tree/v0.7.0/ffi/capi), [software context](https://github.com/servo/servo/blob/v0.7.0/ffi/capi/rendering_context.rs), [callbacks](https://github.com/servo/servo/blob/v0.7.0/ffi/capi/webview_delegate.rs), [WebView ownership](https://github.com/servo/servo/blob/v0.7.0/ffi/capi/webview.rs).

## Optional external engine extension

`engine-extension.rs` is independently authored MIT code compiled as a module inside the external Servo v0.7.0 `servo-capi` crate, using its existing `servo_api` and `dpi` dependencies. It is not a separate dynamically loaded library. The external engine build must add that module and export its five C functions. The extension depends only on published Rust WebView methods; it contains no copied upstream implementation. This modified external build is provisional and is not distributed or packaged by RPF.

The adapter resolves extension symbols optionally: an ordinary pinned C API engine still opens and supports the original operations. An extension operation with a missing symbol returns -3 and identifies the exact missing export. ABI version remains 1 and event packets remain 32 bytes.

All five adapter operations validate the session and its owning thread before calling the engine. Resize bounds are 1..4096 physical pixels and scale must be finite and positive. History flags and current URL come directly from the engine. Traversal moves one entry; no managed history is fabricated. Reload calls the public parameterless method and does not claim cache bypass.

Current URL accepts null output with zero capacity as a successful length query. A zero-length result means the engine has no URL. With insufficient nonzero capacity it returns -7 and the required byte length, without partially writing the buffer. The caller may retry because navigation can change the required length. No NUL is included.

Successful resize, traversal and reload request fresh paint/capture. A screenshot already in flight is discarded when its callback arrives, then a new capture is requested. Previously published frame bytes remain associated with their original event dimensions until consumed or replaced by a valid new frame. An accepted operation is not proof that layout, navigation or screenshot completion has occurred.

The five engine exports use a live capi `WebView*` on the owning thread: `rpf_servo_engine_resize(view, width, height, scale) -> int32`, `rpf_servo_engine_history_flags(view) -> int32` (nonnegative flags), `rpf_servo_engine_traverse(view, direction) -> int32`, `rpf_servo_engine_reload(view) -> int32`, and `rpf_servo_engine_current_url(view, output, capacity) -> intptr` (required UTF-8 length, -1 on error). Engine status calls return 0 on success except history flags; invalid arguments return -1, unavailable history returns -8, and caught panics return -11. URL queries return -1 for caught panics. These guards cannot make arbitrary dangling pointers safe.

Public API reference: [Servo v0.7.0 WebView](https://github.com/servo/servo/blob/v0.7.0/components/servo/webview.rs).

`rpf_servo_shutdown_thread() -> int32` permanently releases all engine runtimes owned by the calling thread. It requires every view on that thread to be closed; otherwise it returns -6 without releasing the runtimes. No mailbox borrow is held during engine release. The owner registry remains registered because Servo's process-global options cannot be initialized again. Call this final shutdown from the UI owner thread before process exit to stop native worker threads cleanly. The managed entry point is `ServoBrowserSession.ShutdownCurrentThreadRuntime()`.

## Optional dialog and idle-popup capabilities

`rpf_servo_engine_popup_pending(token) -> int32` is an optional owner-thread query: zero means no transferable child can be pending, one is conservative availability and negative means failure. It neither spins Servo nor adopts a view. Closed/stale queued entries may report availability; the authoritative take operation still discards them. Engines without this export use the existing adoption path. All parent, pointer and viewport validation still occurs before the adapter's empty return.

The adapter adds these optional-dialog operations:

| Export | Parameters | Result |
| --- | --- | --- |
| `rpf_servo_dialog_enable` | handle, `uint32_t` enabled | zero on success |
| `rpf_servo_dialog_next` | handle, output request ID, UTF-8 buffer, capacity, output required length | one for the oldest request, zero when empty, -7 for insufficient capacity |
| `rpf_servo_dialog_respond` | handle, request ID, `uint32_t` accepted, UTF-8 text pointer, byte length | zero on successful consumption; negative for stale/invalid responses |

Corresponding engine exports use `rpf_servo_engine_dialog_*` names and the registered view token. Requests use JSON fields `kind` (1 alert, 2 confirm, 3 prompt), `message` and `defaultValue`. Required length excludes a terminator. Read retains the front request until a response consumes it; only that exact request can be answered. The queue has sixteen entries per native view, with a 1 MiB packet/answer bound. Null/zero answer text means empty text. Accepted empty prompt text differs from canceled null; embedded NUL is supported. Unhandled/retired responders use Servo's public default acknowledgement/cancellation behavior.

Dialog callbacks do not dispatch ordinary navigation/frame notifications during synchronous evaluation. The managed owner loop drains them explicitly, and rejects reentrant operations on the presenting view. Foreign callbacks run after queue/mailbox borrows are released. Linux gate `499` verifies the current exports and public frontend in 528 genuine-engine cases across .NET 8–11, with no skips. This does not establish complete graphical browser dialog support or engine operation on other platforms.
