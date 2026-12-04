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
- Pattern objects (`Patterns/Uia*Pattern.cs`) wrap Invoke, Toggle, Value, RangeValue, Selection, SelectionItem, ExpandCollapse, Scroll, ScrollItem, Grid, GridItem, Table, TableItem, Window and Transform. `UiaPatterns` maps a pattern id to its wrapper. Providers that implement the pattern interfaces explicitly, such as the ComboBox, MenuItem and ProgressBar peers, are wrapped through the provider interfaces.
- Exceptions of a provider become HRESULTs: `ElementNotAvailableException` 0x80040201, `ElementNotEnabledException` 0x80040200, `NotSupportedException` 0x80040204, `InvalidOperationException` 0x80131509, `ArgumentException` E_INVALIDARG, anything else E_FAIL.
- Native providers (from `UiaHostProviderFromHwnd`) are wrapped by `UiaNativeProvider`, which gives managed code the simple provider members.

## Coordinates

Providers report rectangles in device independent units relative to their window. The bridge converts them to screen pixels (window origin from `ClientToScreen`, scale from the window DPI divided by 96) for `BoundingRectangle`, `ClickablePoint`, `ElementProviderFromPoint` and events, and converts screen points back for hit testing.

## Events

`UiaRaiseAutomationEvent`, `UiaRaiseAutomationPropertyChangedEvent`, `UiaRaiseStructureChangedEvent` and `UiaRaiseNotificationEvent` are called from `AutomationInteropProvider.RaiseAutomationEvent`, `RaiseAutomationPropertyChangedEvent` and `RaiseStructureChangedEvent` when clients are listening (`UiaClientsAreListening`). Async content loaded events use `UiaRaiseAsyncContentLoadedEvent`.

## Tests

The operating system calls go through `IUiaServices`, and the dispatcher through `IUiaThread`. The tests in `tests/RPF.Platform.Windows.Tests` (`UiaElementTests`, `UiaPatternTests`, `UiaBridgeTests`) replace both with fakes and call the native objects through their function tables on Linux. `tests/RPF.UIAutomationClient.Tests/AutomationInteropCoreTests.cs` covers the hook in `AutomationInteropProvider`.

## Not implemented

- The Text pattern, and the Dock, MultipleView, VirtualizedItem, ItemContainer and SynchronizedInput patterns, are not wrapped.
- `IRawElementProviderHwndOverride` is not implemented, and `NativeWindowHandle` is not reported by element objects.
- `ActiveTextPositionChanged` events are ignored.
- Patterns of native providers are not reachable from managed code.
- `VARIANT` is passed by value to `UiaRaiseAutomationPropertyChangedEvent`; this is correct for x64 and ARM64 only, not x86.
- Events a client asked for through `IRawElementProviderAdviseEvents` are recorded but not used to filter events.
- The dispatcher is captured when `WindowsAutomation.Install` runs.

Verified on Linux. Not verified on Windows or macOS.
