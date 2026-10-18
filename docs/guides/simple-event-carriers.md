# Resize and packaging event data

`AutoResizedEventArgs` and `PackagingProgressEventArgs` store caller-supplied values. Both are public, unsealed `EventArgs` subclasses with one public constructor and getter-only properties.

| Carrier | Canonical assembly | Constructor | Properties |
| --- | --- | --- | --- |
| `System.Windows.AutoResizedEventArgs` | `PresentationCore` | `AutoResizedEventArgs(Size size)` | `Size Size { get; }` |
| `System.Windows.Xps.Packaging.PackagingProgressEventArgs` | `ReachFramework` | `PackagingProgressEventArgs(PackagingAction action, int numberCompleted)` | `PackagingAction Action { get; }`, `int NumberCompleted { get; }` |

Their companion delegates have these signatures:

```csharp
// System.Windows, PresentationCore
public delegate void AutoResizedEventHandler(object sender, AutoResizedEventArgs e);

// System.Windows.Xps.Packaging, ReachFramework
public delegate void PackagingProgressEventHandler(object sender, PackagingProgressEventArgs e);
```

For example, callers can construct a payload and invoke their own handler:

```csharp
using System;
using System.Windows;
using System.Windows.Xps.Packaging;

var resized = new AutoResizedEventArgs(size: new Size(640, 480));
Size snapshot = resized.Size;
AutoResizedEventHandler onResize = (sender, e) =>
    Console.WriteLine(e.Size);
onResize(new object(), resized);

var progress = new PackagingProgressEventArgs(
    action: PackagingAction.ResourceAdded, numberCompleted: 4);
PackagingProgressEventHandler onProgress = (sender, e) =>
    Console.WriteLine($"{e.Action}: {e.NumberCompleted}");
onProgress(new object(), progress);
```

The resize constructor copies the supplied `Size`, and its getter returns a value copy. Changing the original value or a returned copy does not change the payload. The payload preserves the components of any supplied `Size`; creating or changing the `Size` itself follows that type's rules. The packaging constructor stores the enumeration value and signed integer without validation, including undefined `PackagingAction` values and negative counts; its getters return those stored values.

These types provide event data and callable delegate contracts. They do not produce resize or packaging events, create windows, call native APIs, or run an XPS packaging backend. Caller-invoked handlers do not demonstrate framework event dispatch or genuine Windows behavior.

See the [validation scope and source authority](../validation/simple-event-carriers-2026-10-18/README.md) for the acceptance status and evidence boundary.
