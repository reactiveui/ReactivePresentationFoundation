# Popup

[Docs](../README.md) > [Controls](README.md) > Popup

**In one line:** a `Popup` floats content above the window, such as a suggestion list or color picker.

## Open a popup from a check box

```xml
<StackPanel>
    <CheckBox x:Name="Options" Content="Options" />
    <Popup PlacementTarget="{Binding ElementName=Options}"
           Placement="Bottom"
           StaysOpen="False"
           IsOpen="{Binding IsChecked, ElementName=Options, Mode=TwoWay}">
        <Border Background="White" BorderBrush="Gray" BorderThickness="1" Padding="12">
            <CheckBox Content="Show line numbers" />
        </Border>
    </Popup>
</StackPanel>
```

`Mode=TwoWay` sends changes in both directions, so the check box clears when the popup closes.

![Three placements of a popup beside an Options check box. Bottom puts it below with left edges aligned, Right puts it to the side with top edges aligned, and Top puts it above.](../images/controls/popup-placement.jpg)

> [!TIP]
> For a short hint, use a [ToolTip](tool-tip.md). For right-click actions, use a [ContextMenu](context-menu.md). **Both open and close themselves**, so use `Popup` only when neither fits.

> [!NOTE]
> A popup holds one `Child`. It has **no look of its own**, so give the child a background.

## Choose where it appears

| `Placement` value | Where the popup goes |
| --- | --- |
| `Bottom`, `Top`, `Left`, `Right` | Beside the target. |
| `Center` | Over the middle of the target. |
| `Mouse`, `MousePoint` | At the pointer. |
| `Absolute` | At a position you give, measured on the screen. |
| `Relative` | At a position you give, measured from the target. |
| `Custom` | Wherever your callback says. |

`HorizontalOffset` and `VerticalOffset` move it from that place. If the popup would leave the screen, RPF tries another side.

> [!IMPORTANT]
> **Limit: `Mouse` placement needs the pointer position.** On a platform that does not report it, opening throws `NotSupportedException`.

> [!IMPORTANT]
> **Limit: nested popups.** A popup inside another popup is not kept within the parent popup's edges.

## Close it

- `StaysOpen="False"` closes the popup when the user clicks outside it.
- `StaysOpen="True"` (default) keeps it open until you set `IsOpen="False"`.

## Animate the popup

Set `PopupAnimation`, for example to `Fade`, and set `AllowsTransparency` to `true`.

> [!WARNING]
> **Watch out: no animation without transparency.** `PopupAnimation` stays `None` while `AllowsTransparency` is `false`. No error tells you.

## Most used members

| Member | What it does |
| --- | --- |
| `IsOpen` | Shows or hides the popup. |
| `Child` | The content. |
| `PlacementTarget` | The element to sit beside. |
| `Placement` | Which side. |
| `StaysOpen` | Whether outside clicks close it. |
| `AllowsTransparency` | Lets the popup have see-through areas. |
| `PopupAnimation` | How it appears, for example `Fade`. |
| `Opened`, `Closed` | Raised when it opens or closes. |

## Observe it reactively

This example writes whether the popup is open.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Primitives;

var subscription = suggestions.ObserveIsOpen()
    .Subscribe(static isOpen => Console.WriteLine(isOpen));
```

`ObserveOpened()` and `ObserveClosed()` report the events.

## Place it yourself

Set `Placement="Custom"` and give a callback. A placement is a point, measured from the target's top left corner. Return more than one so RPF can use another when the first does not fit.

```csharp
popup.CustomPopupPlacementCallback = static (popupSize, targetSize, offset) =>
[
    new CustomPopupPlacement(new Point(targetSize.Width - popupSize.Width, targetSize.Height), PopupPrimaryAxis.Horizontal),
    new CustomPopupPlacement(new Point(0, -popupSize.Height), PopupPrimaryAxis.Horizontal),
];
```

> [!IMPORTANT]
> **Limit: custom points are checked.** A point must be finite and name an axis. WPF does not check this.

## Go deeper

The reference rows for [`Popup`, `PlacementMode` and `CustomPopupPlacement`](../reference/system-windows-controls-primitives.md) list the types.

### How it works

A popup takes no room in layout. Its `Visibility` is always `Collapsed` and it measures as zero.

Setting `IsOpen` to `true` does this, in order:

1. Checks the child and finds the owner window. The owner is the window of `PlacementTarget`, else of the popup, else the main window.
2. Creates a borderless, topmost `Window` for the popup and puts `Child` in it.
3. Measures the child and works out the position.
4. Starts the animation and shows the window.
5. Takes mouse capture when `StaysOpen` is `false`.
6. Raises `Opened`.

Closing releases capture, hides the window, gives focus back and raises `Closed`. Both events are raised inside the property change. A `Fade` close raises `Closed` first and hides the window 150 ms later.

The popup is the logical parent of its child. Your `DataContext` flows into the popup window.

If `IsOpen` is `true` before an element in a tree has loaded, RPF holds it at `false`. It opens the popup after the `Loaded` event. Unloading the popup sets `IsOpen` to `false`.

While open, the popup moves again when you change a placement or size property, or the child's size changes. Moving the target or the window does not call for a new position by itself.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `Child` | `UIElement` | `null` | The content. |
| `IsOpen` | `bool` | `false` | Binds two ways by default. |
| `StaysOpen` | `bool` | `true` | `false` closes on outside input. |
| `Placement` | `PlacementMode` | `Bottom` | See the rules below. |
| `PlacementTarget` | `UIElement` | `null` | `null` means the parent element. |
| `PlacementRectangle` | `Rect` | `Rect.Empty` | Replaces the target's bounds. Its edges must be finite. |
| `HorizontalOffset`, `VerticalOffset` | `double` | `0` | Added after placement. Must be finite. |
| `CustomPopupPlacementCallback` | delegate | `null` | Used by `Custom`. |
| `AllowsTransparency` | `bool` | `false` | Per-pixel transparency. |
| `PopupAnimation` | `PopupAnimation` | `None` | `Fade`, `Slide` or `Scroll`. Only `Fade` also animates on close. |
| `HasDropShadow` | `bool` | read-only | `true` when `AllowsTransparency` is `true`. |
| `Width`, `Height`, `MinWidth`, `MaxWidth` and the height pair | `double` | automatic | Limit the size of the child. |

`Popup.CreateRootPopup(popup, child)` hosts `child` and binds the placement properties to the same names on the child.

#### Placement rules

RPF lines up a point on the target with a point on the popup. It tries these choices in order and keeps the first that fits the screen. If none fits, it keeps the one that shows the most.

| Mode | First choice | Other choices |
| --- | --- | --- |
| `Bottom`, `Mouse` | Below, left edges aligned | Above |
| `Top` | Above | Below |
| `Right`, `Left` | That side, top edges aligned | Bottom edges aligned, then the other side |
| `Relative`, `RelativePoint`, `AbsolutePoint`, `MousePoint` | Top left of the popup at the point | `Relative` has none. The rest try the other three corners. |
| `Center`, `Absolute` | One position | None |

After choosing, RPF slides the popup back inside the screen. `MenuDropAlignment` from the system makes popups align on the right instead.

A popup is at most the size of the screen and at most three quarters of its area. It is also limited to the room beside the target, so it does not cover it.

Menus and tool tips stay off the task bar. Other popups can use the whole monitor.

`PlacementMode.Mouse` uses the pointer rectangle from the moment of opening. It does not follow the pointer.

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `InvalidOperationException` | Opening with no shown owner window. |
| `InvalidOperationException` | The child is already in another tree, or is an ancestor of the popup. |
| `InvalidOperationException` | A custom candidate is not finite or has an unknown axis. |
| `InvalidOperationException` | The screen has no usable area. |
| `NotSupportedException` | `Mouse` or `MousePoint` with no known pointer position. |
| `PlatformNotSupportedException` | The backend cannot show popups. |
| `ArgumentException` | An invalid `Placement`, offset or `PlacementRectangle`. |

A failed change to `IsOpen` or `Child` is rolled back, so the property shows the old value.

`HorizontalOffset` and `VerticalOffset` are already part of the target position when your callback runs. Do not add the `offset` argument again.

### Extend or replace it

Override `OnOpened` and `OnClosed`. `Popup` has no control template and no template parts.

`Popup` creates no automation peer. UI Automation sees the content of its window.

### Differences from WPF

- On [Wayland](../platform/linux.md), the compositor places the popup. It can flip, slide or resize it.
- On Wayland, RPF uses only the first candidate, including the first custom one. It applies no screen size limit.
- On Wayland, `Absolute` and `AbsolutePoint` positions count from the owner window, not the screen.
- Only Windows has native mouse capture. On macOS and Linux, a press in another window of your app closes the popup. So does deactivating the owner.
- Only Windows reports the pointer position. Elsewhere, RPF uses the last pointer move over your app.

Escape closes a popup with `StaysOpen="False"` when the key press reaches the popup window.

### Source

- `src/RPF.PresentationFramework/Popup.cs`
- `src/RPF.PresentationFramework/Popup.Placement.cs` and `Popup.Screen.cs`
- `src/RPF.PresentationFramework/PopupPlacement.cs`

## See also

- [ToolTip](tool-tip.md)
- [Window](window.md)
