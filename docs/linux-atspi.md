# Linux accessibility (AT-SPI2)

RPF provides an optional AT-SPI2 bridge for the supported automation peer tree of a running Linux application. AT-SPI2 uses D-Bus independently of the display server. A private-bus client has exercised the bridge under headless Weston; real desktop screen-reader behavior and complete accessibility coverage remain unverified.

## Projects

| Project | Role |
| --- | --- |
| `RPF.Accessibility` | Platform-neutral core. It mirrors the `AutomationPeer` tree into a flat node table and defines the backend contract (`IAccessibilityBackend`). |
| `RPF.Linux.AtSpi` | The Linux backend. It answers AT-SPI2 requests from the node table over `RPF.Linux.DBus`/`Tmds.DBus.Protocol`. |

Windows (UI Automation) and macOS (NSAccessibility) backends plug into the same core. They need native interop, so they are not part of this change.

## Adding the package

Set `RPFBackend=Portable` and `RPFEnableLinuxAtSpi=true` in the project. The SDK adds `RPF.Linux.AtSpi` at the matching RPF version, which brings in `RPF.Accessibility` and `RPF.Linux.DBus`. The option does not start anything by itself. The native `WindowsWpf` backend rejects it with `RPF0010`, because that backend uses Windows UI Automation.

## Starting the bridge

Most applications should let the watcher decide. It costs one session bus connection and one signal subscription while no screen reader is on, and builds no mirror of the windows. It starts the bridge when a screen reader is switched on and stops it when it is switched off:

```csharp
await using var watcher = await AtSpiBridgeWatcher.WatchAsync(Application.Current, new AtSpiBridgeOptions(), cancellationToken);
```

While accessibility is enabled, a missing bus address or a transient D-Bus, socket, I/O or timeout failure during bridge startup causes a retry after one second. The watcher checks the current setting again before each attempt, so switching accessibility off prevents another start. A lost session-bus connection is not re-established automatically. Unexpected failures remain observable when the watcher is disposed, and disposal releases its session and bridge even if the loop faulted.

To serve the application unconditionally, start the bridge directly:

```csharp
using var bridge = await AtSpiBridge.StartAsync(Application.Current, new AtSpiBridgeOptions(), cancellationToken);
```

`StartAsync` returns `null` when the accessibility bus is not available. `AtSpiBridge.IsAssistiveTechnologyEnabledAsync` reports whether a screen reader has asked for accessibility.

The Operations Dashboard showcase includes an **Accessibility bridge** workspace. It can start the bridge directly or watch desktop accessibility settings, accepts an optional private bus address, and releases its bridge or watcher when the workspace closes. On Fedora 45, the 65-test AT-SPI suite passed under headless Weston, including separate-client checks of all 11 named folder-lab inputs and their roles, automatic on/off behavior, retry and cleanup after failures, start/stop/restart, and cancellation while registry attachment was pending. The showcase tests used source-built framework assemblies with a test-only dependency adjustment, a private daemon and stand-in registry and status service. They disabled GTK's separate automatic accessibility bridge to prevent it from contacting the minimal stand-in status service. A separate isolated session with the real AT-SPI registry enabled both bridges and found one RPF entry and the GTK chooser's folder-name entry in English and French. Real desktop screen-reader use, physical input and broader coexistence remain unverified.
## How it works

- The UI thread reads each peer and writes the result into a struct-array `NodeStore` under a lock. The D-Bus thread only reads that store, so a screen reader request never touches the UI thread.
- Node ids are a slot number plus a generation. When a control goes away its slot is reused with a new generation, so an old object path answers with the AT-SPI unknown-object error instead of describing a different control.
- Changes are marked per node as `Data`, `Children` or `Subtree`, and the dispatcher applies them in one batch at `Background` priority.
- Pattern, interface and action lookups run from descriptor tables (`AccessibleActionTable`, `AtSpiInterfaceTable`) instead of hand-written branches. Adding an action or interface is one table row.

## Allocation behaviour

The tests measure allocations with `GC.GetAllocatedBytesForCurrentThread`, after a warm-up. They run one at a time, because the observer list is shared by the whole process and another test's mirror would otherwise allocate on the measuring thread. A control test shows the measurement does notice an allocation.

| Path | Result |
| --- | --- |
| Text stretches, action and interface lookups, path parsing, state mapping | 0 bytes per call |
| Re-reading an unchanged Button, CheckBox, TextBox, Slider or Window | 0 bytes per read |
| Queuing a change for a node | 0 bytes |
| Applying queued changes | 0 bytes, apart from one dispatcher operation (about 170 bytes) that schedules each batch. The batch is shared by every change in it. |
| Answering a D-Bus request on the serving thread | 0 bytes for GetRoleName, GetState, GetIndexInParent, GetAttributes, GetInterfaces, GetChildren, GetStringAtOffset and the Name, Parent, ChildCount, NActions, CharacterCount and CurrentValue properties |
| Building a whole mirror | About 300 to 375 bytes per node: a 192 byte node record, a 32 byte child list that the peer keeps, and a dictionary entry |

Measured with BenchmarkDotNet `--job short` on net10.0 (three iterations, so treat the times as indicative, not exact):

| Benchmark | Mean | Allocated |
| --- | --- | --- |
| Re-read an unchanged Button | 1.0 µs | 0 |
| Re-read an unchanged TextBox | 1.2 µs | 0 |
| Queue and apply a change to one node | 5.6 µs | 168 B (the dispatcher operation) |
| Build a mirror of 10 buttons | 15 µs | 26.5 KB (mostly the first 24.5 KB page of the node table) |
| Build a mirror of 100 buttons | 124 µs | 36.9 KB |
| Build a mirror of 1000 buttons | 1.26 ms | 299 KB |
| Lookups (text stretch, interface, path, states) | 1.7 to 40 ns | 0 |

Techniques used: UTF-8 literals for routing, `static` lambdas, `ref` access to nodes, pooled writers, cached number text, a node table in fixed pages (growth never copies old arrays or reaches the large object heap), a presized peer lookup, and closures kept off the UI-thread path.

What is left and why:

- The dispatcher operation per batch. `Dispatcher.BeginInvoke` always creates one, and `Dispatcher` is a public WPF type, so it is not changed here.
- The child list of a peer that has children (32 bytes plus its items). `AutomationPeer.GetChildren` returns a `List<AutomationPeer>` in the WPF API, and the caller may change it, so a peer with children must keep one. A peer with no children keeps none: the mirror reads children through `AutomationPeerTree.GetChildren`, an RPF extension that returns a span and allocates nothing for a leaf. A peer that overrides `GetChildrenCore` outside RPF is detected from the delegate's declaring type and keeps its own list. The public `GetChildren` is unchanged and returns a fresh empty list for a leaf, never a shared one.
- Setting a control property (for example `TextBox.Text`, about 1.2 KB) costs the same with or without the bridge. That cost is in the control, not the bridge.

Benchmarks live in `benchmarks/RPF.Linux.AtSpi.Benchmarks`. Run them in process, because the generated BenchmarkDotNet project cannot load the WPF-compatible `WindowsBase` assembly:

```
dotnet run -c Release -f net10.0 -- --filter "*Lookup*" --job short --inProcess
```

## Fast paths considered and not taken

| Idea | Decision |
| --- | --- |
| Frozen dictionaries and sets for the lookup tables | Not used. The repository bans frozen collections in reusable libraries; the tables are small arrays scanned by UTF-8 prefix. |
| Pool the child arrays in the node table | Not done. A reader keeps a child array after it releases the lock, so the array must not be reused. |
| Skip the child list for leaf elements | Done through `AutomationPeerTree.GetChildren`. A peer that overrides `GetChildrenCore` is detected and keeps its own list. |
| Reuse one `DispatcherOperation` | Not possible with the public `Dispatcher` API. |
| Cache each node's absolute origin | Not done. It saves a short walk up the parent chain per node and adds a field that has to stay in step with every move. |
| Read peers from the D-Bus thread | Not done. Peers belong to the UI thread; the D-Bus thread reads the mirror instead. |
| Windows UI Automation and macOS NSAccessibility backends | Not implemented. `RPF.Accessibility` is the neutral core those backends would use. |

## Wayland coordinates

Wayland gives an application no global window position. `AccessibilityOptions` defaults `OriginX` and `OriginY` to 0, so screen-relative extents are window-relative. GTK behaves the same way. Window-relative and parent-relative extents are exact.

## Where RPF differs from WPF

| WPF | RPF | Why |
| --- | --- | --- |
| Native UIA provider hosts the tree | A mirror feeds a backend | The UIA provider is Windows only. |
| Per-control peer events | Per-property change tracking in the mirror | One diff covers every property and keeps reads off the D-Bus thread. |
| `ITextProvider` text ranges | `IAutomationTextCaretProvider` | Text ranges need a UIA host. The caret and selection feed AT-SPI Text. |
| `RangeBaseAutomationPeer`, `SelectorAutomationPeer` and `ButtonBaseAutomationPeer` have no abstract members | Each re-declares `GetClassNameCore` as abstract | Keeps the types abstract as in WPF while giving them a real abstract contract. A peer derived outside RPF must override `GetClassNameCore`. |

## Extension points

`AutomationPeerObservers` lets other code observe peer invalidation. `IPeerRootSource` supplies the top-level peers, and `IAccessibilityBackend` is the contract for a new platform.
