# DPI change event arguments

`System.Windows.DpiChangedEventArgs` is a public, sealed `RoutedEventArgs`
subclass in PresentationCore. It carries the old and new `DpiScale` values for
`DpiChangedEventHandler(object sender, DpiChangedEventArgs e)`. Applications can
read supplied event data and declare a typed handler; there is no public
constructor.

## Payload and inherited state

The sole declared constructor is internal, with this parameter order:

```csharp
internal DpiChangedEventArgs(
    DpiScale oldDpi, DpiScale newDpi, RoutedEvent routedEvent, object source)
```

It passes `routedEvent` and `source` to the `RoutedEventArgs` constructor and
stores both scale values as value-type copies. `OldDpi` and `NewDpi` are
explicit getter-only properties backed by private readonly fields. The public
accessor metadata matches the genuine reference assembly. The retained upstream
runtime source uses auto-properties with private setters; this acceptance does
not claim identity with that private runtime implementation. Reading either property returns a value copy.

The constructor performs no additional validation, normalization, or DPI delta
calculation. Default scales, negative components, zero, NaN, and infinity remain
as supplied. Initially, `RoutedEvent` is the supplied event, `Source` and
`OriginalSource` are the supplied source, and `Handled` is false. Null event and
source inputs leave those inherited properties null. The inherited mutable state
is separate from the scale payload. See [routed event arguments](routed-event-arguments.md).

## Typed handlers

```csharp
using System.Windows;

DpiChangedEventHandler handler = (sender, e) =>
{
    DpiScale previous = e.OldDpi;
    DpiScale current = e.NewDpi;
};
```

This example declares a standalone handler. Direct invocation of the delegate
passes the supplied sender and argument instance. `DpiChangedEventArgs` declares
no `InvokeEventHandler` override and inherits the base implementation. The typed
delegate alone does not establish dispatch through a routed DPI event.

## Scope and verification

The [validation fixture](../validation/DpiChangedEventArgsParityV1483/README.md)
contains shape, constructor, payload-copy, inherited-state, and direct typed
delegate checks using a caller compiled against genuine WindowsDesktop
references. Its custom event supplies constructor state; the fixture does not
raise that event through a route.

Accepted bounded validation: the official-reference-compiled caller passed against the six physical candidate assemblies; 6/6 focused tests passed with zero failures and zero skips. Raw and semantic declared public/protected metadata equality passed against Microsoft.WindowsDesktop.App.Ref 10.0.13, including nullable encodings. Rejected leaf mutations: `DpiChangedEventArgs`: 88; `DpiChangedEventHandler`: 159. Selected whole-source executable coverage passed at 7/7 lines (100%); branches 0/0 (N/A). Declaration-only delegates have no executable denominator. These are reference-assembly comparisons and candidate executions, not a Windows WPF runtime oracle or acceptance across all target frameworks.

See the [sealed validation dossier](validation/navigation-dpi-contracts-2026-10-17/README.md).

Final coverage uses the third focused launch and coverage-third.cobertura.xml: the complete argument source plus the complete factory expression at schema/browser-core-api.cs.template line 53. Earlier coverage attempts remain in the dossier: the first used a bad relative settings path; the second passed all six tests but had stale instrumented DLLs and unusable coverage. Restored DLL hashes were verified before the successful third launch. These coverage collection problems are not contract test failures. No Window DPI integration or automatic propagation is established.

The sixth focused case verifies DpiEventFactory, which preserves old/new scale values and the supplied event while leaving source null.
