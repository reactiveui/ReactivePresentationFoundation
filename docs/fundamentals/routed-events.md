# Routed events

[Docs](../README.md) > [Fundamentals](README.md) > Routed events

**In one line:** a routed event is an event that travels through the tree of elements.

So a parent can handle an event from its child. A click on the text inside a button can be heard by the button, the panel around it and the window.

## Handle many buttons with one handler

Put one handler on a parent to hear every child. This suits work on the screen itself. For the actions of your app, such as saving, [commands](commands.md) are the usual choice.

```xml
<StackPanel x:Name="Toolbar">
    <Button x:Name="BoldButton" Content="Bold" />
    <Button x:Name="ItalicButton" Content="Italic" />
</StackPanel>
```

```csharp
Toolbar.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnToolbarClick));

private void OnToolbarClick(object sender, RoutedEventArgs e)
{
    var button = (Button)e.Source;
    Title = $"Clicked {button.Name}";
}
```

`ButtonBase` is in `System.Windows.Controls.Primitives`.

> [!IMPORTANT]
> **Limit: add attached events in C#.** The portable XAML compiler does not accept `ButtonBase.Click="..."` on a parent element yet. Use `AddHandler`.

`sender` is the element you attached the handler to. `e.Source` is the element that raised the event. `e.OriginalSource` is the deepest visual part that was hit.

## Know which way an event travels

A routing strategy says which way an event travels.

| Strategy | Path | Names |
| --- | --- | --- |
| Bubbling | From the source up to the window. | `MouseDown`, `Click` |
| Tunneling | From the window down to the source. | Start with `Preview`, such as `PreviewMouseDown` |
| Direct | Only the source. | `MouseEnter` |

Input events usually come in pairs. The tunneling `Preview` event runs first. The bubbling event runs after it.

Handle the bubbling event by default. Use the `Preview` event when you must act before the control does, such as to block a key.

![A window holds a grid, which holds a button. PreviewKeyDown travels down from the window to the button. KeyDown then travels up from the button to the window.](../images/fundamentals/routed-event-down-and-up.jpg)

## Stop an event

Set `Handled` to `true` to say the event is dealt with. Later handlers along the path are skipped.

```csharp
private void OnPreviewKeyDown(object sender, KeyEventArgs e)
{
    if (e.Key == Key.Escape)
    {
        e.Handled = true;
    }
}
```

> [!WARNING]
> **Watch out: controls can swallow events.** Some controls mark events handled themselves. A button handles the mouse events behind `Click`.

To hear a handled event anyway, pass `true` as the third argument of `AddHandler`:

```csharp
Toolbar.AddHandler(UIElement.MouseDownEvent, new MouseButtonEventHandler(OnAnyMouseDown), handledEventsToo: true);
```

## Subscribe reactively

This example observes clicks on one button.

```csharp
using ReactiveUI.Primitives;

IDisposable subscription = BoldButton.ObserveClick()
    .Subscribe(static e => Console.WriteLine("Bold"));

subscription.Dispose();
```

Attached events have static methods, such as `Mouse.ObserveMouseDown(element)`. See [the reactive pages](../reactive/README.md).

## Register your own routed event

Register an event when you write a control and want parents to hear it.

```csharp
using System.Windows;
using System.Windows.Controls;

public class TemperatureDial : Control
{
    public static readonly RoutedEvent OverheatedEvent =
        EventManager.RegisterRoutedEvent(
            "Overheated",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(TemperatureDial));

    public event RoutedEventHandler Overheated
    {
        add => AddHandler(OverheatedEvent, value);
        remove => RemoveHandler(OverheatedEvent, value);
    }

    public void ReportOverheat() => RaiseEvent(new RoutedEventArgs(OverheatedEvent, this));
}
```

The strategy is `Bubble`, `Tunnel` or `Direct`.

## Handle an event for every instance

A class handler runs for every object of a type, before handlers added to the object. Register it in a static constructor.

```csharp
static TemperatureDial()
{
    EventManager.RegisterClassHandler(
        typeof(TemperatureDial),
        MouseDownEvent,
        new MouseButtonEventHandler(static (sender, e) => ((TemperatureDial)sender).Focus()));
}
```

In your own control you can also override the `On...` method, such as `OnMouseDown`.

## Look up a member

| Member | Use it to |
| --- | --- |
| `AddHandler`, `RemoveHandler` | Listen to any routed event. |
| `RaiseEvent` | Send a routed event. |
| `RoutedEventArgs.Handled` | Stop further handling. |
| `RoutedEventArgs.Source` | Find the element that raised the event. |
| `EventManager.RegisterRoutedEvent` | Define a new event. |
| `EventManager.RegisterClassHandler` | Handle an event for a whole class. |

## Go deeper

[`RoutedEvent`, `RoutedEventArgs`, `EventManager` and `EventRoute`](../reference/system-windows-core.md) are listed in the reference.

### How it works

`RaiseEvent` checks the thread. It sets `Source` to the element if `Source` is empty. It then builds the whole route and copies each element's handlers before the first handler runs.

So a handler that you add or remove during the event affects only the next one.

The route starts at the source. A `UIElement` passes to its nearest visual parent that is a `UIElement`. Without a visual parent, it asks `GetUIParentCore()`. Content such as a `Hyperlink` passes to its content parent. A tunneling route is the same list in reverse. A direct route holds only the source.

At each element the order is:

1. The element's own built-in hook, such as `OnMouseDown`, unless the event is handled.
2. Class handlers, from the most derived type to the base types.
3. Handlers added to the element, in the order you added them.

A `Preview` event and its bubbling partner use separate argument objects. RPF copies `Handled` from the first to the second. So handling a `Preview` event also hides the bubbling one from ordinary handlers.

### Every option

| Member | Effect |
| --- | --- |
| `AddHandler(RoutedEvent, EventHandler<RoutedEventArgs>)` | Adds a handler with the general delegate type. |
| `AddHandler(RoutedEvent, Delegate, bool)` | Adds a typed handler. The `bool` asks for handled events too. Default `false`. |
| `RegisterClassHandler(Type, RoutedEvent, Delegate, bool)` | Adds a class handler. The `bool` is the same choice. |
| `RoutedEvent.AddOwner(Type)` | Lets another type find the event by name. |
| `GetRoutedEvents()` | Lists every registered event. |
| `RoutedEventArgs.OriginalSource` | Keeps the first source, even when `Source` changes. |
| `RoutedEventArgs.OnSetSource` | Override it to react when `Source` changes. |
| `RoutedEventArgs.InvokeEventHandler` | Override it to call your delegate type without reflection. |

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `ArgumentException` | The handler type is neither the event's `HandlerType` nor `RoutedEventHandler`. |
| `ArgumentException` | The name is already registered for that owner, or the strategy is not defined. |
| `ArgumentException` | A class handler's type is not a `UIElement`, `ContentElement` or `UIElement3D`. |
| `InvalidOperationException` | You change `RoutedEvent` while the event is being routed. |
| `InvalidOperationException` | The chain of parents forms a loop. |

An exception from a handler stops the route. It reaches the code that called `RaiseEvent`.

### Threading

`AddHandler`, `RemoveHandler` and `RaiseEvent` need the element's thread. You can register events and class handlers from any thread. A new class handler also applies to objects that already exist.

### Performance

RPF reuses one route list per thread. It caches the handler list of each element until you change it. It caches class handlers for each type and event, and clears that cache when you register one.

### Extend or replace it

- Override the `On...` method in your own control. It runs before class handlers.
- Derive your own event data from `RoutedEventArgs` to carry values.
- Use `handledEventsToo` to watch events that a control marks handled.

### Differences from WPF

- Compiled XAML connects only a fixed list of events, and does not accept attached event syntax. See [XAML](xaml.md#go-deeper).
- Every routed event also has an observable, such as `ObserveClick()`.

### Source

- `src/RPF.PresentationCore/UIElement.HandlerSnapshots.cs`
- `src/RPF.PresentationCore/RoutedEventRouteEntry.cs`
- `src/RPF.PresentationCore/EventManager.Registry.cs`
- `src/RPF.PresentationCore/EventManager.ClassHandlers.cs`

## See also

- [Input](input.md)
- [Commands](commands.md)
- [Element trees](trees.md)
