# Diagnostic event payloads

`VisualTreeChangeEventArgs` and `StaticResourceResolvedEventArgs` are public, unsealed `EventArgs` payload types in `System.Windows.Diagnostics`. They expose public getters with private setters, so consuming code can read a payload but cannot replace its stored values.

| Payload | Physical assembly | Construction | Publicly readable values |
| --- | --- | --- | --- |
| `VisualTreeChangeEventArgs` | `PresentationCore` | Public `VisualTreeChangeEventArgs(DependencyObject parent, DependencyObject child, int childIndex, VisualTreeChangeType changeType)` | `Parent`, `Child`, `ChildIndex`, `ChangeType` |
| `StaticResourceResolvedEventArgs` | `PresentationFramework` | Internal `StaticResourceResolvedEventArgs(object targetObject, object targetProperty, ResourceDictionary rd, object key)`; no public constructor | `TargetObject`, `TargetProperty`, `ResourceDictionary`, `ResourceKey` |

Application code can construct the visual payload directly:

```csharp
using System;
using System.Windows;
using System.Windows.Diagnostics;

var parent = new DependencyObject();
var child = new DependencyObject();
var change = new VisualTreeChangeEventArgs(
    parent: parent,
    child: child,
    childIndex: -1,
    changeType: VisualTreeChangeType.Remove);

EventHandler<VisualTreeChangeEventArgs> callback = (sender, e) =>
    Console.WriteLine($"{e.ChangeType}: {e.ChildIndex}");
callback(null, change);
```

The callback above is owned and invoked by the caller. Constructing the payload does not change a visual tree.

A normal consuming assembly cannot construct `StaticResourceResolvedEventArgs`, because its only implementation constructor is internal to `PresentationFramework`. Consumer code can accept and inspect an instance supplied by some separately available producer:

```csharp
using System.Windows.Diagnostics;

static object ReadKey(StaticResourceResolvedEventArgs payload) =>
    payload.ResourceKey;
```

This payload cohort does not establish that such a producer or event is available. Reflection used by focused validation tests to reach the internal constructor and private setters is test machinery, not a public construction pattern.

Both constructors assign their four inputs directly. Reference values retain identity and may be null under the genuine oblivious-nullability contract. `VisualTreeChangeEventArgs` preserves the full signed `childIndex` range and defined or undefined `VisualTreeChangeType` values. The static-resource payload performs no lookup, dictionary-membership check, clone, or resolution; its `object` values preserve boxed identity.

The parameterless internal constructor shown in genuine reference C# for `StaticResourceResolvedEventArgs` is a reference-assembly placeholder. The genuine implementation and RPF source use the internal four-parameter constructor shown above. Neither type declares a dedicated companion delegate in this cohort.

The accepted validation result and exact source authority are recorded in the [diagnostic carrier validation dossier](validation/diagnostic-carriers-2026-10-18/README.md). No visual-tree notification, resource-diagnostics pipeline, framework dispatch, native integration, or Windows behavior is established by these payload classes or the caller-owned example.
