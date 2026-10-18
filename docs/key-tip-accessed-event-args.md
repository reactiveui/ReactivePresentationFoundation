# Key-tip accessed event data

> **Publication status:** Accepted for the bounded passive carrier and delegate contract described here. Four strict target builds and all focused metadata, behavior, coverage, package, and integrity gates passed.

`System.Windows.Controls.KeyTipAccessedEventArgs` is a public, unsealed `RoutedEventArgs` subclass paired with `KeyTipAccessedEventHandler`. The types belong to the physical `System.Windows.Controls.Ribbon` assembly supplied by `RPF.Ribbon`, despite their `System.Windows.Controls` namespace.

## Assembly dependency

The current `RPF.Ribbon` project directly references `RPF.PresentationCore`. That dependency is required because `RoutedEventArgs` is implemented by RPF's `PresentationCore` owner. `RPF.PresentationCore` in turn references `RPF.WindowsBase`, which owns `DependencyObject`.

The dependency is part of the project and package closure, not a behavioral feature of the carrier. The retained package contains the Ribbon assembly for .NET 8–11 and declares `RPF.PresentationCore` in each dependency group. Consumers that load assemblies outside the package graph must make the same dependency closure available.

## Selecting the next target scope

The public parameterless constructor leaves `TargetKeyTipScope` null and does not assign a routed-event identifier. `TargetKeyTipScope` is an ordinary mutable CLR property whose value represents the next key-tip scope after the surrounding event route completes.

The property stores the exact `DependencyObject` reference assigned to it. It accepts null, allows replacement, performs no validation or normalization, and keeps storage independent between event-argument instances. Setting the property records a choice only; the carrier does not determine whether an object is an eligible key-tip scope or cause a scope transition itself.

```csharp
using System.Windows;
using System.Windows.Controls;

var nextScope = new DependencyObject();
var eventData = new KeyTipAccessedEventArgs();

KeyTipAccessedEventHandler selectScope = (sender, e) =>
{
    e.TargetKeyTipScope = nextScope;
};

selectScope(sender: null, eventData);
// ReferenceEquals(eventData.TargetKeyTipScope, nextScope) is true.
```

This example invokes the delegate directly to show the carrier contract. It does not register or raise a `KeyTipService` routed event.

## Delegate and routed dispatch

The delegate signature is:

```csharp
public delegate void KeyTipAccessedEventHandler(
    object sender,
    KeyTipAccessedEventArgs e);
```

The event arguments override the protected routed-event dispatch hook. That hook casts the supplied delegate to `KeyTipAccessedEventHandler`, then invokes it with the supplied target as `sender` and the same event-argument instance. Sender and payload identity are preserved, including a null sender. Ordinary multicast order applies, and a handler exception propagates unchanged and stops subsequent handlers. An incompatible delegate fails at the typed cast; a null delegate fails when invoked.

The signatures are nullable-oblivious for WPF compatibility. That metadata shape does not prohibit a null sender or a null `TargetKeyTipScope` at runtime.

## Compatibility boundary

This contract is limited to construction, mutable reference storage, the typed delegate, and the protected dispatch adapter. It does not provide:

- `KeyTipService`, `KeyTipAccessed` or `PreviewKeyTipAccessed` event registration, production, routing, or attached-handler APIs;
- key-tip discovery, rendering, placement, keyboard processing, focus movement, scope traversal, or activation;
- Ribbon controls or their `OnKeyTipAccessed` behavior;
- a guarantee that an assigned `DependencyObject` is a valid scope or that any service will consume it;
- native calls, Windows desktop integration, or genuine Windows WPF runtime execution.

The implementation is a passive managed slice and has no direct native dependency. Portable candidate tests can establish its storage and dispatch behavior on the recorded host. Source inspection and portable execution cannot establish the excluded key-tip system or Windows UI behavior.

The [validation dossier](validation/ribbon-key-tip-accessed-event-args-2026-10-18/README.md) pins the accepted cohort, its required `RPF.PresentationCore` dependency, WPF 10.0.13 reference/runtime authority, MIT-licensed source, and retained root evidence. The focused suite passed 4/4 cases and reached 5/5 executable product lines; the metadata record explains the exact two-accessor difference caused by the official REF projection.
