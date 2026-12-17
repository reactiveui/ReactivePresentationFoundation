# Windows UI Automation bridge

On Windows, RPF hands the automation providers of its windows to the UI Automation core (`UIAutomationCore.dll`). Narrator, Inspect and other UI Automation clients then see the automation peer tree of an RPF application. The bridge lives in `RPF.Platform` under `Platforms/windows/Automation` and is installed by `WindowsWpfBootstrap`.

## How a client reaches a provider

1. The client asks a window for its object. The window procedure of `WindowsWindow` receives `WM_GETOBJECT` with the object id `UiaRootObjectId` (-25).
2. `UiaBridge.TryAnswer` looks up the root provider of the window (the provider that the top-level window registered in `AutomationInteropProvider`) and passes a native object for it to `UiaReturnRawElementProvider`. The return value is the result of the window procedure. Any other object id, or a window without a provider, takes the previous path.
3. UI Automation calls the native object. Every call is marshalled to the dispatcher thread that owns the providers, so providers keep their thread affinity.

`AutomationInteropProvider.ReturnRawElementProvider`, `HostProviderFromHandle` and `ClientsAreListening` use the same core on Windows. The core is reached through the additive public types `RPF.UiaCore.IAutomationInteropCore` and `RPF.UiaCore.AutomationInteropCore`, because the provider assembly shares its internals only with the signed WPF assemblies. The registry of window providers is consulted before the core.

## Native objects

Providers are exposed through hand-written COM vtables, in the same style as the drag and drop and clipboard objects, so no reflection or runtime marshalling is needed and the code is Native AOT compatible.

- `UiaComObject` is one native object with one native block per interface and one shared reference count. `QueryInterface` answers the interfaces the provider supports.
- Element objects (`UiaElementVtables`) implement `IRawElementProviderSimple`, plus `IRawElementProviderFragment` for fragments, and `IRawElementProviderFragmentRoot` and `IRawElementProviderAdviseEvents` for fragment roots. Property identifiers are mapped to the UI Automation property ids; values are written as `VARIANT`s by `UiaValueConverter`.
- Pattern objects (`Patterns/Uia*Pattern.cs`) wrap Invoke, Toggle, Value, RangeValue, Selection, SelectionItem, ExpandCollapse, Scroll, ScrollItem, Grid, GridItem, Table, TableItem, Window, Transform, Dock, MultipleView, VirtualizedItem, ItemContainer, SynchronizedInput and Text. `UiaPatterns` maps a pattern id to its wrapper. Providers that implement the pattern interfaces explicitly, such as the ComboBox, MenuItem and ProgressBar peers, are wrapped through the provider interfaces.
- Exceptions of a provider become HRESULTs: `ElementNotAvailableException` 0x80040201, `ElementNotEnabledException` 0x80040200, `NotSupportedException` 0x80040204, `InvalidOperationException` 0x80131509, `ArgumentException` E_INVALIDARG, anything else E_FAIL.
- Native providers (from `UiaHostProviderFromHwnd`) are wrapped by `UiaNativeProvider`, which gives managed code the simple provider members.

## Text

`UiaTextPattern` answers `ITextProvider` and `ITextProvider2` on one object, and pattern ids 10014 (Text) and 10024 (Text2) both reach the managed `ITextProvider`. `UiaTextRangePattern` answers `ITextRangeProvider` and `ITextRangeProvider2` for every managed `ITextRangeProvider` that the bridge hands out; the managed side is `UiaTextRange`.

- Ranges that a client passes back (`Compare`, `CompareEndpoints`, `MoveEndpointByRange`) are unwrapped to the managed ranges. A pointer that is not a text range of this bridge gives `E_INVALIDARG`.
- `GetBoundingRectangles` returns a `SAFEARRAY` of doubles in screen pixels (left, top, width and height of each rectangle). `GetSelection`, `GetVisibleRanges` and `GetChildren` return `SAFEARRAY`s of interface pointers.
- `GetAttributeValue` writes `TextPatternIdentifiers.MixedAttributeValue` as the object of `UiaGetReservedMixedAttributeValue` and `AutomationElementIdentifiers.NotSupported` as the object of `UiaGetReservedNotSupportedValue`, both as `VT_UNKNOWN`.
- WPF has no managed counterpart for `ITextProvider2` and `ITextRangeProvider2`, so the following are RPF decisions and not WPF behavior. Three optional interfaces in `RPF.UiaCore` (additive, no WPF counterpart) let a managed provider answer them: `ITextCaretProvider.GetCaretRange` on the text provider, `ITextAnnotationProvider.RangeFromAnnotation` on the text provider and `ITextRangeContextMenuProvider.ShowContextMenu` on a text range. A text provider without `ITextCaretProvider` reports the empty range at the start of the first selected range as the caret, and no caret when nothing is selected; without `ITextAnnotationProvider`, `RangeFromAnnotation` returns `UIA_E_NOTSUPPORTED`; a range without `ITextRangeContextMenuProvider` returns `UIA_E_NOTSUPPORTED` from `ShowContextMenu`.
- `FindAttribute` and `FindItemByProperty` read the value as an integer, boolean, double, string or an array of integers or doubles; other types arrive as null.
- The text edit text changed event has no WPF managed source either. `AutomationInteropCore.RaiseTextEditTextChangedEvent(provider, changeType, changedData)` (additive) calls `IAutomationInteropCore.RaiseTextEditTextChangedEvent` when a client advised event 20032; `UiaBridge` raises `UiaRaiseTextEditTextChangedEvent` with a `SAFEARRAY` of `BSTR` for the changed text. The export is looked up by name, so a Windows version without it gets `E_NOTIMPL` and nothing happens. No peer raises it yet.

## Other patterns and the window override

- `IDockProvider`, `IMultipleViewProvider`, `IVirtualizedItemProvider`, `IItemContainerProvider` and `ISynchronizedInputProvider` are wrapped one to one.
- An element whose provider implements `IRawElementProviderHwndOverride` also answers that interface, and `GetOverrideProviderForHwnd` returns the native object of the replacement provider, or null.
- `ActiveTextPositionChanged` events call `UiaRaiseActiveTextPositionChangedEvent`. The function is resolved by name when the first event is raised, because older versions of `UIAutomationCore.dll` do not export it; when it is missing the event is dropped and the call reports `E_NOTIMPL`.

## `VARIANT` by value on x86

Two methods receive a `VARIANT` by value: `ITextRangeProvider::FindAttribute` and `IItemContainerProvider::FindItemByProperty`, and `UiaRaiseAutomationPropertyChangedEvent` takes two. A `VARIANT` is 24 bytes on x64 and ARM64, where the calling convention passes a pointer to a copy, and 16 bytes on x86, where the 16 bytes are pushed on the stack. The vtables of those two patterns therefore exist in two forms, chosen by `sizeof(nint)`: the reference form (`UiaVariant*`) and the inline form (`UiaVariantInline`, the first 16 bytes, widened to a `UiaVariant`). `UiaRaiseAutomationPropertyChangedEvent` is imported twice under the same entry point in the same way. The inline forms are exercised on Linux by calling the tables directly; the x86 calling convention itself is verified only by this reasoning.

## Threads

A bridge has one root thread, and `WindowsAutomation.Install` also takes a thread source that names the dispatcher of the calling window (`DispatcherUiaThread.For(Dispatcher.CurrentDispatcher)`). The thread source runs on the thread that handles a window request or raises an event. For a thread other than the root thread the bridge uses a view: a bridge that shares the tables of the root but wraps providers with that thread. Elements, patterns and ranges inherit the view of the object that created them, so every provider call of a window runs on that window's dispatcher, also with several UI threads. Without a thread source every provider uses the root thread.

## Coordinates

Providers report rectangles in device independent units relative to their window. The bridge converts them to screen pixels (window origin from `ClientToScreen`, scale from the window DPI divided by 96) for `BoundingRectangle`, `ClickablePoint`, `ElementProviderFromPoint` and events, and converts screen points back for hit testing.

## Events

`UiaRaiseAutomationEvent`, `UiaRaiseAutomationPropertyChangedEvent`, `UiaRaiseStructureChangedEvent` and `UiaRaiseNotificationEvent` are called from `AutomationInteropProvider.RaiseAutomationEvent`, `RaiseAutomationPropertyChangedEvent` and `RaiseStructureChangedEvent` when clients are listening (`UiaClientsAreListening`). Async content loaded events use `UiaRaiseAsyncContentLoadedEvent`.

A client's requests are tracked: `IRawElementProviderAdviseEvents` calls are counted per event identifier (`UiaAdvisedEvents`), and `UiaBridge.IsEventAdvised` reports whether any client asked for an event. `AutomationInteropProvider.IsEventAdvised` (internal) combines that with in-process listeners, and `AutomationPeer.ListenerExists` and the property changed, structure changed, notification and plain event paths of the peers use it, so a peer raises only events that a client asked for (WPF filters through `EventMap` and `ListenerExists`). A core that cannot tell answers true for every event (`IAutomationInteropCore.IsEventAdvised` is a default interface method).

## Native providers

The managed view of a native provider (`UiaNativeProvider`, which `HostProviderFromHandle` and `ProviderOf` hand out) answers `GetPatternProvider` for every pattern that WPF has a managed provider interface for: it asks the native provider for the pattern object and wraps its interface in a managed provider (`UiaNativePatterns`, `UiaNativeInvoke` and one class for each other pattern, calls through the function table, failures turned into `ElementNotAvailableException`, `ElementNotEnabledException`, `NotSupportedException`, `InvalidOperationException`, `ArgumentException` or, for any other failure, an `InvalidOperationException` that carries the failure code in `HResult`). The text pattern is wrapped by `UiaNativeText`, or by `UiaNativeText2` when the native object also implements `ITextProvider2` (it then answers the additive `ITextCaretProvider` and `ITextAnnotationProvider`; the second text pattern identifier gives the same wrapper). The ranges it returns are `UiaNativeTextRange` instances, the managed view of a native `ITextRangeProvider`, which also answers the additive `ITextRangeContextMenuProvider` when the native range implements `ITextRangeProvider2` and reports `NotSupportedException` otherwise. The item container pattern is wrapped by `UiaNativeItemContainer`. `FindAttribute` and `FindItemByProperty` pass their value as a `VARIANT` by value: 16 bytes on the stack on 32-bit Windows and the address of a copy on x64 and ARM64 (`UiaNativePattern.PassesVariantInline` chooses, as the native objects of the bridge do). `UiaValueConverter.WriteNative` writes numbers, flags, strings (`BSTR`), enumerations, control types, cultures, arrays of numbers, rectangles, the views of native providers and ranges, and `TextPatternIdentifiers.MixedAttributeValue` and `AutomationElementIdentifiers.NotSupported` as the reserved objects of the core; a value without such a form raises `ArgumentException`. `UiaValueConverter.ReadNative` reads the values of `GetAttributeValue`: the reserved objects become the two managed values again, other interface pointers become native ranges or providers, and arrays of interface pointers become arrays of providers. The arrays of ranges, numbers and providers (`SAFEARRAY`) are copied and destroyed after each call, and `BSTR` arguments are freed. Ranges and elements that are passed to a native provider must be views of native objects (a native provider can only compare and move between its own ranges); others raise `ArgumentException` before any call. WPF reaches these interfaces through runtime callable wrappers; RPF calls the function tables directly (no built-in COM interop, no reflection) and turns failures into the exceptions listed above. When a managed provider hands out a view of a native range, the bridge passes the native range on instead of wrapping it again.

## Tests

The operating system calls go through `IUiaServices`, and the dispatcher through `IUiaThread`. The tests in `tests/RPF.Platform.Windows.Tests` (`UiaElementTests`, `UiaPatternTests`, `UiaTextTests`, `UiaTextExtensionTests`, `UiaNativePatternTests`, `UiaNativeTextTests`, `UiaBridgeTests`) replace both with fakes and call the native objects through their function tables on Linux. `tests/RPF.UIAutomationClient.Tests/AutomationInteropCoreTests.cs` covers the hook in `AutomationInteropProvider`. `AutomationEventFilterTests.cs` in the same project covers the filtering of events.

## Not implemented

- `NativeWindowHandle` is answered with no value by the provider of a peer, as WPF's `AutomationPeer` does (its property table returns null); UI Automation takes the handle from the host provider of the window.
- The wrappers of the text and item container patterns of native providers are tested on Linux against bridge objects of managed providers only. They have not run against a real native provider on Windows, on x86, x64 or ARM64.
- No peer raises the text edit text changed event; the event is raised by calling `AutomationInteropCore.RaiseTextEditTextChangedEvent`. The standard text boxes do not implement `ITextCaretProvider`, `ITextAnnotationProvider` or `ITextRangeContextMenuProvider`.

Verified on Linux. Not verified on Windows or macOS.
