# UI Automation client

`UIAutomationClient` (`System.Windows.Automation`, `System.Windows.Automation.Text`) works on the automation providers of **the current process**. WPF wraps the native Windows UI Automation core; RPF has no such core, so the client talks to the provider contracts of `UIAutomationProvider` directly. Automating another process (Windows UI Automation COM, AT-SPI, macOS AX) is not part of this client and is not implemented here.

## How it fits together

- **Provider side.** `AutomationPeer.GetProvider()` presents a peer as `AutomationPeerProvider`, which implements `IRawElementProviderSimple`, `IRawElementProviderFragment` and `IRawElementProviderFragmentRoot`: `Navigate` over `GetParent` / `GetChildren`, a runtime id (`[AutomationInteropProvider.AppendRuntimeId, n]`), `BoundingRectangle`, `FragmentRoot`, `SetFocus`, `ElementProviderFromPoint`, `GetFocus`. Calls from another thread are marshalled to the dispatcher of the peer, as the WPF element proxy does.
- **Root registry.** `System.Windows.Window` registers the provider of its peer in an internal registry of `UIAutomationProvider` when it is shown and removes it when it closes; the registry holds the provider weakly and never keeps a window alive. `AutomationInteropProvider.HostProviderFromHandle` answers from the registry for windows whose host exposes a native handle (`IWin32WindowHost`).
- **Client.** `AutomationElement` wraps a provider. `RootElement` is a synthetic desktop whose children are the registered windows. `FromHandle`, `FromPoint`, `FocusedElement` and `FromLocalProvider` use the registry or the provider you pass. Properties come from `GetPropertyValue` with the UIA defaults when a provider returns null or `NotSupported`; pattern properties are read from the pattern interfaces. `Condition`, `FindFirst`/`FindAll`, `TreeWalker` (raw, control, content views and custom conditions), `CacheRequest` and the `Cached*` members are managed code over that.
- **Events.** `Automation.Add*EventHandler` register with an internal event manager that installs itself as the sink of `AutomationInteropProvider`; `AutomationInteropProvider.ClientsAreListening` is true while a handler is registered. Peer events (`AutomationPeer.RaiseAutomationEvent`, `RaisePropertyChangedEvent`, `RaiseNotificationEvent`, tree invalidation, focus changes) are forwarded without changing what `IAutomationPeerObserver`s receive.

## Differences from WPF

- Only providers of this process are reachable; there is no cross-process access.
- Event handlers run synchronously on the thread that raised the event (the UI thread), not on a client thread. A handler that throws affects the raiser.
- Pattern calls (`Invoke`, `SetValue`, ...) run on the calling thread; only the element-level provider calls (properties, navigation, focus, hit testing) are marshalled to the dispatcher.
- `FindFirst` and `FindAll` search the raw tree. `CacheRequest.TreeFilter` (default: control view) filters cached children only.
- `AutomationElement.FromPoint` hit-tests the registered windows from the topmost registered one and returns the root element when no window is hit.
- Window opened and closed events are raised by `Window` when it is shown and just before it leaves the registry. `AddAutomationEventHandler` applies the WPF scope rules for `WindowClosedEvent`; where WPF checks that the element has a native window of the window pattern, the client checks that the element supports the window pattern.
- `ClientSettings.RegisterClientSideProviders` stores the descriptions. `AutomationElement.FromHandle` asks the factory of every description without a class name and image name, newest first, for a handle that no window of this process has; the first provider returned becomes the element. RPF knows no native window class or image for a handle, so descriptions with a class name or an image name are stored but never match. `RegisterClientSideProviderAssembly` only records the assembly name: loading the description table of an assembly needs reflection, which Native AOT does not allow.
- `WindowAutomationPeer` supplies the window and transform patterns of a window (RPF addition; WPF takes them from the native window proxy). `Expander` now creates its `ExpanderAutomationPeer`.
- `HeadingLevelProperty` is not supplied by any peer provider; it reports its default.
- `GetSupportedProperties` returns the properties whose value the provider supplies, plus the pattern availability properties.
- A pattern a provider supports through an interface the provider does not implement is reported as unsupported.
- No control of RPF implements `ITextProvider` yet; `TextPattern` and `TextPatternRange` are tested with a local provider through `FromLocalProvider`.
- Caching the table or table item pattern also caches the grid and grid item properties they report.
- Property values raised by peers in property changed events are forwarded as the peer raised them (for example `ToggleState` values), not converted.

## Tests

`tests/RPF.UIAutomationClient.Tests` shows windows with a test host that has no operating system window and reports a native handle, and drives a button, a check box, a list box, a text box and a slider through the client.
