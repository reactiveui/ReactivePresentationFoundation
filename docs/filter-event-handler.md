# FilterEventHandler

`System.Windows.Data.FilterEventHandler` is a public delegate in `PresentationFramework` with WPF's oblivious nullable contract:

```csharp
public delegate void FilterEventHandler(object sender, FilterEventArgs e);
```

The handler receives the event source and filter event data. Direct typed invocation preserves both supplied object references, including nulls; the delegate adds no argument validation. Changes to `FilterEventArgs.Accepted` are visible through the same event-data instance. The delegate and `System.Windows.Data.FilterEventArgs` are physically owned by `PresentationFramework`.

```csharp
using System.Windows.Data;

FilterEventHandler handler = (sender, e) => { };
handler(sender: null, e: null);
```

Normal CLR multicast rules apply: handlers run in invocation-list order and share the supplied arguments. A later handler can observe and change an earlier handler's `Accepted` mutation. If a handler throws, direct invocation propagates that same exception object and skips subsequent handlers.

## Validation scope

The [validation record](../validation/FilterEventHandlerParityV1414/README.md) describes the genuine WindowsDesktop 10.0.13 reference caller, raw metadata comparison, physical ownership checks, and focused tests. The one new focused test passed in an aggregate of 11 passing cases; the other 10 are existing context. Raw metadata equality passed with 159 leaf mutation controls rejected. The genuine-reference caller passed on actual .NET 10.0.13 on the third launch; both earlier failed launches are retained. See the [accepted evidence record](validation/document-data-contracts-2026-10-17/README.md).

The ordinary delegate source definition is declaration-only for coverage accounting; executable source coverage is not applicable. The accepted checks cover CLR delegate identity, argument identity, nulls, mutable acceptance, multicast order, and exception propagation. They do not establish a `CollectionView` engine, collection filtering integration, or full WPF behavior.
