# Dashboard media and 3D lab

Open **Media and 3D lab** in OperationsDashboard, or in its **Interaction lab**, to exercise the same shared C# window. It opens on demand and closes with its owner. Configure the local package feed and SDK using the repository setup instructions, then run:

```sh
dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -f net10.0 -p:RPFBackend=Portable
```

Microsoft WPF uses `-f net10.0-windows -p:RPFBackend=WindowsWpf` on Windows. The shared source uses ordinary WPF APIs. Portable native media and viewport use additionally requires the compatible optional Rust engine modules and their dependencies; installing the managed adapters alone does not provide them.

## Scene commands

The initial scene contains 48 cube towers and a floor. All 49 mesh instances share one frozen cube with 24 independently normaled vertices. Diffuse/specular materials, ambient/directional lights, perspective/orthographic cameras, projected triangle picking and a repeating rotation animation exercise actual scene APIs. **Replace shared scene resources** switches between 48 and 96 towers; public scene replacement accepts 1–192 towers. These are model counts, not rendered-frame counts.

Run either bounded scenario to schedule 120 owner-thread mutation/layout updates. The resource scenario replaces geometry/material resources every 12 updates, changes cameras every 15, and changes column widths every 20. Its wall duration includes scheduling. Mean/p95/max cover mutation plus `UpdateLayout` only. UI-thread allocated bytes cover those command intervals; process allocation is an approximate counter over the same intervals and includes other managed threads. Neither measure includes completed native rendering or proves FPS, low allocation, a speed advantage, or WPF performance parity.

**Check frozen / mutable worker access** reads the actual frozen mesh on a worker and attempts to read the owner-bound mutable rotation. It displays the observed result. A weak window reference and generation checks discard reports after stop or close. **Stop scenario** cancels scheduled work and invalidates queued reports.

## Independent media surfaces

Enter a local file path and choose **Open both**. `MediaElement` and the independent `MediaPlayer` open separate sessions. Transport buttons invoke their real play/pause/seek/close APIs; seek waits for both actual `MediaOpened` callbacks. Each surface reports its own opening, failure, end, natural dimensions/duration and acknowledged source position. **Detach / reattach element** and **Manual / loaded Play** exercise the element's load policy. The second surface retains `DrawingContext.DrawVideo`; it does not invent frames or advance a fake playback clock.

The portable provider accepts absolute file, http and https URIs; the framework resolves relative and site-of-origin sources first ([media sources](media-sources.md)). Missing modules, unavailable dependencies and invalid files report actual failures. A failure before the decoder loads does not test corrupt-file decoding. This sample does not add audio-clock synchronization or establish physical audio output.

## Counters and cleanup

Every 500 ms, outside rendering, the window samples managed heap, process resident bytes, UI-thread allocation, approximate process allocation and generation-zero collections. Optional Rust diagnostics display provider-owned actor counts and native viewport counters. Media actors exclude decoder/audio workers. Viewport `SubmittedFrames` counts live images/textures/retirements; `RenderedFrames` counts cumulative native submissions. These snapshots do not measure displayed FPS, peak GPU memory, GPU utilization or hardware capability. Uninitialized zero counters do not indicate successful rendering.

Close fences new media, scene and scenario work before invoking callbacks. The sample removes its owner's retained lab reference and independently attempts all timer, media, retained-drawing subscription, scene, camera, frozen-resource and process-wrapper releases. The first callback/cleanup exception is rethrown with its original identity. Ordinary multicast `Closed` behavior still applies: a throwing earlier subscriber prevents later subscribers from running. The sample's owner reference release therefore occurs within its independently attempted cleanup, before a cleanup failure can escape.

The dashboard application smoke suite opens this lab and activates **Pick viewport center** in perspective and orthographic projections after a layout change. It checks the displayed triangle data, the empty-scene result, ownership cleanup and rejection of picking after close. This exercises managed hit testing and routed button activation; it does not establish rendered-pixel or physical-pointer behavior.

Commands also recheck the session after synchronous callbacks, before opening another surface or restarting scheduled work. Open/play/pause/seek/close commands reject nested transport commands while a media operation is in progress. A callback may still close the window, and cleanup runs independently. This prevents an already-running command from reopening a lab that its callback just closed, or a nested open from undoing a close command.

## Verified local scope — 2026-10-15

The .NET 10 OperationsDashboard portable SDK consumer builds with Recommended analyzers and warnings as errors using the scoped local preview.0.132 packages. The full unchanged Dashboard and control library also compile for WindowsWpf/net10.0-windows with zero warnings/errors after a separate local validation package adds the genuine Windows-targeted Reactive asset. The [package-selection guide](windowswpf-package-selection.md) records that successful compile and retains the original portable-only-feed duplicate-reference failure verbatim. Fresh-process probes exercise real scene snapshots (49/97 instances), frozen and mutable worker reads, retained snapshot identity, resource invalidation, 120 scheduled updates, owner shutdown, exception/reentry handling and collection of closed owners/resources. Their C# `IWindowHost` implementations allocate and free 64 actual unmanaged bytes each; these are instrumented ownership boundaries, not native window hosts.

The same package feed contains neither optional media nor viewport native engine. The negative probe observes independent `MediaFailed` results and a viewport `DllNotFoundException`, then verifies both managed provider actors drain, windows unregister and the dispatcher shuts down. Those results establish failure handling, not playback, geometry pixels, GPU work or native window presentation. Historical captures belong to their original source revisions and are not new lab images.

Run the reproducible [fresh-process probe](../tests/RPF.Dashboard.Desktop.Probe/README.md) against the compatible SDK-generated application output. Exact inputs and local results are recorded in [validation](validation/dashboard-media-viewport/README.md). Windows/macOS runtime execution, Microsoft WPF pixel parity, hardware rendering, physical audio and optional-engine playback remain unverified for this composition. WindowsWpf reference compilation on Linux is verified; it is not Windows execution. No forced GC occurs in the interactive sample; only the explicit retention probe forces collections.

Subsequent [reentrant-close validation](validation/dashboard-reentrant-close/README.md) reproduces four callback-continuation failures on the unchanged source and verifies the repaired source in eight fresh processes. It also compiles the full Dashboard under genuine Microsoft.NET.Sdk WindowsWpf and its ReactiveUI.RPF.Sdk WindowsWpf flip, with identical 61 C#/XAML inputs. The App and Controls project pairs differ only in their SDK attributes; the App's documented `.csproj.before` includes the same shared lab source as its RPF project.

Provider retirement is a separate boundary from physical decoder/audio/device thread termination. Independently retained viewport frames may keep context retirement pending, and foreign-source unsubscription can remain queued on its owner dispatcher. See [desktop SDK integration](desktop-media-viewport-sdk.md), [native media](native-media.md) and [native viewport](native-viewport.md).

## Light surface and host themes

The lab owns Window-scoped styles for its text, command buttons and editable inputs. Its explicit white background stays paired with dark text when launched from either sample, including the Dashboard's dark application theme. Viewport and media drawing surfaces keep their own existing colors. The [readability validation](validation/dashboard-light-surface/README.md) records actual before/after X11 pixels, contrast observations and genuine Microsoft/RPF build checks.

## Separate actual native execution

The [native execution record](validation/dashboard-native-execution/README.md) verifies actual Linux PlatformWpfWindow hosts, software-Vulkan geometry, two independent decoded video surfaces, camera changes, clock-driven geometry, picking, owner-thread updates, errors and retained pixels after close. It deliberately identifies historical preview.0.132 managed packages alongside current locked-source optional Rust engines. Its engine exports and actual X11 window captures are separate artifacts. The earlier managed-only composition and its missing-engine negatives remain historical evidence with their original scope. The subsequent light-surface comparison verifies the changed sample's pixels and builds separately. Hardware, physical audio, Windows/macOS runtime and complete WPF parity are not established.

Verified on Linux. Not verified on Windows or macOS.
