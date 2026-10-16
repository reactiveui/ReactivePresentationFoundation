# Keyboard and mouse wheel event registration

`Keyboard.KeyDownEvent`, `Keyboard.KeyUpEvent`, `Mouse.MouseWheelEvent` and
`Mouse.PreviewMouseWheelEvent` are registered routed events. Their corresponding
`UIElement` fields call `AddOwner(typeof(UIElement))` on those identifiers.
An owner field and its `UIElement` alias therefore reference the same object;
handlers installed using either field observe the same event.

| Identifier | Original `OwnerType` | `HandlerType` | Routing |
| --- | --- | --- | --- |
| `KeyDown` | `Keyboard` | `KeyEventHandler` | Bubble |
| `KeyUp` | `Keyboard` | `KeyEventHandler` | Bubble |
| `MouseWheel` | `Mouse` | `MouseWheelEventHandler` | Bubble |
| `PreviewMouseWheel` | `Mouse` | `MouseWheelEventHandler` | Tunnel |

Adding `UIElement` ownership preserves the original `OwnerType`, handler type
and identity. `EventManager.GetRoutedEvents()` contains each selected identity
once. Owner catalog queries include it for its original owner and, after alias
initialization, for `UIElement`. Repeating `AddOwner(typeof(UIElement))` preserves
that identity without adding duplicate catalog entries.

The owner initializers register directly rather than reading `UIElement` fields.
They do not force owner static constructors while holding the registry lock.
The three types retain `BeforeFieldInit`; this change introduces no explicit
static constructor. Catalog queries do not promise to initialize arbitrary
owner types.

```csharp
element.KeyDown += OnKeyDown;
element.RaiseEvent(new KeyEventArgs(Key.A)
{
    RoutedEvent = Keyboard.KeyDownEvent,
});
element.KeyDown -= OnKeyDown;
```

Typed `UIElement` wrappers and class handlers use these shared identifiers.
The focused fixture checks bubbling and tunneling delivery, typed payloads,
class-handler ordering and wrapper removal.

The public declarations and XML from `Microsoft.WindowsDesktop.App.Ref` 10.0.13
support the selected API shape: three types and eight declared public static
readonly `RoutedEvent` fields. The comparison includes type flags, base types,
field flags/types and effective nullability; all eight fields have `Unknown`
read/write nullability. Scoped annotation directives preserve those declarations.
Public metadata and XML cannot prove native runtime alias identity, routing or
catalog publication. Those behaviors, including original-owner preservation,
are tested RPF candidate policies. Official native PresentationCore execution
was unavailable on the Linux validation host, so this is not a native runtime
parity claim.

This section does not canonicalize `TextInput`: the required nonstatic
`TextCompositionManager` is absent. Keyboard focus registration remains deferred
pending its typed event arguments/device hierarchy. The schema's `GotFocus`
alias issue is separate. No schema or generated event source was changed; the
current generator already emits CLR wrappers only.

See the [validation fixture](../validation/InputEventRegistration/README.md)
for retained metadata, fresh-process initialization checks, genuine caller
execution and changed-line coverage for commit `bfd50780`.
