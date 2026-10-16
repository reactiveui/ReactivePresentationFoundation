# Handled routed events

`UIElement.AddHandler(RoutedEvent, Delegate, bool handledEventsToo)` registers
an instance handler that can observe events already marked as handled:

```csharp
RoutedEventHandler observer = (sender, args) => Console.WriteLine(args.Handled);
element.AddHandler(routedEvent, observer, handledEventsToo: true);
element.RemoveHandler(routedEvent, observer);
```

The two-argument overloads default to `handledEventsToo: false`. Existing
`EventHandler<RoutedEventArgs>` registrations and typed event accessors continue
to work through compatibility adapters. `ObserveEvent` uses an ordinary
registration, so it does not opt into handled events.

## Eligibility and traversal

Eligibility is checked immediately before each individual delegate invocation,
including each member of a multicast delegate. An ordinary handler runs only
while `Handled` is false; an opted-in handler runs either way. A handler can set
`Handled` to suppress later ordinary handlers, or clear it so later ordinary
handlers become eligible again. Handling does not stop route traversal.

`RaiseEvent` captures the raising element and its consecutive `UIElement`
visual parents. Bubble order runs from the raising element toward the root;
tunnel order reverses that route; direct events visit only the raising element.
This traversal does not bridge a non-`UIElement` visual parent or construct a
logical or mixed content route.

At each element, the corresponding input hook runs before registered handlers
only when the event is not already handled. Prehandled events suppress those
hooks, including key, text, wheel and focus hooks, while opted-in instance
handlers still run. Clearing `Handled` in a handler does not retroactively invoke
that element's skipped hook; subsequent elements use the current value.

## Stable registrations during a raise

The complete route and every element's class and instance handler lists are
captured before the first callback. Class registrations are snapshotted per
element; concurrent publication is not globally atomic across the route. Attaching or detaching elements, adding handlers or removing
handlers during delivery does not change that active snapshot. A subsequent
raise, including a nested raise, captures the then-current tree and registrations.

Duplicate registrations remain separate and preserve registration order.
Removal deletes the last matching contiguous invocation sequence, following
delegate removal semantics for single and multicast delegates. Typed adapters
retain the original delegate identity for removal. Removal has no handled flag
parameter: equal delegates registered with different flags are removed by the
last matching sequence, not by flag.

## Compatibility scope

The canonical overload's public declaration and effective nullability match
`Microsoft.WindowsDesktop.App.Ref` 10.0.13. Its two reference parameters have
`Unknown` read/write nullability; `bool` and `void` have `NotNull` states.
The initial nullable annotations caused a declaration/warning regression;
disabling annotations around this declaration corrected it without changing the
body. Runtime null checks remain. Neither reference nor candidate declares this
three-parameter overload on `IInputElement`.

The same unchanged caller compiled against the genuine reference assemblies
executes against RPF and verifies handled observation and removal. This is
candidate execution plus public metadata evidence, not an official WPF runtime
behavior comparison. Native input/device behavior and mixed content routes remain separate work.
Class-event registration was outside this original evidence capture; current
[class-handler APIs and delivery](class-event-handlers.md) have separate evidence.

See the [validation record](../validation/HandledEventRouting/README.md) for the
seven focused tests, final Release coverage and pinned build provenance.
