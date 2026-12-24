# Focus and keyboard navigation

[Docs](../README.md) > [Fundamentals](README.md) > Focus and keyboard navigation

**In one line:** focus is the one element that receives key presses.

Keyboard navigation is how the user moves focus with Tab and the arrow keys. A good app works with the keyboard alone.

## Move focus from code

Call `Focus` on an element.

> [!NOTE]
> **`Focus` can return `false`.** It does so when the element cannot take focus.

```csharp
NameBox.Focus();
```

Set focus after the window has loaded:

```csharp
Loaded += (_, _) => NameBox.Focus();
```

To move on to the next element in Tab order:

```csharp
NameBox.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
```

`Focusable` says whether an element can take focus. `IsTabStop` says whether Tab stops on it.

## Set the Tab order

Tab moves through elements in the order they appear. `TabIndex` changes it: lower numbers come first.

```xml
<StackPanel>
    <TextBox x:Name="FirstName" TabIndex="0" />
    <TextBox x:Name="LastName" TabIndex="1" />
    <Button Content="Help" IsTabStop="False" />
</StackPanel>
```

![A form with a First name box numbered 1 and a Last name box numbered 2 in Tab order. The Last name box has a dashed focus rectangle, and the Help button has no number because Tab does not stop on it.](../images/fundamentals/tab-order-and-focus.jpg)

## Control how Tab moves inside a group

`KeyboardNavigation.TabNavigation` sets what happens at the edges of a panel.

```xml
<StackPanel KeyboardNavigation.TabNavigation="Cycle">
    <Button Content="Yes" />
    <Button Content="No" />
</StackPanel>
```

| Value | Effect |
| --- | --- |
| `Continue` | Tab goes through the panel and out to the next element. |
| `Once` | The whole group is one Tab stop. It remembers the last element used. |
| `Cycle` | Tab wraps around inside the panel. |
| `Contained` | Tab stops at the last element. |
| `None` | Tab skips the panel. |

`DirectionalNavigation` sets the same choices for the arrow keys. `ControlTabNavigation` sets them for Ctrl+Tab.

## Add access keys

An access key is a letter that activates a control with Alt. Put an underscore before the letter in the text.

```xml
<StackPanel>
    <Button Content="_Save" />
    <Label x:Name="NameLabel" Content="_Name" />
    <TextBox x:Name="NameBox" />
</StackPanel>
```

A label has no action of its own. Set its `Target` so its access key moves focus to another element.

> [!IMPORTANT]
> **Limit: set `Label.Target` in C#.** The portable XAML compiler does not accept a plain name there yet.

```csharp
NameLabel.Target = NameBox;
```

Write two underscores to show one.

## Keep a second focus with focus scopes

Keyboard focus is the element that gets keys now. Logical focus is the element that a part of the window remembers as its own.

A focus scope is a group of elements that remembers its own logical focus. A menu and a toolbar are focus scopes. This is why using a menu does not forget which text box you were typing in.

Make a focus scope with an [attached property](attached-properties.md):

```xml
<StackPanel FocusManager.IsFocusScope="True" />
```

| Member | Use it to |
| --- | --- |
| `Keyboard.FocusedElement` | Find the element with keyboard focus. |
| `Keyboard.Focus(element)` | Give keyboard focus to an element. |
| `FocusManager.GetFocusedElement(scope)` | Find the logical focus of a scope. |
| `FocusManager.SetFocusedElement(scope, element)` | Set the logical focus of a scope. |
| `element.IsKeyboardFocusWithin` | Check whether focus is inside an element. |

## Watch focus reactively

This example shows a hint while the box has focus.

```csharp
using ReactiveUI.Primitives;

IDisposable subscription = NameBox.ObserveIsKeyboardFocused()
    .Subscribe(focused => Hint.Visibility = focused ? Visibility.Visible : Visibility.Collapsed);

subscription.Dispose();
```

Other choices are `ObserveGotKeyboardFocus` for the event and `ObserveIsKeyboardFocusWithin` for a whole group.

## Go deeper

### How focus moves

An element can take keyboard focus when all of these hold.

- `Focusable` is `true`.
- The element and every visual ancestor are enabled and visible.

[`Keyboard.Focus`](../reference/system-windows-input.md) then does the following.

1. A focus scope target is swapped for the element it remembers, when that element can still take focus.
2. `IsKeyboardFocused` changes on the old element and the new element.
3. The lost and got keyboard focus events are raised.
4. Routed commands are asked again.

`Focus()` returns `false` when focus did not end on the element. If the element could not take focus, its scope remembers it, when the scope has nothing remembered.

### How navigation works

`KeyboardNavigation` acts on an unhandled `KeyDown`, after your handlers. It handles Tab, Ctrl+Tab and the arrow keys. Set `e.Handled = true` to stop it.

A focus visual shows after keyboard input. `SystemParameters.KeyboardCues` can keep it on always.

### Every option

| Attached property | Default |
| --- | --- |
| `KeyboardNavigation.TabIndex` | `int.MaxValue` |
| `KeyboardNavigation.IsTabStop` | `true` |
| `KeyboardNavigation.TabNavigation`, `ControlTabNavigation`, `DirectionalNavigation` | `Continue` |
| `KeyboardNavigation.AcceptsReturn` | `false` |

The [`AccessKeyManager`](../reference/system-windows-input.md) class has `Register`, `Unregister`, `ProcessKey`, `IsKeyRegistered` and the `AccessKeyPressed` event.

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `ArgumentException` | `Keyboard.Focus` gets an object that is not a `UIElement`, `ContentElement` or `UIElement3D`. |
| `ArgumentException` | An access key is longer than one character. |
| `ArgumentNullException` | `MoveFocus` gets no `TraversalRequest`. |
| `InvalidOperationException` | A focus call comes from another thread. |

- `Keyboard.Focus(null)` removes keyboard focus.
- Access keys ignore case.
- Elements that share an access key take turns.

### Extend or replace it

- Set `FocusVisualStyle` to change the focus outline.
- Call `AccessKeyManager.Register` to give your own control an access key.
- Handle `AccessKeyPressed` to choose the target or scope of a key.
- Set the `KeyboardNavigation` attached properties to change movement. `FrameworkElement` seals `MoveFocus` and `PredictFocus`.

### Source

- `src/RPF.PresentationCore/Keyboard.cs`
- `src/RPF.PresentationCore/FocusManager.cs`
- `src/RPF.PresentationCore/Input/AccessKeyManager.cs`
- `src/RPF.PresentationFramework/Input/KeyboardNavigation.cs`
- `src/RPF.PresentationFramework/Input/KeyboardNavigation.Input.cs`

## See also

- [Input](input.md)
- [Commands](commands.md)
- [Accessibility](../platform/accessibility.md)
