# Selection change event arguments

`System.Windows.Controls.SelectionChangedEventArgs` provides a typed routed-event
payload, paired with `SelectionChangedEventHandler(object sender,
SelectionChangedEventArgs e)`. The existing generated API has been corrected and migrated to manually maintained
class and delegate files, removed from `schema/selection-events.cs.template` and
`schema/wpf-events.json`. The accepted .NET 10 evidence is sealed in the
[dated dossier](validation/selection-changed-event-args-2026-10-17/README.md).

The public constructor takes a `RoutedEvent`, a removed-items `IList`, and an
added-items `IList`. It rejects null arguments in that order, using parameter
names `id`, `removedItems`, and `addedItems`. It assigns the event identifier and
copies each input into a separate `object[]`, preserving order, nulls, duplicate
entries, and object identity. These are shallow copies: later input-list edits
do not change the arrays, but referenced objects remain shared.

`RemovedItems` and `AddedItems` expose those same arrays as `IList` on each read.
They are fixed-size **and writable**: index replacement is allowed, while adding
or removing entries throws `NotSupportedException`. They are not read-only
collections, and changing an exposed array slot changes subsequent reads.

```csharp
using System.Collections;
using System.Windows;
using System.Windows.Controls;

RoutedEvent changed = EventManager.RegisterRoutedEvent(
    "SelectionDelta", RoutingStrategy.Bubble,
    typeof(SelectionChangedEventHandler), typeof(MyEventOwner));
var removed = new ArrayList { "old" };
var added = new ArrayList { "new" };
var args = new SelectionChangedEventArgs(changed, removed, added);
added[0] = "later";             // args.AddedItems[0] is still "new".
args.AddedItems[0] = "revised"; // Writable snapshot slot.

public sealed class MyEventOwner { }
```

The inherited `RoutedEventArgs` members remain usable, including `RoutedEvent`,
`Source`, `OriginalSource`, and `Handled`; see
[routed event arguments](routed-event-arguments.md) for their behavior.

The protected `InvokeEventHandler` override casts the supplied delegate to
`SelectionChangedEventHandler` and invokes it with the supplied target and this
payload. Normal multicast delegate semantics apply: handlers run in invocation
order, and a thrown exception propagates directly and prevents later handlers
from running. A null target is forwarded, a delegate of another type causes
`InvalidCastException`, and a null delegate causes `NullReferenceException`.

This scope covers the public payload, delegate, and protected typed dispatch.
The canonical internal constructor and item-info properties depend on
`Selector`/`ItemsControl` internals and are omitted. This addition does not
establish selection-control integration. The
[validation harness](../validation/SelectionChangedEventArgsParityV1260/README.md)
retains the complete canonical source and describes verification scope.

The accepted recovery-v1271 cohort passed four focused tests and the official
WindowsDesktop 10.0.13 compiled caller against six physical RPF assemblies.
Whole executable payload coverage is 15/15 lines; no branches were reported.
The delegate is metadata-only, with no executable sequence points, so executable
coverage is not applicable to it. Complete declared public/protected metadata
matched raw and semantically for both class and delegate, rejecting 141 and 143
actual leaf mutations respectively. Six-module PDB/source verification retained
1,051 documents. Strict framework and facade builds passed with zero warnings
and errors for net10 only. This does not claim full Selector integration,
Windows WPF runtime execution, other-framework acceptance or a clean-main build.
