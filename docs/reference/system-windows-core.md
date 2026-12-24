# System.Windows (PresentationCore)

[Docs](../README.md) > [API reference](README.md) > System.Windows (PresentationCore)

`System.Windows` holds the basic building blocks of an RPF user interface: elements, routed events, the clipboard, drag and drop, and font and text settings. This page covers the types in the `PresentationCore` library. Types such as `Window`, `FrameworkElement` and `Application` come from `PresentationFramework`, so they are not listed here.

Start with [Element trees](../fundamentals/trees.md), [Routed events](../fundamentals/routed-events.md) and [Layout](../fundamentals/layout.md). Many members follow a shared pattern, such as `OnX` methods. [Member conventions](member-conventions.md) explains the patterns once.

## Elements

Most controls inherit from `UIElement`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `UIElement` | class | The base class for things you see and interact with. | `Visibility`, `IsEnabled`, `Opacity`, `RenderTransform`, `Focus`, `Measure`, `Arrange`, `AddHandler` |
| `ContentElement` | class | The base class for non-visual parts that still get input, such as a `Run` of text in a document. | `Focus`, `IsEnabled`, `InputBindings`, `AddHandler` |
| `UIElement3D` | abstract class | A 3D object that gets input. | `InvalidateModel`, `OnUpdateModel`, `AddHandler` |
| `IInputElement` | interface | What `UIElement`, `ContentElement` and `UIElement3D` have in common for input. | `Focus`, `CaptureMouse`, `AddHandler`, `KeyDown` |
| `IContentHost` | interface | Implemented by an element that draws `ContentElement` items, such as a text block. | `InputHitTest`, `GetRectangles`, `HostedElements` |
| `ContentOperations` | class | Finds or sets the parent of a `ContentElement`. | `GetParent`, `SetParent` |
| `Visibility` | enum | Says if an element is drawn and takes space. | Values: `Visible`, `Hidden`, `Collapsed` |

`Hidden` keeps the space empty. `Collapsed` takes no space.

`ContentElement` and `UIElement3D` share the input, focus and command members listed below. The same is true of `IInputElement`, which lists them as an interface. `ContentElement` has no layout or drawing members.

<details>
<summary><code>UIElement</code> members: layout and position</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Measure` | method | `void Measure(Size availableSize)` | Asks the element how much room it wants, given the room on offer. Throws `InvalidOperationException` from a thread other than the UI thread. |
| `Arrange` | method | `void Arrange(Rect finalRect)` | Gives the element its final rectangle. Throws `InvalidOperationException` from a thread other than the UI thread. |
| `DesiredSize` | property | `Size` | The size the element asked for in the last measure. |
| `RenderSize` | property | `Size` | The size the element has after arrange. |
| `InvalidateMeasure` | method | `void InvalidateMeasure()` | Asks for a new measure on the next layout pass. |
| `InvalidateArrange` | method | `void InvalidateArrange()` | Asks for a new arrange on the next layout pass. |
| `UpdateLayout` | method | `void UpdateLayout()` | Runs the waiting layout passes now. |
| `IsMeasureValid` | property | `bool` | `false` when the element waits for a new measure. |
| `IsArrangeValid` | property | `bool` | `false` when the element waits for a new arrange. |
| `LayoutUpdated` | event | `EventHandler` | Raised after a layout pass. |
| `MeasureCore`, `MeasureLayoutCore` | method | `Size MeasureCore(Size availableSize)`, `Size MeasureLayoutCore(Size availableSize)` | The protected methods that do the measuring. |
| `ArrangeCore`, `ArrangeLayoutCore` | method | `void ArrangeCore(Rect finalRect)`, `void ArrangeCore(Size finalSize)`, `void ArrangeLayoutCore(Rect finalRect)` | The protected methods that do the arranging. |
| `GetLayoutClip` | method | `Geometry GetLayoutClip(Size layoutSlotSize)` | A protected method that returns the area the element is cut to when it is too big for its space. |
| `Visibility` | property | `Visibility` | Shows the element, hides it, or removes it from the layout. Default: `Visible`. |
| `IsVisible` | property | `bool` | `true` when the element and every parent are visible. |
| `IsVisibleChanged` | event | `DependencyPropertyChangedEventHandler` | Raised when `IsVisible` changes. |
| `TranslatePoint` | method | `Point TranslatePoint(Point point, UIElement relativeTo)` | Converts a point from this element's coordinates to another element's. Throws `ArgumentNullException` when `relativeTo` is `null`. |
| `Uid` | property | `string` | A text name that tools such as translators use to find the element. Default: an empty string. |
| `PersistId` | property | `int` | An old WPF number for saving page state. Its value has no defined meaning. |

</details>

<details>
<summary><code>UIElement</code> members: drawing and appearance</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Opacity` | property | `double` | How see-through the element is, from 0 (invisible) to 1 (solid). Default: `1.0`. |
| `OpacityMask` | property | `Brush` | A brush whose alpha values fade parts of the element. Default: `null`. |
| `Clip` | property | `Geometry` | A geometry that cuts off everything outside it. Default: `null`. |
| `ClipToBounds` | property | `bool` | Cuts off child content that goes past the element's edges. Default: `false`. |
| `RenderTransform` | property | `Transform` | Moves, turns or scales the element after layout. Default: `Transform.Identity`. |
| `RenderTransformOrigin` | property | `Point` | The center of that transform, where 0 to 1 means a fraction of the element's size. Default: `(0, 0)`. |
| `Effect` | property | `Effect` | A visual effect, such as a blur or drop shadow. Default: `null`. |
| `BitmapEffect`, `BitmapEffectInput` | property | `BitmapEffect`, `BitmapEffectInput` | Old WPF members. Limit: they change no pixels. Use `Effect`. The default is `null` for both. |
| `CacheMode` | property | `CacheMode` | Keeps a drawn copy of the element so it is not drawn again each frame. Default: `null`. |
| `SnapsToDevicePixels` | property | `bool` | Lines edges up with screen pixels to stop blur. Default: `false`. |
| `InvalidateVisual` | method | `void InvalidateVisual()` | Asks for the element to be drawn again. |
| `OnRender` | method | `void OnRender(DrawingContext drawingContext)` | Override it to draw the element yourself. |
| `BeginAnimation`, `ApplyAnimationClock` | method | `void BeginAnimation(DependencyProperty dp, AnimationTimeline animation)`, `void ApplyAnimationClock(DependencyProperty dp, AnimationClock clock)` | Starts an animation on a property, or attaches a clock. A `null` property throws `ArgumentNullException`. |
| `GetAnimationBaseValue` | method | `object GetAnimationBaseValue(DependencyProperty dp)` | The value of a property without animation. |
| `HasAnimatedProperties` | property | `bool` | `true` when an animation is attached to a property of the element. |

</details>

<details>
<summary><code>UIElement</code> members: focus and keyboard</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Focusable` | property | `bool` | Says if the element can receive focus. Default: `false`. |
| `Focus` | method | `bool Focus()` | Moves keyboard focus to the element and returns `true` when it worked. On `UIElement3D`, it throws `InvalidOperationException` when the parents of the element form a loop. |
| `MoveFocus` | method | `bool MoveFocus(TraversalRequest request)` | Moves focus to a neighbor. Limit: on its own this class returns `false`; `FrameworkElement` does the work. Throws `ArgumentNullException` when `request` is `null`. |
| `PredictFocus` | method | `DependencyObject? PredictFocus(FocusNavigationDirection direction)` | Says which element focus would move to. Limit: on its own this class returns `null`; `FrameworkElement` does the work. |
| `IsFocused` | property | `bool` | `true` when the element has focus inside its focus scope. |
| `IsKeyboardFocused` | property | `bool` | `true` when the element receives the keys now. |
| `IsKeyboardFocusWithin` | property | `bool` | `true` when the element or a child has keyboard focus. |
| `IsKeyboardFocusedChanged`, `IsKeyboardFocusWithinChanged` | event | `DependencyPropertyChangedEventHandler` | Raised when those two properties change. |
| `FocusableChanged` | event | `DependencyPropertyChangedEventHandler` | Raised when `Focusable` changes. |
| `HasEffectiveKeyboardFocus` | property | `bool` | A protected property that a control overrides to say it counts as focused. |
| `GotFocus`, `LostFocus` | event | `RoutedEventHandler` | Focus inside the focus scope arrived or left. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `GotKeyboardFocus`, `LostKeyboardFocus` | event | `KeyboardFocusChangedEventHandler` | Keyboard focus arrived or left. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `PreviewGotKeyboardFocus`, `PreviewLostKeyboardFocus` | event | `KeyboardFocusChangedEventHandler` | Runs first, so you can stop the focus change. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `KeyDown`, `PreviewKeyDown` | event | `KeyEventHandler` | A key was pressed. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `KeyUp`, `PreviewKeyUp` | event | `KeyEventHandler` | A key was let go. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `TextInput`, `PreviewTextInput` | event | `TextCompositionEventHandler` | Typed text is ready. `AddHandler` throws `ArgumentException` for a wrong handler type on `PreviewTextInput`. It does not check the type for `TextInput`. |
| `IsInputMethodEnabled` | property | `bool` | `true` when the system input method may work on this element. |

</details>

<details>
<summary><code>UIElement</code> members: mouse</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsMouseOver` | property | `bool` | `true` when the pointer is over the element or a child. |
| `IsMouseDirectlyOver` | property | `bool` | `true` when the pointer is over the element itself, not a child. |
| `IsMouseCaptured` | property | `bool` | `true` when the element holds the mouse capture. |
| `IsMouseCaptureWithin` | property | `bool` | `true` when the element or a child holds the capture. |
| `IsMouseDirectlyOverChanged`, `IsMouseCapturedChanged`, `IsMouseCaptureWithinChanged` | event | `DependencyPropertyChangedEventHandler` | Raised when the matching property changes. |
| `CaptureMouse`, `ReleaseMouseCapture` | method | `bool CaptureMouse()`, `void ReleaseMouseCapture()` | Takes all mouse input, then gives it back. |
| `MouseEnter`, `MouseLeave` | event | `MouseEventHandler` | The pointer moved onto or off the element. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `MouseMove`, `PreviewMouseMove` | event | `MouseEventHandler` | The pointer moved. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `MouseDown`, `PreviewMouseDown`, `MouseUp`, `PreviewMouseUp` | event | `MouseButtonEventHandler` | Any mouse button was pressed or let go. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `MouseLeftButtonDown`, `PreviewMouseLeftButtonDown`, `MouseLeftButtonUp`, `PreviewMouseLeftButtonUp` | event | `MouseButtonEventHandler` | The left button was pressed or let go. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `MouseRightButtonDown`, `PreviewMouseRightButtonDown`, `MouseRightButtonUp`, `PreviewMouseRightButtonUp` | event | `MouseButtonEventHandler` | The right button was pressed or let go. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `MouseWheel`, `PreviewMouseWheel` | event | `MouseWheelEventHandler` | The wheel turned. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `GotMouseCapture`, `LostMouseCapture` | event | `MouseEventHandler` | The element took or lost the capture. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `QueryCursor` | event | `QueryCursorEventHandler` | Lets the element choose the cursor. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |

</details>

<details>
<summary><code>UIElement</code> members: touch and manipulation</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TouchDown`, `PreviewTouchDown`, `TouchMove`, `PreviewTouchMove`, `TouchUp`, `PreviewTouchUp` | event | `EventHandler<TouchEventArgs>` | A finger touched, moved or lifted. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `TouchEnter`, `TouchLeave` | event | `EventHandler<TouchEventArgs>` | A finger moved onto or off the element. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `GotTouchCapture`, `LostTouchCapture` | event | `EventHandler<TouchEventArgs>` | The element took or lost the capture of a finger. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `CaptureTouch`, `ReleaseTouchCapture` | method | `bool CaptureTouch(TouchDevice touchDevice)`, `bool ReleaseTouchCapture(TouchDevice touchDevice)` | Takes all input of one finger, then gives it back. Throws `ArgumentNullException` when the device is `null`. |
| `ReleaseAllTouchCaptures` | method | `void ReleaseAllTouchCaptures()` | Gives back every finger the element holds. |
| `AreAnyTouchesOver`, `AreAnyTouchesDirectlyOver` | property | `bool` | `true` when a finger is over the element (or over it and not a child). |
| `AreAnyTouchesCaptured`, `AreAnyTouchesCapturedWithin` | property | `bool` | `true` when the element (or a child) holds a finger. |
| `TouchesOver`, `TouchesDirectlyOver`, `TouchesCaptured`, `TouchesCapturedWithin` | property | `IEnumerable<TouchDevice>` | The list of fingers that match each of those tests. |
| `IsManipulationEnabled` | property | `bool` | Turns finger moves into manipulation events. Default: `false`. |
| `ManipulationStarting`, `ManipulationStarted`, `ManipulationDelta`, `ManipulationCompleted` | event | `EventHandler<ManipulationStartingEventArgs>`, `EventHandler<ManipulationStartedEventArgs>`, `EventHandler<ManipulationDeltaEventArgs>`, `EventHandler<ManipulationCompletedEventArgs>` | A move, resize or turn begins, goes on and ends. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `ManipulationInertiaStarting` | event | `EventHandler<ManipulationInertiaStartingEventArgs>` | The fingers lifted and the movement is about to slow down. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `ManipulationBoundaryFeedback` | event | `EventHandler<ManipulationBoundaryFeedbackEventArgs>` | A movement went past a limit. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |

</details>

<details>
<summary><code>UIElement</code> members: pen</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `StylusDown`, `PreviewStylusDown`, `StylusMove`, `PreviewStylusMove`, `StylusUp`, `PreviewStylusUp` | event | `StylusDownEventHandler`, `StylusEventHandler` | The pen touched, moved or lifted. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `StylusInAirMove`, `PreviewStylusInAirMove` | event | `StylusEventHandler` | The pen moved above the screen without touching it. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `StylusInRange`, `PreviewStylusInRange`, `StylusOutOfRange`, `PreviewStylusOutOfRange` | event | `StylusEventHandler` | The pen came close enough to be detected, or left. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `StylusEnter`, `StylusLeave` | event | `StylusEventHandler` | The pen moved onto or off the element. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `StylusButtonDown`, `PreviewStylusButtonDown`, `StylusButtonUp`, `PreviewStylusButtonUp` | event | `StylusButtonEventHandler` | A button on the pen was pressed or let go. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `StylusSystemGesture`, `PreviewStylusSystemGesture` | event | `StylusSystemGestureEventHandler` | The system read a simple gesture, such as a tap. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `GotStylusCapture`, `LostStylusCapture` | event | `StylusEventHandler` | The element took or lost the pen capture. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `CaptureStylus`, `ReleaseStylusCapture` | method | `bool CaptureStylus()`, `void ReleaseStylusCapture()` | Takes all pen input, then gives it back. |
| `IsStylusOver`, `IsStylusDirectlyOver`, `IsStylusCaptured`, `IsStylusCaptureWithin` | property | `bool` | The pen versions of the four mouse tests. |
| `IsStylusDirectlyOverChanged`, `IsStylusCapturedChanged`, `IsStylusCaptureWithinChanged` | event | `DependencyPropertyChangedEventHandler` | Raised when the matching property changes. |
| `StylusPlugIns` | property | `StylusPlugInCollection` | A protected list of plug-ins that see pen data first. |

</details>

<details>
<summary><code>UIElement</code> members: routed events, commands, drag and drop</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AddHandler`, `RemoveHandler` | method | `void AddHandler(RoutedEvent routedEvent, Delegate handler)`, `void AddHandler(RoutedEvent routedEvent, EventHandler<RoutedEventArgs> handler)`, `void AddHandler(RoutedEvent routedEvent, Delegate handler, bool handledEventsToo)`, `void RemoveHandler(RoutedEvent routedEvent, Delegate handler)`, `void RemoveHandler(RoutedEvent routedEvent, EventHandler<RoutedEventArgs> handler)` | Attaches or detaches a handler for a routed event. Throws `ArgumentNullException` for a `null` argument. `AddHandler` throws `ArgumentException` when the handler type does not fit the event. |
| `RaiseEvent` | method | `void RaiseEvent(RoutedEventArgs e)` | Sends a routed event from this element. |
| `AddToEventRoute` | method | `void AddToEventRoute(EventRoute route, RoutedEventArgs e)` | Adds this element's handlers to the path of an event. Throws `ArgumentNullException` for a `null` argument. |
| `GetUIParentCore` | method | `DependencyObject GetUIParentCore()` | A protected method that names the next element on the path. |
| `IsEnabled` | property | `bool` | Says if the element can be used. Default: `true`. |
| `IsEnabledCore` | property | `bool` | A protected property that a control overrides to disable itself. |
| `IsEnabledChanged` | event | `DependencyPropertyChangedEventHandler` | Raised when `IsEnabled` changes. |
| `IsHitTestVisible` | property | `bool` | `false` lets pointer input pass through the element. Default: `true`. |
| `IsHitTestVisibleChanged` | event | `DependencyPropertyChangedEventHandler` | Raised when `IsHitTestVisible` changes. |
| `InputHitTest` | method | `IInputElement InputHitTest(Point point)` | Returns the input element under a point. `InputHitTest` throws `InvalidOperationException` while RPF is computing bounds. It throws `ArgumentOutOfRangeException` when this element, or one inside it, reports more visual children than `GetVisualChild` returns. |
| `CommandBindings`, `InputBindings` | property | `CommandBindingCollection`, `InputBindingCollection` | The command bindings and input bindings of this element. |
| `AllowDrop` | property | `bool` | Says if the element accepts dropped data. Default: `false`. |
| `DragEnter`, `PreviewDragEnter`, `DragOver`, `PreviewDragOver` | event | `DragEventHandler` | Dragged data entered or moved over the element. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `DragLeave`, `PreviewDragLeave`, `Drop`, `PreviewDrop` | event | `DragEventHandler` | Dragged data left or was dropped. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `GiveFeedback`, `PreviewGiveFeedback` | event | `GiveFeedbackEventHandler` | Lets the drag source change the cursor. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |
| `QueryContinueDrag`, `PreviewQueryContinueDrag` | event | `QueryContinueDragEventHandler` | Lets the drag source stop or finish the drag. `AddHandler` throws `ArgumentException` for a handler of the wrong type. |

</details>

<details>
<summary><code>UIElement</code> members added by RPF</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DispatchPointerPressed`, `DispatchPointerMoved`, `DispatchPointerReleased` | method | `void DispatchPointerPressed(Point position)`, `void DispatchPointerPressed(Point position, MouseButton button)`, `void DispatchPointerMoved(Point position)`, `void DispatchPointerReleased(Point position)`, `void DispatchPointerReleased(Point position, MouseButton button)` | Sends a press, move or release at a point on the element. Throws `InvalidOperationException` off the UI thread. Does nothing when the element is disabled or not visible. |
| `DispatchPointerEntered`, `DispatchPointerExited`, `DispatchPointerCanceled` | method | `void DispatchPointerEntered(Point position)`, `void DispatchPointerExited(Point position)`, `void DispatchPointerCanceled()` | Sends entry, exit or cancel. Throws `InvalidOperationException` off the UI thread. |
| `DispatchMouseWheel` | method | `void DispatchMouseWheel(Point position, int delta)`, `void DispatchMouseWheel(Point position, int delta, bool horizontal)`, `void DispatchMouseWheel(Point position, int delta, bool horizontal, ModifierKeys modifiers)` | Sends a wheel turn as preview and bubbling events. Throws `InvalidOperationException` off the UI thread. |
| `AddTypedHandler`, `RemoveTypedHandler` | method | `void AddTypedHandler<TDelegate>(RoutedEvent routedEvent, TDelegate handler, Action<TDelegate, object, RoutedEventArgs> invoke)`, `void RemoveTypedHandler(RoutedEvent routedEvent, Delegate handler)` | Attaches or detaches a routed event handler without reflection. Throws `ArgumentNullException` for a `null` argument. |
| `OnPointerPressed`, `OnPointerMoved`, `OnPointerReleased`, `OnPointerEntered`, `OnPointerExited`, `OnPointerCanceled` | method | `void OnPointerPressed(Point position)`, `void OnPointerMoved(Point position)`, `void OnPointerReleased(Point position)`, `void OnPointerEntered(Point position)`, `void OnPointerExited(Point position)`, `void OnPointerCanceled()` | Protected methods you override to react to that input. |

</details>

### What you do with a UIElement

The three element classes share most input members. Each input event has a matching `On...` method that you can override. An event named `Preview...` travels from the window down to the element first.

| Task | Members |
| --- | --- |
| Show and hide | `Visibility`, `Opacity`, `OpacityMask`, `Clip`, `ClipToBounds`, `Effect` |
| Lay out | `Measure`, `Arrange`, `InvalidateMeasure`, `InvalidateArrange`, `UpdateLayout`, `DesiredSize`, `RenderSize` |
| Draw | `OnRender`, `InvalidateVisual`, `SnapsToDevicePixels`, `CacheMode` |
| Keyboard | `Focusable`, `Focus`, `MoveFocus`, `PredictFocus`, `IsKeyboardFocused`, `KeyDown` |
| Mouse | `CaptureMouse`, `ReleaseMouseCapture`, `IsMouseOver`, `MouseDown`, `MouseMove`, `MouseWheel` |
| Touch and pen | `CaptureTouch`, `CaptureStylus`, `IsManipulationEnabled`, `TouchDown`, `StylusDown`, `ManipulationDelta` |
| Drag and drop | `AllowDrop`, `DragEnter`, `DragOver`, `Drop`, `GiveFeedback` |
| Commands | `CommandBindings`, `InputBindings` |
| Find things | `InputHitTest`, `TranslatePoint`, `Uid` |

`OnAccessKey` runs when the element's access key is pressed. On `UIElement3D`, `OnAccessKey` takes focus and throws `InvalidOperationException` if the focus scope search finds a loop in the element tree. It throws `ArgumentException` when the element is a focus scope that remembers your own `IInputElement` class. `AddToEventRoute` and `GetUIParentCore` let advanced classes shape the path of a routed event.

> [!NOTE]
> **Use `Effect` instead.** `BitmapEffect` and `BitmapEffectInput` are old WPF members that no longer do anything.

### RPF additions on UIElement

These members are not in WPF. A host that feeds input to RPF, or a custom control, can use them. Normal apps use the routed events.

| Members | What they do |
| --- | --- |
| `DispatchPointerPressed`, `DispatchPointerMoved`, `DispatchPointerReleased`, `DispatchPointerCanceled`, `DispatchPointerEntered`, `DispatchPointerExited`, `DispatchMouseWheel` | Send pointer input to the element from code. |
| `OnPointerPressed`, `OnPointerMoved`, `OnPointerReleased`, `OnPointerCanceled`, `OnPointerEntered`, `OnPointerExited` | Override these to react to that pointer input. |
| `AddTypedHandler`, `RemoveTypedHandler` | Attach a routed event handler without using reflection. |

## Routed events

See [Routed events](../fundamentals/routed-events.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `RoutedEvent` | class | Identifies one routed event. | `Name`, `RoutingStrategy`, `HandlerType`, `OwnerType`, `AddOwner` |
| `EventManager` | class | Creates routed events and class handlers. | `RegisterRoutedEvent`, `RegisterClassHandler`, `GetRoutedEvents`, `GetRoutedEventsForOwner` (events one type owns) |
| `RoutingStrategy` | enum | Which way the event travels. | Values: `Tunnel`, `Bubble`, `Direct` |
| `RoutedEventArgs` | class | The details of one routed event. | `Handled`, `Source`, `OriginalSource`, `InvokeEventHandler` (a derived class overrides it to call its own handler type) |
| `RoutedEventHandler` | delegate | Handles a basic routed event. | Takes the sender and `RoutedEventArgs`. |
| `RoutedEventHandlerInfo` | struct | Describes one attached handler. | `Handler`, `InvokeHandledEventsToo` |
| `EventRoute` | class | The list of handlers one event will visit. | `Add`, `PushBranchNode`, `PopBranchNode`, `PeekBranchNode` and `PeekBranchSource` (read the top branch without removing it) |
| `EventPrivateKey` | class | A key that names a plain event stored by an element. | Create one static key per event. |

<details>
<summary><code>EventManager</code> and <code>RoutedEventArgs</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RegisterRoutedEvent` | method | `RoutedEvent RegisterRoutedEvent(string name, RoutingStrategy routingStrategy, Type handlerType, Type ownerType)` | Creates a routed event. Throws `ArgumentException` for an empty name, an unknown strategy, a non-delegate type or a name the owner already uses. |
| `RegisterClassHandler` | method | `void RegisterClassHandler(Type classType, RoutedEvent routedEvent, Delegate handler)` | Handles an event for every object of a class. Throws `ArgumentException` for a class that is not an element or for the wrong handler type. |
| `InvokeEventHandler` | method | `void InvokeEventHandler(Delegate genericHandler, object genericTarget)` | A protected method that calls one handler. `RoutedEventArgs` throws `InvalidOperationException` when `RoutedEvent` is not set. |

</details>

## Clipboard

The clipboard holds data that a user copies. [Clipboard](../platform/clipboard.md) explains how to use it on each system.

A **data format** is a name that says what kind of data a value is. A **data object** holds one value for each format.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Clipboard` | class | Reads and writes the system clipboard. | `SetText`, `GetText`, `SetImage`, `SetDataObject`, `SetDataAsJson`, `TryGetData`, `ContainsData`, `ContainsFileDropList`, `ContainsAudio`, `SetAudio`, `GetAudioStream`, `IsCurrent` (is this what your app put there last) |
| `DataObject` | class | Holds data in one or more formats. | `SetData`, `SetDataAsJson`, `TryGetData`, `GetFormats`, `GetDataPresent`, `ContainsFileDropList`, `ContainsAudio`, `SetAudio`, `GetAudioStream` |
| `IDataObject` | interface | The minimum a data object provides. | `GetData`, `SetData`, `GetFormats`, `GetDataPresent` |
| `ITypedDataObject` | interface | A data object that can return a checked type. | `TryGetData` |
| `DataObjectExtensions` | class | Adds `TryGetData` to any `IDataObject`. | `TryGetData` |
| `DataFormats` | class | Holds the standard format names. | `Text`, `UnicodeText`, `Html`, `Rtf`, `FileDrop`, `Bitmap`, `GetDataFormat`, `StringFormat`, `Serializable`, `OemText`, `Locale`, `Dib`, `Tiff`, `Palette`, `MetafilePicture`, `EnhancedMetafile`, `Riff`, `WaveAudio` |
| `DataFormat` | class | One registered format name and its number. | `Name`, `Id` |
| `TextDataFormat` | enum | The text formats you can ask for. | Values: `Text`, `UnicodeText`, `Rtf`, `Html`, `CommaSeparatedValue`, `Xaml` |
| `IClipboardBackend` | interface | The system service behind `Clipboard`. Platform code supplies it. | `GetDataObject`, `SetDataObject`, `Clear` |

> [!TIP]
> **Store your own objects as JSON.** Use `SetDataAsJson` and read them with `TryGetData`. For trimmed or Native AOT apps, register your JSON context with [`DataObjectJsonResolverRegistry`](rpf-presentation-core.md#setup-for-trimmed-apps).

`Clipboard.Backend` is an RPF addition. It lets a host or a test replace the system clipboard.

<details>
<summary><code>Clipboard</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Backend` | property | `IClipboardBackend` | The system service. Reading it throws `InvalidOperationException` when none is installed. |
| `ContainsData`, `GetData` | method | `bool ContainsData(string format)`, `object? GetData(string format)` | Checks for or reads one format. `ContainsData` and `GetData` throw `ArgumentException` for an empty name. |
| `ContainsText` | method | `bool ContainsText()`, `bool ContainsText(TextDataFormat format)` | Checks for text. Throws `InvalidEnumArgumentException`, a kind of `ArgumentException`, for an undefined format. |
| `GetText` | method | `string GetText()`, `string GetText(TextDataFormat format)` | Reads text, or an empty string. Throws `InvalidEnumArgumentException`, a kind of `ArgumentException`, for an undefined format. |
| `SetText` | method | `void SetText(string text)`, `void SetText(string text, TextDataFormat format)` | Copies text. Throws `InvalidEnumArgumentException`, a kind of `ArgumentException`, for an undefined format. |
| `ContainsImage`, `SetImage` | method | `bool ContainsImage()`, `void SetImage(BitmapSource image)` | Checks for or copies an image. |

</details>

<details>
<summary><code>DataObject</code>, <code>DataFormat</code> and <code>DataFormats</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetData`, `GetDataPresent` | method | `object? GetData(string format)`, `bool GetDataPresent(string format)` | Reads or checks one format. `GetData` and `GetDataPresent` throw `ArgumentException` for an empty name. |
| `TryGetData` | method | `bool TryGetData<T>(string format, out T data)` | Reads a value of a checked type. Throws `ArgumentException` for a blank format name. |
| `ContainsText`, `GetText`, `SetText` | method | `bool ContainsText(TextDataFormat format)`, `string GetText(TextDataFormat format)`, `void SetText(string textData, TextDataFormat format)` | Checks, reads or stores text. `ContainsText`, `GetText` and `SetText` throw `InvalidEnumArgumentException`, a kind of `ArgumentException`, for an undefined format. |
| `SetDataAsJson` | method | `void SetDataAsJson<T>(string format, T data)` | Stores a value as JSON. Throws `ArgumentException` for a blank or standard format name, or a data object as the value. |
| `SetFileDropList` | method | `void SetFileDropList(StringCollection fileDropList)` | Stores file paths. Throws `ArgumentException` for an empty list. |
| `DataFormat` | constructor | `DataFormat(string name, int id)` | The `DataFormat` constructor throws `ArgumentException` for an empty name. |
| `GetDataFormat` | method | `DataFormat GetDataFormat(string format)` | Finds or registers a format on `DataFormats`. Throws `ArgumentException` for an empty name. |

</details>

### Copy and paste events

You can watch or change what is copied or pasted. Attach a handler with `DataObject.AddCopyingHandler`, `AddPastingHandler` or `AddSettingDataHandler`. Detach it with `RemoveCopyingHandler`, `RemovePastingHandler` or `RemoveSettingDataHandler`. The event identifiers are `CopyingEvent`, `PastingEvent` and `SettingDataEvent`. `AddCopyingHandler`, `AddPastingHandler`, `AddSettingDataHandler`, `RemoveCopyingHandler`, `RemovePastingHandler` and `RemoveSettingDataHandler` throw `ArgumentException` unless the element is a `UIElement` or `ContentElement`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DataObjectEventArgs` | abstract class | The base class for copy and paste events. | `IsDragDrop`, `CancelCommand`, `CommandCancelled` |
| `DataObjectCopyingEventArgs` | class | Runs before data is copied. | `DataObject` |
| `DataObjectCopyingEventHandler` | delegate | Handles a copy. | Takes the sender and `DataObjectCopyingEventArgs`. |
| `DataObjectPastingEventArgs` | class | Lets you change what is pasted. | `DataObject`, `SourceDataObject`, `FormatToApply` |
| `DataObjectPastingEventHandler` | delegate | Handles a paste. | Takes the sender and `DataObjectPastingEventArgs`. |
| `DataObjectSettingDataEventArgs` | class | Lets you skip one format while copying. | `Format`, `DataObject` |
| `DataObjectSettingDataEventHandler` | delegate | Handles the setting of one format. | Takes the sender and `DataObjectSettingDataEventArgs`. |

<details>
<summary><code>DataObjectPastingEventArgs</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DataObjectPastingEventArgs` | constructor | `DataObjectPastingEventArgs(IDataObject dataObject, bool isDragDrop, string formatToApply)` | The `DataObjectPastingEventArgs` constructor throws `ArgumentException` when the format is empty or missing from the data. |
| `DataObject` | property | `IDataObject` | The data to paste. Setting a `DataObject` with no formats throws `ArgumentException`. |
| `FormatToApply` | property | `string` | The format to paste. Setting `FormatToApply` to a format the data lacks throws `ArgumentException`. |

</details>

## Drag and drop

Drag and drop moves data by dragging it with the mouse. [Drag and drop](../platform/drag-and-drop.md) shows how.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DragDrop` | class | Starts a drag and attaches drag handlers. | `DoDragDrop`, `AddDropHandler`, `AddDragOverHandler` |
| `DragDropEffects` | enum | What a drop may do. You can combine values. | Values: `None`, `Copy`, `Move`, `Link`, `Scroll`, `All` |
| `DragDropKeyStates` | enum | Which keys and buttons are down during a drag. | Values: `None`, `LeftMouseButton`, `RightMouseButton`, `MiddleMouseButton`, `ShiftKey`, `ControlKey`, `AltKey` |
| `DragAction` | enum | Whether a drag goes on, drops or stops. | Values: `Continue`, `Drop`, `Cancel` |
| `DragEventArgs` | class | Carries the data at a drop target. | `Data`, `Effects`, `AllowedEffects`, `GetPosition` |
| `DragEventHandler` | delegate | Handles `DragEnter`, `DragOver`, `DragLeave` and `Drop`. | Takes the sender and `DragEventArgs`. |
| `GiveFeedbackEventArgs` | class | Lets the source change the cursor during a drag. | `Effects`, `UseDefaultCursors` |
| `GiveFeedbackEventHandler` | delegate | Handles `GiveFeedback`. | Takes the sender and `GiveFeedbackEventArgs`. |
| `QueryContinueDragEventArgs` | class | Lets the source end a drag. | `Action`, `EscapePressed`, `KeyStates` |
| `QueryContinueDragEventHandler` | delegate | Handles `QueryContinueDrag`. | Takes the sender and `QueryContinueDragEventArgs`. |

<details>
<summary><code>DragDrop</code> members</summary>

`DoDragDrop` starts a drag. Each event below has an identifier, an `Add...Handler` method and a `Remove...Handler` method.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DoDragDrop` | method | `DragDropEffects DoDragDrop(DependencyObject dragSource, object data, DragDropEffects allowedEffects)` | Starts a drag and returns what the drop did. Throws `ArgumentException` when `dragSource` is not an element. |
| `DragEnterEvent`, `AddDragEnterHandler`, `RemoveDragEnterHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, DragEventHandler handler)` | Dragged data entered an element. Throws `ArgumentException` when the element is not an input element. |
| `PreviewDragEnterEvent`, `AddPreviewDragEnterHandler`, `RemovePreviewDragEnterHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, DragEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `DragOverEvent`, `AddDragOverHandler`, `RemoveDragOverHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, DragEventHandler handler)` | Dragged data is moving over an element. Throws `ArgumentException` when the element is not an input element. |
| `PreviewDragOverEvent`, `AddPreviewDragOverHandler`, `RemovePreviewDragOverHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, DragEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `DragLeaveEvent`, `AddDragLeaveHandler`, `RemoveDragLeaveHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, DragEventHandler handler)` | Dragged data left an element. Throws `ArgumentException` when the element is not an input element. |
| `PreviewDragLeaveEvent`, `AddPreviewDragLeaveHandler`, `RemovePreviewDragLeaveHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, DragEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `DropEvent`, `AddDropHandler`, `RemoveDropHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, DragEventHandler handler)` | The user dropped the data. Throws `ArgumentException` when the element is not an input element. |
| `PreviewDropEvent`, `AddPreviewDropHandler`, `RemovePreviewDropHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, DragEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `GiveFeedbackEvent`, `AddGiveFeedbackHandler`, `RemoveGiveFeedbackHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, GiveFeedbackEventHandler handler)` | The source may change the cursor. Throws `ArgumentException` when the element is not an input element. |
| `PreviewGiveFeedbackEvent`, `AddPreviewGiveFeedbackHandler`, `RemovePreviewGiveFeedbackHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, GiveFeedbackEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `QueryContinueDragEvent`, `AddQueryContinueDragHandler`, `RemoveQueryContinueDragHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, QueryContinueDragEventHandler handler)` | The source may stop or finish the drag. Throws `ArgumentException` when the element is not an input element. |
| `PreviewQueryContinueDragEvent`, `AddPreviewQueryContinueDragHandler`, `RemovePreviewQueryContinueDragHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, QueryContinueDragEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |

</details>

<details>
<summary><code>DragEventArgs</code> and <code>QueryContinueDragEventArgs</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Effects` | property | `DragDropEffects` | What the drop does. Setting `Effects` to an undefined flag throws `ArgumentException`. |
| `Action` | property | `DragAction` | Whether the drag goes on. Setting `Action` to an undefined value throws `ArgumentException`. |

</details>

## Windows, screens and scaling

A **presentation source** connects a tree of elements to a native window. **DPI** (dots per inch) says how sharp a screen is.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PresentationSource` | abstract class | The link between visuals and their window. | `FromVisual`, `RootVisual`, `CompositionTarget`, `ContentRendered` |
| `SourceChangedEventArgs` | class | Says an element moved to another source. | `OldSource`, `NewSource`, `OldParent` (the element's parent before the move) |
| `SourceChangedEventHandler` | delegate | Handles that change. | Takes the sender and `SourceChangedEventArgs`. |
| `DpiScale` | struct | The screen scale factor. | `DpiScaleX`, `DpiScaleY`, `PixelsPerDip`, `PixelsPerInchX`, `PixelsPerInchY` |
| `DpiChangedEventArgs` | class | Reports a new scale, for example after a window moves to another screen. | `OldDpi`, `NewDpi` |
| `DpiChangedEventHandler` | delegate | Handles the DPI change. | Takes the sender and `DpiChangedEventArgs`. |
| `HwndDpiChangedEventArgs` | class | The DPI change of a native window. | `OldDpi`, `NewDpi`, `SuggestedRect` |
| `HwndDpiChangedEventHandler` | delegate | Handles that change. | Takes the sender and `HwndDpiChangedEventArgs`. |
| `AutoResizedEventArgs` | class | Reports that a window resized itself to fit content. | `Size` |
| `AutoResizedEventHandler` | delegate | Handles that report. | Takes the sender and `AutoResizedEventArgs`. |
| `SizeChangedInfo` | class | Old and new size during layout. | `PreviousSize`, `NewSize`, `WidthChanged`, `HeightChanged` |
| `SizeToContent` | enum | Whether a window sizes itself to its content. | Values: `Manual`, `Width`, `Height`, `WidthAndHeight` |

<details>
<summary><code>PresentationSource</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FromVisual` | method | `PresentationSource? FromVisual(Visual visual)` | Returns the source that shows a visual, or `null`. |
| `FromDependencyObject` | method | `PresentationSource? FromDependencyObject(DependencyObject dependencyObject)` | Returns the source of an element or other object, or `null`. |
| `CurrentSources` | property | `IEnumerable` | Every source that is alive now. |
| `RootVisual` | property | `Visual?` | The top visual that the window shows. |
| `CompositionTarget` | property | `CompositionTarget?` | The drawing surface of the source. |
| `IsDisposed` | property | `bool` | `true` after the source has been removed. |
| `ContentRendered` | event | `EventHandler` | Raised after the content has been drawn. |
| `AddSourceChangedHandler`, `RemoveSourceChangedHandler` | method | `void AddSourceChangedHandler(IInputElement element, SourceChangedEventHandler handler)`, `void RemoveSourceChangedHandler(IInputElement element, SourceChangedEventHandler handler)` | Watches an element for a move to another source. |
| `AddSource`, `RemoveSource` | method | `void AddSource()`, `void RemoveSource()` | Protected methods a derived source calls to join or leave the live list. |
| `RootChanged` | method | `void RootChanged(Visual? oldRoot, Visual? newRoot)` | A protected method a derived source calls when the root visual changes. |
| `ClearContentRenderedListeners` | method | `void ClearContentRenderedListeners()` | A protected method that drops every `ContentRendered` handler. |
| `GetCompositionTargetCore` | method | `CompositionTarget GetCompositionTargetCore()` | The protected method that supplies the drawing surface. |

</details>

## Fonts

These values choose how text looks. See [Text and fonts](../graphics/text-and-fonts.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `FontWeight` | struct | How thick the letters are. | `ToOpenTypeWeight`, `FromOpenTypeWeight`, `Compare` |
| `FontWeights` | class | Holds the named weights. | From thin to heavy: `Thin`, `ExtraLight` (`UltraLight`), `Light`, `Normal` (`Regular`), `Medium`, `SemiBold` (`DemiBold`), `Bold`, `ExtraBold` (`UltraBold`), `Black` (`Heavy`), `ExtraBlack` (`UltraBlack`). Names in brackets are aliases. |
| `FontStyle` | struct | Upright or slanted letters. | Use `FontStyles`. |
| `FontStyles` | class | Holds the named styles. | `Normal`, `Italic`, `Oblique` |
| `FontStretch` | struct | How wide the letters are. | `ToOpenTypeStretch`, `FromOpenTypeStretch`, `Compare` |
| `FontStretches` | class | Holds the named widths. | From narrow to wide: `UltraCondensed`, `ExtraCondensed`, `Condensed`, `SemiCondensed`, `Normal` (`Medium`), `SemiExpanded`, `Expanded`, `ExtraExpanded`, `UltraExpanded` |

### OpenType features

OpenType is a font file format. A font may contain extra letter shapes. These enums ask for them. They have an effect only if the font has the feature.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `FontCapitals` | enum | Small capital letters and related styles. | Values: `Normal`, `AllSmallCaps`, `SmallCaps`, `AllPetiteCaps`, `PetiteCaps`, `Unicase`, `Titling` |
| `FontVariants` | enum | Raised, lowered and ruby text. | Values: `Normal`, `Superscript`, `Subscript`, `Ordinal`, `Inferior`, `Ruby` |
| `FontFraction` | enum | How fractions are drawn. | Values: `Normal`, `Slashed`, `Stacked` |
| `FontNumeralAlignment` | enum | Whether digits have equal width. | Values: `Normal`, `Proportional`, `Tabular` |
| `FontNumeralStyle` | enum | Digits that line up or dip below the line. | Values: `Normal`, `Lining`, `OldStyle` |
| `FontEastAsianWidths` | enum | Widths of East Asian characters. | Values: `Normal`, `Proportional`, `Full`, `Half`, `Third`, `Quarter` |
| `FontEastAsianLanguage` | enum | Which version of East Asian characters to use. | Values: `Normal`, `Jis78`, `Jis83`, `Jis90`, `Jis04`, `HojoKanji`, `NlcKanji`, `Simplified`, `Traditional`, `TraditionalNames` |

## Text layout and decoration

A **text decoration** is a line drawn with text, such as an underline.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextAlignment` | enum | Where lines sit in the space. | Values: `Left`, `Right`, `Center`, `Justify` |
| `TextWrapping` | enum | Whether long lines break. | Values: `NoWrap`, `Wrap`, `WrapWithOverflow` |
| `TextTrimming` | enum | How cut off text ends. | Values: `None`, `CharacterEllipsis`, `WordEllipsis` |
| `FlowDirection` | enum | Reading direction. | Values: `LeftToRight`, `RightToLeft` |
| `BaselineAlignment` | enum | How text or an object lines up with other text. | Values: `Top`, `Center`, `Bottom`, `Baseline`, `TextTop`, `TextBottom`, `Subscript`, `Superscript` |
| `LineBreakCondition` | enum | Whether a line may break beside an inline object. | Values: `BreakDesired`, `BreakPossible`, `BreakRestrained`, `BreakAlways` |
| `TextMarkerStyle` | enum | The bullet or number of a list in a document. | Values: `None`, `Disc`, `Circle`, `Square`, `Box`, `Decimal`, `LowerLatin`, `UpperLatin`, `LowerRoman`, `UpperRoman` |
| `TextDecoration` | class | One line drawn with text. | `Location`, `Pen`, `PenOffset`, `PenOffsetUnit` (how the offset is measured), `PenThicknessUnit` (how the thickness is measured) |
| `TextDecorationCollection` | class | A list of text decorations. | `Add`, `Remove`, `TryRemove` |
| `TextDecorations` | class | Holds the ready-made decorations. | `Underline`, `Strikethrough`, `OverLine`, `Baseline` |
| `TextDecorationLocation` | enum | Where the line goes. | Values: `Underline`, `OverLine`, `Strikethrough`, `Baseline` |
| `TextDecorationUnit` | enum | How offset and thickness are measured. | Values: `FontRecommended`, `FontRenderingEmSize`, `Pixel` |

<details>
<summary>Font and text decoration members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FromOpenTypeWeight` | method | `FontWeight FromOpenTypeWeight(int weightValue)` | Makes a `FontWeight`. Throws `ArgumentOutOfRangeException` for a value outside 1 to 999. |
| `FromOpenTypeStretch` | method | `FontStretch FromOpenTypeStretch(int stretchValue)` | Makes a `FontStretch`. Throws `ArgumentOutOfRangeException` for a value outside 1 to 9. |
| `Location` | property | `TextDecorationLocation` | Where the line goes. The default is `Underline`. |
| `Pen` | property | `Pen` | The pen that draws the line. The default is `null`. |
| `PenOffset` | property | `double` | How far the line moves. The default is `0`. |
| `PenOffsetUnit` | property | `TextDecorationUnit` | The unit of `PenOffset`. The default is `FontRecommended`. |
| `PenThicknessUnit` | property | `TextDecorationUnit` | The unit of the line thickness. The default is `FontRecommended`. |
| `ConvertFromString` | method | `object ConvertFromString(string text)` | On `TextDecorationCollectionConverter`, reads decoration names. Throws `ArgumentException` for an unknown or repeated name. |

</details>

## Animation timing and collections

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Duration` | struct | How long an animation runs. | `TimeSpan`, `HasTimeSpan` (`false` for `Automatic` and `Forever`), `Automatic`, `Forever`, `Add`, `Subtract`, `Plus` (returns the same value), `Compare` |
| `FreezableCollection<T>` | class | A list of objects that can be frozen (made read-only) and animated. | `Add`, `Remove`, `Clone`, `CollectionChanged` |
| `Enumerator` | struct | Steps through a `FreezableCollection` or `TextDecorationCollection` in a `foreach` loop. | `Current`, `MoveNext` |

<details>
<summary><code>Duration</code>, <code>FreezableCollection&lt;T&gt;</code> and <code>Enumerator</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Duration` | constructor | `Duration(TimeSpan timeSpan)` | The `Duration` constructor throws `ArgumentException` for a negative time. |
| `TimeSpan` | property | `TimeSpan` | The length of a `Duration`. `TimeSpan` throws `InvalidOperationException` for `Automatic` and `Forever`. |
| `FreezableCollection` | constructor | `FreezableCollection<T>(IEnumerable<T> collection)` | The `FreezableCollection` constructor throws `ArgumentException` when the source holds `null`. |
| `Add`, `Clear`, `Remove`, `RemoveAt` | method | `void Add(T value)`, `void Clear()`, `bool Remove(T value)`, `void RemoveAt(int index)` | `Add`, `Clear`, `Remove` and `RemoveAt` throw `InvalidOperationException` when the collection is frozen or is raising a change event. |
| `Insert` | method | `void Insert(int index, T value)` | `Insert` throws `ArgumentException` for `null`, and `InvalidOperationException` when frozen or raising a change event. |
| `CopyTo` | method | `void CopyTo(T[] array, int index)` | `CopyTo` throws `ArgumentOutOfRangeException` for a negative index or too little room. Through `ICollection`, it throws `ArgumentException` for a wrong array shape or element type. |
| `Current` | property | `T` | The item of an `Enumerator`. `Current` throws `InvalidOperationException` when there is no current item. |
| `MoveNext`, `Reset` | method | `bool MoveNext()`, `void Reset()` | `MoveNext` and `Reset` throw `InvalidOperationException` when the collection changed. |

</details>

## Property metadata and localization

**Localization** is preparing an app for other languages. These attributes tell translation tools what a value is.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `UIPropertyMetadata` | class | Settings for a dependency property used by an element. | `IsAnimationProhibited` |
| `LocalizabilityAttribute` | class | Marks how a value should be translated. | `Category`, `Readability`, `Modifiability` |
| `LocalizationCategory` | enum | The kind of content. | See the values below. |
| `Readability` | enum | Whether translators can see the value. | Values: `Unreadable`, `Readable`, `Inherit` |
| `Modifiability` | enum | Whether translators can change the value. | Values: `Unmodifiable`, `Modifiable`, `Inherit` |

<details>
<summary><code>LocalizabilityAttribute</code> and dependency property members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `LocalizabilityAttribute` | constructor | `LocalizabilityAttribute(LocalizationCategory category)` | The `LocalizabilityAttribute` constructor throws `InvalidEnumArgumentException` for an undefined category. |
| `Readability` | property | `Readability` | `Readability` throws `InvalidEnumArgumentException` when set to an undefined value. |
| `Modifiability` | property | `Modifiability` | `Modifiability` throws `InvalidEnumArgumentException` when set to an undefined value. |
| `IsAnimationProhibited` | property | `bool` | Stops animation of the property. Setting `IsAnimationProhibited` throws `InvalidOperationException` after the metadata is sealed (in use). |
| `AddOwner` | method | `DependencyProperty AddOwner(Type ownerType, PropertyMetadata typeMetadata)` | Shares a `DependencyProperty` with another type. `AddOwner` throws `ArgumentException` for a taken name or bad metadata, and `InvalidOperationException` for metadata on a read-only property. |

</details>

<details>
<summary><code>LocalizationCategory</code> values</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `None` | value | `0` | No category. |
| `Text` | value | `1` | Long text to read. |
| `Title` | value | `2` | A title. |
| `Label` | value | `3` | A short label. |
| `Button` | value | `4` | Text on a button. |
| `CheckBox` | value | `5` | Text beside a check box. |
| `ComboBox` | value | `6` | Text in a combo box. |
| `ListBox` | value | `7` | Text in a list box. |
| `Menu` | value | `8` | Text in a menu. |
| `RadioButton` | value | `9` | Text beside a radio button. |
| `ToolTip` | value | `10` | Text in a tooltip. |
| `Hyperlink` | value | `11` | Text of a link. |
| `TextFlow` | value | `12` | Text in a flowing layout. |
| `XmlData` | value | `13` | XML data. |
| `Font` | value | `14` | A font name or setting. |
| `Inherit` | value | `15` | Takes the category of the parent. |
| `Ignore` | value | `16` | Translation tools skip this value only. |
| `NeverLocalize` | value | `17` | Must never be translated. |

</details>

See [Dependency properties](../fundamentals/dependency-properties.md) and [Localization](../fundamentals/localization.md).

## App-wide preferences

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CoreCompatibilityPreferences` | class | Changes a few old behaviors for the whole app. RPF does not read these from a configuration file. | `IsAltKeyRequiredInAccessKeyDefaultScope`, `EnableMultiMonitorDisplayClipping` Setting `IsAltKeyRequiredInAccessKeyDefaultScope` or `EnableMultiMonitorDisplayClipping` throws `InvalidOperationException` after RPF has read a preference. |

## Converters

These are [type converters](../fundamentals/xaml.md). You rarely call these yourself.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CultureInfoIetfLanguageTagConverter` | class | Reads a language tag such as `en-US`. | Standard converter methods. |
| `DurationConverter` | class | Reads a duration such as `0:0:2` or `Forever`. | Standard converter methods. |
| `FontStretchConverter` | class | Reads a font width name. | Standard converter methods. |
| `FontStyleConverter` | class | Reads a font style name. | Standard converter methods. |
| `FontWeightConverter` | class | Reads a font weight name or number. | Standard converter methods. |
| `KeySplineConverter` | class | Reads the curve of an animation key frame. | Standard converter methods. |
| `KeyTimeConverter` | class | Reads the time of an animation key frame. | Standard converter methods. |
| `StrokeCollectionConverter` | class | Reads ink strokes stored as text. | Standard converter methods. |
| `TextDecorationCollectionConverter` | class | Reads text such as `Underline`. | `ConvertFromString` |
