# FrameworkElement data context changes

`FrameworkElement.DataContextChanged` accepts WPF's
`DependencyPropertyChangedEventHandler`. Its arguments identify
`FrameworkElement.DataContextProperty` and contain the actual previous and new
effective values. The sender is the element whose context changed.

```csharp
DependencyPropertyChangedEventHandler handler = (sender, change) =>
{
    Console.WriteLine($"{change.OldValue} -> {change.NewValue}");
};

element.DataContextChanged += handler;
element.DataContext = viewModel;
element.DataContextChanged -= handler;
```

## Migrating existing RPF callers

This corrects a public event ABI: earlier RPF builds exposed `EventHandler` and
`EventArgs.Empty`. Rebuild applications and libraries that subscribe to this
event against the updated RPF assemblies. Previously compiled subscribers must
be rebuilt because the event add and remove methods now accept a different
delegate type.

Replace explicitly declared `EventHandler` variables with
`DependencyPropertyChangedEventHandler`. Change named handlers' second parameter
from `EventArgs` to `DependencyPropertyChangedEventArgs`. Lambdas that ignore the
arguments generally need only a rebuild. Consumers that depended on repeated
notifications for equal assignments should request their own refresh explicitly;
the public event now represents actual effective context changes.

## Effective values and inheritance

Changes can come from `DataContext`, `SetValue`, a binding, styles, inherited
context updates, or clearing a local value. The payload describes the resolved
effective values, including coercion, rather than the proposed setter input.
Assigning an equal effective value does not raise an event. Setting or clearing
a local value that equals the inherited context also does not raise an event.

Subscribing captures the current inherited value before a later parent update
can replace it. A local context masks parent changes; clearing it exposes the
latest inherited context and reports the local value as the old value.

## Callbacks and binding updates

Callbacks run on the element's owning dispatcher thread. Adding or removing a
handler checks thread access, as do property changes.

An event handler can change the context again. Each event retains its original
old and new values; reading `DataContext` afterwards returns the latest value.
Binding and descendant refresh work uses the latest committed context. Callers
should not rely on a particular ordering between their handlers and binding
updates.

If a handler throws, the element still attempts its independent trigger and
descendant refresh phases, then preserves the original exception. A failure in
an earlier property callback also does not hide an already committed context
change. As with ordinary multicast events, a throwing handler stops later
handlers in that invocation.

## Validation

`FrameworkElementDataContextChangedTests` checks the exact delegate contract,
sender and payload identities, equal assignments, coerced, inherited and local
values, unsubscription, reentrant writes, binding refresh after handler failure, and
notification after an earlier property callback failure. Existing logical
ownership, template lifecycle, and parent lifetime tests cover the surrounding
parent and notification recovery paths.

This change establishes the event contract and its existing framework context
routes. It does not establish complete WPF binding or inheritance parity.
