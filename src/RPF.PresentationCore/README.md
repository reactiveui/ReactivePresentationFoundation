# RPF.PresentationCore

Portable visual, input, drawing and media contracts.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Use through `RPF.Sdk` to compile visual-tree and input code in familiar `System.Windows` namespaces. Add a renderer and a platform host for an executable desktop application.

Add `<PackageReference Include="RPF.PresentationCore" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

The assembly is `PresentationCore.dll`. API presence does not establish complete WPF behavior. Rendering, operating-system windows and optional media/3D providers are separate components.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

## Resize event data

`System.Windows.AutoResizedEventArgs(Size size)` stores a copied `Size` and exposes it through the getter-only `Size` property. `AutoResizedEventHandler(object sender, AutoResizedEventArgs e)` supplies the companion delegate contract. These types do not produce window resize events. See the [resize and packaging event data guide](../../docs/guides/simple-event-carriers.md).

The [validation dossier](../../docs/validation/simple-event-carriers-2026-10-18/README.md) records passing managed tests, measured whole-class coverage, exact genuine REF/runtime metadata, genuine-REF typed calls on RPF and four-target builds. The separate official-runtime attempt failed during module initialization; no Windows event behavior is established.

## Query-continue-drag event data

`System.Windows.QueryContinueDragEventArgs` stores an internal producer's Escape and drag key-state snapshot, defaults `Action` to `Continue`, accepts only `Continue`, `Drop`, or `Cancel`, and dispatches through `QueryContinueDragEventHandler`. Invalid actions use the canonical neutral plus 13 localized PresentationCore resources. This passive managed slice is bounded accepted: strict owner builds on all four targets, a clean focused fixture with six passing tests, 100% selected-file coverage, the final normal package, and selected metadata/IL parity with WPF 10.0.13 passed. Per-TFM no-load resource-manifest extraction, the complete repository project matrix, the planned mutation suite, Windows execution, and broader WPF parity remain open. This passive pair does not register or produce an event, start or control a drag loop, poll input, perform a drop, or call native/OLE services. See the [consumer guide](../../docs/query-continue-drag-event.md) and [validation dossier](../../docs/validation/query-continue-drag-2026-10-18/README.md).

## XAML source information

The bounded accepted public `System.Windows.Diagnostics.XamlSourceInfo` carrier stores the supplied URI reference and unrestricted signed line number and line position. It accepts null at runtime and matches the pinned WPF 10.0.13 source/runtime private auto-property and debugger profile. Strict four-target builds, 56 selected test executions, complete product/tool coverage, official metadata/IL comparisons, 13/13 rejected mutations, resource nondependency, callers, and package assets passed. It does not parse XAML/BAML, produce or attach source information, query objects, resolve or open a URI, read a file, or call native code. See the [consumer guide](../../docs/xaml-source-info.md) and [validation dossier](../../docs/validation/xaml-source-info-2026-10-19/README.md).

## Gesture recognition results

The bounded accepted public `System.Windows.Ink.GestureRecognitionResult` carrier exposes a recognized `ApplicationGesture` and its `RecognitionConfidence`. Its internal constructor preserves both enum values without validation or normalization, including undefined signed values. The retained parity packet passes strict four-target builds, focused behavior and shape tests, complete selected-file line coverage, official metadata and selected runtime shape, symbolic IL, mutations, a genuine reference-compiled caller, and package actor checks. This slice does not add `GestureRecognizer`, a result producer, or native ink recognition. See the [consumer guide](../../docs/gesture-recognition-result.md).

## Ink property-data changes

The bounded `System.Windows.Ink.PropertyDataChangedEventArgs` carrier stores a custom property's `Guid`, new value, and previous value, and `PropertyDataChangedEventHandler` supplies the canonical typed delegate. Either object value may be null; both null values produce WPF's exact localized `ArgumentException` diagnostic in the neutral and 13 translated cultures. Strict four-target builds and 7/7 focused tests per target pass, with 13/13 covered selected product lines, 4/4 branch paths, exact selected WPF 10.0.13 metadata/layout/IL, rejected mutations, callers, and package delivery. The slice supplies no event owner, producer, property store, stylus pipeline, native integration, or Windows execution result. See the [consumer guide](../../docs/property-data-changed-event.md) and [dated validation dossier](../../docs/validation/property-data-changed-event-2026-10-19/README.md).

## Data-format value carrier

`System.Windows.DataFormat` is an accepted sealed passive carrier for one nonempty format-name reference and any signed integer ID. Null and empty names follow the WPF 10.0.13 exception contract, with the empty-name message supplied by one neutral plus 13 localized resources. Strict four-target builds/tests/callers, complete product coverage, 98%+ validator coverage, no-load metadata/IL/resources, the normal package, empty-cache closure, and loss controls pass. The carrier does not register clipboard formats, call OLE, alter the plural `DataFormats` catalog, or implement WPF's inaccessible runtime-private helper. See the [consumer guide](../../docs/data-format.md) and [accepted validation dossier](../../docs/validation/data-format-2026-10-19/README.md).

## Input-language event data

`System.Windows.Input.InputLanguageEventArgs` and its public changed/changing subclasses retain the supplied previous and new `CultureInfo` references. The changing payload adds a mutable `Rejected` decision that defaults to `false`; `InputLanguageEventHandler` provides typed managed dispatch. Strict owner builds and 9/9 focused tests pass on all four targets, with 13/13 executable product lines, exact selected WPF 10.0.13 metadata and managed IL, caller replay, and package delivery. These passive types do not register or raise events, change an OS input language, or supply `InputLanguageManager` or native integration. See the [consumer guide](../../docs/input-language-event-payloads.md) and [validation dossier](../../docs/validation/input-language-event-payloads-2026-10-19/README.md).

## Input-method state-change event data

`System.Windows.Input.InputMethodStateChangedEventArgs` exposes six one-hot Boolean properties selected by an internal `InputMethodStateType` value; `InputMethodStateChangedEventHandler` supplies the nullable-oblivious typed delegate. The only constructor is internal. Recognized values select exactly one property, while `Invalid` and undefined values select none. Strict .NET 8–11 owner/focused builds complete with zero warnings and errors; 6/6 focused and isolated package-caller tests per target, a 6/6 genuine-reference caller, 9/9 executable lines with zero branch points, exact selected WPF 10.0.13 reference/runtime metadata and managed IL, three killed mutants, and four byte-matching package assets pass on technical commit `04194e6a`. RPF supplies no input-method event producer, input-manager pipeline, or platform IME integration. See the [consumer guide](../../docs/input-method-state-changed-event.md), [dated validation dossier](../../docs/validation/input-method-state-changed-event-2026-10-20/README.md), and [machine-readable manifest](../../docs/validation/input-method-state-changed-event-2026-10-20/manifest.json).

## Keyboard event handler

`System.Windows.Input.KeyboardEventHandler` supplies the canonical nullable-oblivious `void (object sender, KeyboardEventArgs e)` delegate in physical `PresentationCore`. Direct invocation preserves the supplied references, and combination, order, removal, null pass-through, and exception propagation follow ordinary CLR multicast-delegate behavior. Strict .NET 8–11 owner builds and source/package callers pass on their pinned runtimes; the focused .NET 10.0.13 run passes 2/2, the genuine WPF 10.0.13 reference caller passes, both public/protected metadata comparisons are raw- and semantic-equal with all 159 mutations rejected, and the declaration has zero executable lines and branches, so coverage is N/A. Technical commit `501d88f6` records the exact seven-package closure packed with repository commit `cbe93d96`. RPF supplies no event registration, routing, keyboard-state observation, focus acquisition, key translation, platform integration, or native behavior. See the [consumer guide](../../docs/keyboard-event-handler.md), [dated validation dossier](../../docs/validation/keyboard-event-handler-2026-10-20/README.md), and [machine-readable manifest](../../docs/validation/keyboard-event-handler-2026-10-20/manifest.json).

## Keyboard input-provider focus acquisition

`System.Windows.Input.KeyboardInputProviderAcquireFocusEventArgs` retains the exact `KeyboardDevice`, signed timestamp, and Boolean focus-acquisition result supplied to its constructor. `KeyboardInputProviderAcquireFocusEventHandler` supplies the typed delegate, and the payload overrides the routed-event dispatch hook with the canonical cast and invocation. Strict four-target owner builds completed with zero warnings and errors; 7/7 focused tests, 14/14 executable lines with no branch points, exact selected WPF 10.0.13 metadata and opcode shape, 13 rejected mutations, callers, and four package assets pass. These passive types do not acquire focus, implement an input provider, register or raise an event, or call native services. See the [consumer guide](../../docs/keyboard-input-provider-acquire-focus-event.md) and [validation dossier](../../docs/validation/keyboard-input-provider-acquire-focus-event-2026-10-19/README.md).

## Stylus point values and descriptions

`System.Windows.Input.StylusPoint` and `StylusPointDescription` supply passive managed point storage, coordinate and pressure validation, optional integer values, packed buttons, copy-on-write public mutation, property-schema compatibility, common-description selection, and packet-layout helpers. Strict owner builds and 10/10 focused cases pass on all four targets; selected-file coverage is 100% of lines and 99.0909%/100% of branches, with exact normalized WPF 10.0.13 public metadata, callers, mutations, and package delivery. The types do not supply a stylus collection, device discovery, routed input, HID translation, or a native packet source. Genuine Windows runtime and localized exception-resource execution remain on HOLD. See the [consumer guide](../../docs/stylus-point-values.md) and [validation dossier](../../docs/validation/stylus-point-values-2026-10-19/README.md).

## Document-page completion event data

`System.Windows.Documents.GetPageCompletedEventArgs` is a passive unsealed `AsyncCompletedEventArgs` carrier for an exact `DocumentPage` reference and unrestricted signed page number. Both result getters preserve the inherited error/cancellation gate, while `GetPageCompletedEventHandler` supplies the canonical typed managed callback. Strict owner builds complete with zero warnings and errors and 5/5 focused tests pass on all four targets; exact WPF 10.0.13 owner, public/private metadata and managed IL, caller/package delivery, 13 rejected mutations, and 8/8 executable production lines also pass. The source has no executable branches. RPF supplies no paginator request producer, completion event, page generator, layout engine, or native document behavior. See the [consumer guide](../../docs/get-page-completed-event-args.md) and [dated validation dossier](../../docs/validation/get-page-completed-event-args-2026-10-19/README.md).

## Disable-DPI-awareness assembly marker

`System.Windows.Media.DisableDpiAwarenessAttribute` is physically owned and delivered by canonical `WindowsBase`, despite its `System.Windows.Media` namespace. It appears here because genuine Windows WPF has a separate PresentationCore startup consumer: that consumer checks the entry assembly and skips one legacy `SetProcessDPIAware` call when the marker is present. RPF PresentationCore does not currently implement that consumer. The marker itself has no DPI operation, and applying or reflecting it does not establish process, thread, window, scaling, rendering, input, manifest, or cross-platform behavior. See the [consumer guide](../../docs/disable-dpi-awareness-attribute.md) and [validation dossier](../../docs/validation/disable-dpi-awareness-attribute-2026-10-19/README.md).

## HWND source creation parameters

`System.Windows.Interop.HwndSourceParameters` is a passive public struct for managed creation-parameter storage, mutation, and equality. It reuses the package's existing generated `HwndSourceHook`; no duplicate delegate is added. The zero value exposes the canonical effective `RestoreFocusMode.Auto` and `AcquireHwndFocusInMenuMode == true` defaults directly because RPF does not expose WPF's mutable default owners. RPF also supplies no `HwndSource`, native HWND creation, message-loop integration, or hook installation. Strict four-target owner/focused builds, 5/5 focused tests per target, 100% whole-file line/branch coverage, exact selected metadata, negative controls, package-byte binding, authority review, and clean exact-base replay pass. See the [consumer guide](../../docs/hwnd-source-parameters.md) and [dated validation dossier](../../docs/validation/hwnd-source-parameters-2026-10-19/README.md).

## HWND DPI change event data

`System.Windows.HwndDpiChangedEventArgs` is a sealed passive `HandledEventArgs` payload for `OldDpi`, `NewDpi`, and `SuggestedRect`; `HwndDpiChangedEventHandler` supplies the typed delegate. Both constructors are internal. The current constructor stores the three value snapshots, while the obsolete legacy constructor divides raw DPI components by 96 and converts four signed native `RECT` coordinates to `Rect(left, top, right - left, bottom - top)`. Strict .NET 8–11 owner builds completed with zero warnings and errors; 6/6 focused tests, 17/17 whole-file executable lines with zero branch points, exact WPF 10.0.13 public/protected metadata, and genuine-reference/source/package callers pass on technical commit `cac60baa`. RPF supplies no HWND DPI event producer, native message dispatch, suggested-window repositioning, layout/rendering propagation, full HWND DPI behavior, or native Windows execution result. See the [consumer guide](../../docs/hwnd-dpi-changed-event-args.md), [dated validation dossier](../../docs/validation/hwnd-dpi-changed-event-args-2026-10-20/README.md), and [machine-readable manifest](../../docs/validation/hwnd-dpi-changed-event-args-2026-10-20/manifest.json).

## Bitmap metadata blobs

`System.Windows.Media.Imaging.BitmapMetadataBlob` is a public inheritable passive carrier for opaque metadata bytes. Its constructor retains the exact supplied `byte[]` reference, including null. `GetBlobValue()` returns a fresh clone of the array's current contents and defers a stored-null failure until the clone call; the internal getter returns the stored identity. Strict .NET 8–11 owner and main builds pass with zero warnings/errors and no exemptions; 16/16 focused and filtered tests, exact selected WPF 10.0.13 metadata and IL, 5/5 production lines with zero branch points, two coverage-loss controls, 14/14 rejected mutations, above-98% whole-tool coverage, callers, and the seven-package closure pass on technical commit `710aa819`. RPF supplies no `BitmapMetadata`, query reader/writer, decoder/encoder integration, WIC/native imaging path, rendering, or Windows execution evidence. See the [consumer guide](../../docs/bitmap-metadata-blob.md), [dated validation dossier](../../docs/validation/bitmap-metadata-blob-2026-10-20/README.md), and [machine-readable manifest](../../docs/validation/bitmap-metadata-blob-2026-10-20/manifest.json).
