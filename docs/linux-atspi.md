# Linux accessibility (AT-SPI2)

RPF exposes the full automation tree of a running application to screen readers on Linux. It works on X11 and Wayland, because AT-SPI2 runs over D-Bus and does not depend on the display server.

## Projects

| Project | Role |
| --- | --- |
| `RPF.Accessibility` | Platform-neutral core. It mirrors the `AutomationPeer` tree into a flat node table and defines the backend contract (`IAccessibilityBackend`). |
| `RPF.Linux.AtSpi` | The Linux backend. It answers AT-SPI2 requests from the node table over `RPF.Linux.DBus`/`Tmds.DBus.Protocol`. |

Windows (UI Automation) and macOS (NSAccessibility) backends plug into the same core. They need native interop, so they are not part of this change.

## Starting the bridge

```csharp
using var bridge = await AtSpiBridge.StartAsync(Application.Current, new AtSpiBridgeOptions(), cancellationToken);
```

`StartAsync` returns `null` when the accessibility bus is not available. `AtSpiBridge.IsAssistiveTechnologyEnabledAsync` reports whether a screen reader has asked for accessibility.
## How it works

- The UI thread reads each peer and writes the result into a struct-array `NodeStore` under a lock. The D-Bus thread only reads that store, so a screen reader request never touches the UI thread.
- Node ids are a slot number plus a generation. When a control goes away its slot is reused with a new generation, so an old object path answers with the AT-SPI unknown-object error instead of describing a different control.
- Changes are marked per node as `Data`, `Children` or `Subtree`, and the dispatcher applies them in one batch at `Background` priority.
- Pattern, interface and action lookups run from descriptor tables (`AccessibleActionTable`, `AtSpiInterfaceTable`) instead of hand-written branches. Adding an action or interface is one table row.

## Allocation behaviour

Hot paths allocate nothing in steady state. `AllocationTests` asserts zero bytes per call for text stretches, action and interface lookups, path parsing, state mapping and for re-reading an unchanged Button, CheckBox, TextBox, Slider and Window. A control test shows the measurement does notice an allocation.

Techniques used: UTF-8 literals for routing, `static` lambdas, `ref` access to nodes, pooled writers and cached number text.

Benchmarks live in `benchmarks/RPF.Linux.AtSpi.Benchmarks`. Run them in process, because the generated BenchmarkDotNet project cannot load the WPF-compatible `WindowsBase` assembly:

```
dotnet run -c Release -f net10.0 -- --filter "*Lookup*" --job short --inProcess
```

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
