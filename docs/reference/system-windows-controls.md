# System.Windows.Controls

[Docs](../README.md) > [API reference](README.md) > System.Windows.Controls

`System.Windows.Controls` holds the controls and layout panels you build windows from. Start with the [controls guide](../controls/README.md), which teaches them one by one.

The namespace is split over two reference pages:

- This page covers layout, content, text, media, dialogs, documents, menus, tool bars and validation.
- [Lists, data grid and virtualization](system-windows-controls-data-grid-and-lists.md) covers controls that show many items.

The base parts of buttons, sliders and popups are in [System.Windows.Controls.Primitives](system-windows-controls-primitives.md). Members that follow a naming pattern are explained once in [member conventions](member-conventions.md).

> [!NOTE]
> **Only some types work in XAML.** The portable XAML compiler decides which. If it rejects an element, create it in C#.

## How to read the member tables

Each table gives the type or signature, the default value and the exceptions of a member. Two rules apply to every element, so the rows do not repeat them:

- Setting a value that a property does not accept throws `ArgumentException`.
- Reading or setting a property from another thread than the element's UI thread throws `InvalidOperationException`.

## Base classes and templates

Most controls build on these types.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Control` | class | Is the base of controls that have a template, colors and fonts. | `Template`, `Background`, `Foreground`, `FontSize`, `Padding`, `IsTabStop`, `MouseDoubleClick` |
| `ControlTemplate` | class | Describes what a control looks like. See [templates](../fundamentals/templates.md). | `TargetType`, `Triggers`, `Factory` |
| `ContentControl` | class | Shows one piece of content, such as text or another element. See [ContentControl](../controls/content-control.md). | `Content`, `ContentTemplate`, `ContentStringFormat`, `HasContent`, `AddChild` and `AddText` (protected, XAML calls them to add content) |
| `HeaderedContentControl` | class | Shows content with a header. See [headered controls](../controls/headered-controls.md). | `Header`, `HeaderTemplate`, `HasHeader` |
| `ContentPresenter` | class | Marks where content appears inside a control template. | `Content`, `ContentSource`, `ContentTemplate`, `RecognizesAccessKey`, `ChooseTemplate` (protected, returns the template to use for the content) |
| `UserControl` | class | Is the base class for a view you build from other controls. See [UserControl](../controls/user-control.md). | `Content` |
| `Decorator` | class | Wraps one child element and draws or changes something around it. | `Child` |
| `AdornedElementPlaceholder` | class | Marks where the checked element sits inside an error template. See [validation](../data/validation.md). | `AdornedElement`, `Child` |
| `DataTemplateSelector` | class | Picks a data template for each data item. See [data templates](../data/data-templates.md). | `SelectTemplate` |
| `StyleSelector` | class | Picks a style for each data item. | `SelectStyle` |

Derive from a selector and override its method to choose by your own rule.

<details>
<summary><code>ControlTemplate</code>, <code>ContentControl</code> and <code>ContentPresenter</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ControlTemplate` | constructor | `(Type targetType)` | Creates a template for one control type. Throws `ArgumentException` when the type is not a `Control`. |
| `AddText` | method | `(string text)` | Protected, on `ContentControl`. Throws `InvalidOperationException` when the control already has content. |
| `ContentTemplate`, `ContentTemplateSelector`, `ContentStringFormat` | property | `DataTemplate`, `DataTemplateSelector`, `string` | On `ContentPresenter`, choose how the content looks. The default of each is `null`. |

</details>

<details>
<summary><code>Control</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Template` | property | `ControlTemplate?` | The control template that draws the control. Default: `null`, and each built-in control style sets one. |
| `Background` | property | `Brush?` | The brush behind the content. Default: `null`, which draws nothing. |
| `Foreground` | property | `Brush` | The text brush. Child elements inherit it. |
| `BorderBrush` | property | `Brush?` | The brush of the edge line. Default: `null`. |
| `BorderThickness` | property | `Thickness` | The width of the edge line on each side. Default: `0`. |
| `Padding` | property | `Thickness` | The space between the edge and the content. Default: `0`. |
| `FontFamily` | property | `FontFamily` | The typeface. Default: the system message font. Child elements inherit it. |
| `FontSize` | property | `double` | The text size. Default: the system message font size. |
| `FontStretch` | property | `FontStretch` | A narrower or wider form of the typeface. Default: normal. |
| `FontStyle` | property | `FontStyle` | Normal or italic text. Default: normal. |
| `FontWeight` | property | `FontWeight` | How bold the text is. Default: normal. |
| `HorizontalContentAlignment` | property | `HorizontalAlignment` | Where content sits from left to right. Default: `Left`. An undefined value throws `ArgumentException`. |
| `VerticalContentAlignment` | property | `VerticalAlignment` | Where content sits from top to bottom. Default: `Top`. An undefined value throws `ArgumentException`. |
| `IsTabStop` | property | `bool` | Whether the Tab key can move focus to the control. Default: `true`. |
| `TabIndex` | property | `int` | The order in which Tab visits controls. Lower numbers come first. Default: `int.MaxValue`. |
| `MouseDoubleClick` | event | `MouseButtonEventHandler` | The user double-clicked the control. |
| `PreviewMouseDoubleClick` | event | `MouseButtonEventHandler` | The tunneling form of `MouseDoubleClick`. |
| `HandlesScrolling` | property | `bool`, read-only | Protected. `true` means the control handles scroll keys itself. Default: `false`. |
| `TemplateRoot` | property | `FrameworkElement?`, read-only | Protected. The top element the template created. `null` before the template is applied. |

</details>

## Layout panels and sizing

A panel positions other controls. See [layout](../fundamentals/layout.md) to choose one.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Panel` | abstract class | Is the base of all panels. | `Children`, `Background`, `SetZIndex`, `IsItemsHost` |
| `UIElementCollection` | class | Holds the children of a panel. | `Add`, `Insert`, `Remove`, `RemoveAt`, `Clear`, `Count`, `Capacity` (room reserved for children), `SetLogicalParent` and `ClearLogicalParent` (protected, set or remove the logical parent of a child) |
| `Grid` | class | Places children in rows and columns. See [Grid](../controls/grid.md). | `RowDefinitions`, `ColumnDefinitions`, `SetRow`, `SetColumn`, `SetRowSpan`, `SetColumnSpan`, and the identifiers `RowProperty`, `ColumnProperty`, `RowSpanProperty`, `ColumnSpanProperty`, `IsSharedSizeScopeProperty` |
| `DefinitionBase` | abstract class | Is the base of a grid row or column definition. | `SharedSizeGroup` |
| `RowDefinition` | class | Sets the size of one grid row. | `Height`, `MinHeight`, `MaxHeight`, `ActualHeight` |
| `ColumnDefinition` | class | Sets the size of one grid column. | `Width`, `MinWidth`, `MaxWidth`, `ActualWidth` |
| `RowDefinitionCollection` | class | Holds the rows of a grid. | `Add`, `Insert`, `RemoveAt`, `RemoveRange`, `Count`, indexer by position |
| `ColumnDefinitionCollection` | class | Holds the columns of a grid. | `Add`, `Insert`, `RemoveAt`, `RemoveRange`, `Count`, indexer by position |
| `GridSplitter` | class | Lets the user drag to resize grid rows or columns. See [GridSplitter](../controls/grid-splitter.md). | `ResizeDirection`, `ResizeBehavior`, `ShowsPreview`, `DragIncrement` |
| `GridResizeDirection` | enum | Says whether a splitter resizes rows or columns. | Values: `Auto`, `Columns`, `Rows` |
| `GridResizeBehavior` | enum | Says which rows or columns a splitter changes. | Values: `BasedOnAlignment`, `CurrentAndNext`, `PreviousAndCurrent`, `PreviousAndNext` |
| `StackPanel` | class | Stacks children in one column or row. See [StackPanel](../controls/stack-panel.md). | `Orientation` |
| `Orientation` | enum | Says which way a control runs. | Values: `Horizontal`, `Vertical` |
| `WrapPanel` | class | Places children in a row and starts a new line when full. See [WrapPanel](../controls/wrap-panel.md). | `Orientation`, `ItemWidth`, `ItemHeight` |
| `DockPanel` | class | Attaches children to the edges. See [DockPanel](../controls/dock-panel.md). | `SetDock`, `LastChildFill`, `DockProperty` (identifier of the attached `Dock` property) |
| `Dock` | enum | Names the edge a `DockPanel` child attaches to. | Values: `Left`, `Top`, `Right`, `Bottom` |
| `Canvas` | class | Places children at positions you choose. See [Canvas](../controls/canvas.md). | `SetLeft`, `SetTop`, `SetRight`, `SetBottom`, `RightProperty`, `BottomProperty` (identifiers, like `LeftProperty` and `TopProperty`) |
| `Border` | class | Draws a background and an edge line around one element. See [Border](../controls/border.md). | `BorderBrush`, `BorderThickness`, `CornerRadius`, `Padding` |
| `Viewbox` | class | Scales its child to fill the space. See [Viewbox](../controls/viewbox.md). | `Stretch`, `StretchDirection` |
| `StretchDirection` | enum | Limits whether content may grow, shrink or both. | Values: `UpOnly`, `DownOnly`, `Both` |

The panels that create only visible items are in [the lists page](system-windows-controls-data-grid-and-lists.md#virtualization).

<details>
<summary><code>Panel</code> members</summary>

`GetZIndex` and `SetZIndex` throw `ArgumentNullException` for a `null` element.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Children` | property | `UIElementCollection`, read-only | The elements the panel positions. |
| `Background` | property | `Brush?` | The brush that fills the panel. Default: `null`, so the panel does not receive clicks on empty space. |
| `IsItemsHost` | property | `bool` | Whether the panel holds the items of an items control. Default: `false`. |
| `GetZIndex`, `SetZIndex` | method | `GetZIndex`: `(UIElement element)` returns `int`<br>`SetZIndex`: `(UIElement element, int value)` | Read or set the drawing order of a child. Higher numbers draw later. Default: `0`. |
| `ZIndexProperty` | field | `DependencyProperty` | Identifier of the attached z-index property. |
| `InternalChildren` | property | `UIElementCollection`, read-only | Protected. The child list, including generated item containers. Throws `InvalidOperationException` if `IsItemsHost` is `true` and no items control owns the panel. |
| `HasLogicalOrientation` | property | `bool`, read-only | Protected. Whether the panel lays out in one direction. |
| `LogicalOrientation` | property | `Orientation`, read-only | Protected. The one direction the panel lays out in. |
| `HasLogicalOrientationPublic`, `LogicalOrientationPublic` | property | `HasLogicalOrientationPublic`: `bool`, read-only<br>`LogicalOrientationPublic`: `Orientation`, read-only | Public copies of the two properties above. |
| `CreateUIElementCollection` | method | `(FrameworkElement logicalParent)` returns `UIElementCollection` | Protected. Creates the child list. Override it to use your own collection. |

</details>

<details>
<summary><code>UIElementCollection</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Add`, `Insert`, `Remove`, `RemoveAt`, `RemoveRange`, `Clear` | method | As on `IList`, with `UIElement` items | Change the children. Each throws `InvalidOperationException` when the panel holds the items of an items control. |
| `Insert` | method | `(int index, object value)` through `IList` | Throws `ArgumentException` for `null` or a value that is not a `UIElement`. |
| `Capacity` | property | `int` | Room reserved for children. Setting it throws `InvalidOperationException` when the panel holds the items of an items control. |

</details>

<details>
<summary><code>Grid</code>, row and column members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RowDefinitions`, `ColumnDefinitions` | property | `RowDefinitionCollection`, `ColumnDefinitionCollection` | The rows and columns. Setting a collection that another grid owns throws `ArgumentException`. |
| `SharedSizeGroup` | property | `string` | Makes rows or columns with the same name share a size. The default is `null`. |
| `MinWidth`, `MaxWidth` | property | `double` | The limits of a column width. The default is `0` for `MinWidth` and infinity for `MaxWidth`. |
| `MinHeight`, `MaxHeight` | property | `double` | The limits of a row height. The default is `0` for `MinHeight` and infinity for `MaxHeight`. |
| `RowDefinition.Height` | property | `GridLength` | The height of a row. The default for `Height` is `1*`, one star share. |
| `ColumnDefinition.Width` | property | `GridLength` | The width of a column. The default for `Width` is `1*`, one star share. |

</details>

<details>
<summary><code>GridSplitter</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ResizeDirection` | property | `GridResizeDirection` | Whether it resizes rows or columns. The default is `Auto`. |
| `ResizeBehavior` | property | `GridResizeBehavior` | Which rows or columns it changes. The default is `BasedOnAlignment`. |
| `ShowsPreview` | property | `bool` | Waits until you let go before resizing. The default is `false`. |
| `DragIncrement` | property | `double` | The size of each drag step. The default is `1`. |
| `KeyboardIncrement` | property | `double` | The distance one arrow key press moves the splitter. The default is `10`. |

</details>

<details>
<summary><code>WrapPanel</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ItemWidth`, `ItemHeight` | property | `double` | Give every child the same size. The default is `NaN`, so each child uses its own size. |

</details>

<details>
<summary><code>StackPanel</code> members</summary>

`SetHorizontalOffset`, `SetVerticalOffset` and `MakeVisible` throw `ArgumentOutOfRangeException` when the offset or rectangle is `NaN`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Orientation` | property | `Orientation` | Stacks children down or across. Default: `Vertical`. |
| `ScrollOwner` | property | `ScrollViewer` | The scroll viewer that the panel reports to. |
| `CanHorizontallyScroll`, `CanVerticallyScroll` | property | `bool` | Which directions the viewer may scroll the panel. |
| `ExtentWidth`, `ExtentHeight` | property | `double`, read-only | The full size of the content. |
| `ViewportWidth`, `ViewportHeight` | property | `double`, read-only | The size of the visible area. |
| `HorizontalOffset`, `VerticalOffset` | property | `double`, read-only | How far the content has scrolled. |
| `SetHorizontalOffset`, `SetVerticalOffset` | method | `(double offset)` | Scroll to a position. |
| `LineUp`, `LineDown`, `LineLeft`, `LineRight` | method | `()` | Scroll one small step. |
| `PageUp`, `PageDown`, `PageLeft`, `PageRight` | method | `()` | Scroll one visible area. Throws `ArgumentOutOfRangeException` after the panel was measured with a `NaN` size. |
| `MouseWheelUp`, `MouseWheelDown`, `MouseWheelLeft`, `MouseWheelRight` | method | `()` | Scroll as far as one mouse wheel notch. |
| `MakeVisible` | method | `(Visual visual, Rect rectangle)` returns `Rect` | Scrolls until a child is in view, and returns the visible rectangle. Throws `ArgumentOutOfRangeException` for a `NaN` position. |

</details>

## Scrolling

See [ScrollViewer](../controls/scroll-viewer.md) for how to use these.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ScrollViewer` | class | Lets the user scroll content that does not fit. | `ScrollToTop`, `ScrollToEnd`, `HorizontalScrollBarVisibility`, `VerticalOffset`, `ScrollChanged` |
| `ScrollBarVisibility` | enum | Says when a scroll bar shows. | Values: `Disabled`, `Auto`, `Hidden`, `Visible` |
| `PanningMode` | enum | Says which way a finger drag scrolls on a touch screen. | Values: `None`, `HorizontalOnly`, `VerticalOnly`, `Both`, `HorizontalFirst`, `VerticalFirst` |
| `ScrollContentPresenter` | class | Shows and scrolls the content inside a scroll viewer template. | `CanContentScroll`, `AdornerLayer`, `ScrollOwner`, `MakeVisible` |
| `ScrollChangedEventArgs` | class | Tells a `ScrollChanged` handler what moved or changed size. | `VerticalOffset`, `VerticalChange`, `ExtentHeight`, `ViewportHeight`, and across: `HorizontalChange`, `ExtentWidthChange`, `ViewportWidthChange`, `ViewportHeightChange` |
| `ScrollChangedEventHandler` | delegate | Handles `ScrollChanged`. | Takes `object` and `ScrollChangedEventArgs` |

> [!NOTE]
> **`PanningMode` is `None` by default.** Set it to let a finger drag scroll the content.

<details>
<summary><code>ScrollViewer</code> members</summary>

The `Get` and `Set` methods of the attached properties throw `ArgumentNullException` for a `null` element.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `HorizontalScrollBarVisibility` | property | `ScrollBarVisibility` | When the horizontal bar shows. Default: `Disabled`. |
| `VerticalScrollBarVisibility` | property | `ScrollBarVisibility` | When the vertical bar shows. Default: `Visible`. |
| `ComputedHorizontalScrollBarVisibility`, `ComputedVerticalScrollBarVisibility` | property | `Visibility`, read-only | Whether each bar is showing now. Default: `Visible`. |
| `CanContentScroll` | property | `bool` | Lets the content scroll itself, for example by whole items. Default: `false`. |
| `IsDeferredScrollingEnabled` | property | `bool` | Keeps the content still until the user releases the scroll bar handle. Default: `false`. |
| `PanningMode` | property | `PanningMode` | Which way a finger drag scrolls. Default: `None`. |
| `PanningDeceleration` | property | `double` | How quickly a flick slows down. Default: `0.001`. A negative or non-finite value throws `ArgumentException`. |
| `PanningRatio` | property | `double` | How far content moves for each unit the finger moves. Default: `1`. A negative or non-finite value throws `ArgumentException`. |
| `HorizontalOffset`, `VerticalOffset` | property | `double`, read-only | The current scroll position. |
| `ContentHorizontalOffset`, `ContentVerticalOffset` | property | `double`, read-only | The position the content is drawn at. It can lag during deferred scrolling. |
| `ExtentWidth`, `ExtentHeight` | property | `double`, read-only | The full size of the content. |
| `ViewportWidth`, `ViewportHeight` | property | `double`, read-only | The size of the visible area. |
| `ScrollableWidth`, `ScrollableHeight` | property | `double`, read-only | The farthest you can scroll in each direction. |
| `ScrollToHorizontalOffset`, `ScrollToVerticalOffset` | method | `(double offset)` | Scroll to a position. |
| `ScrollToTop`, `ScrollToBottom`, `ScrollToHome`, `ScrollToEnd` | method | `()` | Jump to the top, bottom, start or end. |
| `ScrollToLeftEnd`, `ScrollToRightEnd` | method | `()` | Jump to the left or right edge. |
| `LineUp`, `LineDown`, `LineLeft`, `LineRight` | method | `()` | Scroll one small step. |
| `PageUp`, `PageDown`, `PageLeft`, `PageRight` | method | `()` | Scroll one visible area. |
| `InvalidateScrollInfo` | method | `()` | Makes the viewer read the sizes and position again. |
| `ScrollInfo` | property | `IScrollInfo?` | Protected. The object that does the scrolling for the viewer. |
| `ScrollChanged` | event | `ScrollChangedEventHandler` | The position or a size changed. |
| `GetCanContentScroll`, `SetCanContentScroll`, `GetIsDeferredScrollingEnabled`, `SetIsDeferredScrollingEnabled` | method | `GetCanContentScroll`, `GetIsDeferredScrollingEnabled`: `(DependencyObject element)` returns `bool`<br>`SetCanContentScroll`: `(DependencyObject element, bool canContentScroll)`<br>`SetIsDeferredScrollingEnabled`: `(DependencyObject element, bool value)` | Read or set those two options on another element. |
| `GetPanningMode`, `SetPanningMode`, `GetPanningRatio`, `SetPanningRatio`, `GetPanningDeceleration`, `SetPanningDeceleration` | method | `GetPanningMode`: `(DependencyObject element)` returns `PanningMode`<br>`SetPanningMode`: `(DependencyObject element, PanningMode panningMode)`<br>`GetPanningRatio`, `GetPanningDeceleration`: `(DependencyObject element)` returns `double`<br>`SetPanningRatio`, `SetPanningDeceleration`: `(DependencyObject element, double value)` | Read or set the touch options on another element. |
| `GetHorizontalScrollBarVisibility`, `SetHorizontalScrollBarVisibility`, `GetVerticalScrollBarVisibility`, `SetVerticalScrollBarVisibility` | method | `GetHorizontalScrollBarVisibility`, `GetVerticalScrollBarVisibility`: `(DependencyObject element)` returns `ScrollBarVisibility`<br>`SetHorizontalScrollBarVisibility`: `(DependencyObject element, ScrollBarVisibility horizontalScrollBarVisibility)`<br>`SetVerticalScrollBarVisibility`: `(DependencyObject element, ScrollBarVisibility verticalScrollBarVisibility)` | Read or set scroll bar visibility on another element, such as a list box. |

</details>

<details>
<summary><code>ScrollContentPresenter</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CanContentScroll` | property | `bool` | Lets the content scroll itself. Default: `false`. |
| `AdornerLayer` | property | `AdornerLayer`, read-only | The layer that draws adorners over the scrolled content. |
| `ScrollOwner` | property | `ScrollViewer` | The scroll viewer that the presenter reports to. |
| `CanHorizontallyScroll`, `CanVerticallyScroll` | property | `bool` | Which directions may scroll. |
| `ExtentWidth`, `ExtentHeight` | property | `double`, read-only | The full size of the content. |
| `ViewportWidth`, `ViewportHeight` | property | `double`, read-only | The size of the visible area. |
| `HorizontalOffset`, `VerticalOffset` | property | `double`, read-only | The current scroll position. |
| `SetHorizontalOffset`, `SetVerticalOffset` | method | `(double offset)` | Scroll to a position. `NaN` throws `ArgumentOutOfRangeException`. |
| `LineUp`, `LineDown`, `LineLeft`, `LineRight` | method | `()` | Scroll one small step. |
| `PageUp`, `PageDown`, `PageLeft`, `PageRight` | method | `()` | Scroll one visible area. Throws `ArgumentOutOfRangeException` after the presenter was measured with a `NaN` size. |
| `MouseWheelUp`, `MouseWheelDown`, `MouseWheelLeft`, `MouseWheelRight` | method | `()` | Scroll as far as one mouse wheel notch. |
| `MakeVisible` | method | `(Visual visual, Rect rectangle)` returns `Rect` | Scrolls until a child is in view, and returns the visible rectangle. |

</details>

## Buttons, labels and simple containers

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Button` | class | Runs an action when pressed. See [Button](../controls/button.md). | `Click`, `Command`, `IsDefault`, `IsCancel`, `IsDefaulted` (read-only, `true` while Enter would press this button) |
| `CheckBox` | class | Holds a choice that is on or off. See [CheckBox](../controls/check-box.md). | `IsChecked`, `Checked`, `Unchecked` |
| `RadioButton` | class | Holds one choice from a group. See [RadioButton](../controls/radio-button.md). | `GroupName`, `IsChecked` |
| `ClickMode` | enum | Says which action makes a button click. | Values: `Release`, `Press`, `Hover` |
| `Label` | class | Shows a caption that can move focus to another control. See [Label](../controls/label.md). | `Content`, `Target` |
| `GroupBox` | class | Draws a titled box around related controls. See [GroupBox](../controls/group-box.md). | `Header`, `Content` |
| `Expander` | class | Opens and closes content under a header. See [Expander](../controls/expander.md). | `IsExpanded`, `ExpandDirection`, `Expanded`, `Collapsed` |
| `ExpandDirection` | enum | Says which way an expander opens. | Values: `Down`, `Up`, `Left`, `Right` |
| `Separator` | class | Draws a dividing line. See [Separator](../controls/separator.md). | None of its own |

<details>
<summary><code>Button</code> and <code>Label</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Button.IsDefault` | property | `bool` | Lets Enter press the button. The default for `IsDefault` is `false`. |
| `Button.IsCancel` | property | `bool` | Lets Escape press the button. The default for `IsCancel` is `false`. |
| `Label.Target` | property | `UIElement` | The control that gets focus from the label's access key. The default for `Target` is `null`. |

</details>

## Numbers and progress

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Slider` | class | Lets the user pick a number by dragging a handle. See [Slider](../controls/slider.md). | `Value`, `Minimum`, `Maximum`, `TickFrequency`, `IsSnapToTickEnabled`, `ValueChanged` |
| `ProgressBar` | class | Shows how much of a task is done. See [ProgressBar](../controls/progress-bar.md). | `Value`, `Maximum`, `IsIndeterminate`, `Orientation` |

<details>
<summary><code>RadioButton</code> and <code>ProgressBar</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GroupName` | property | `string` | Joins radio buttons into one group. The default is empty. |
| `IsIndeterminate` | property | `bool` | Shows movement when the amount done is unknown. The default is `false`. |

</details>

<details>
<summary><code>Slider</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Orientation` | property | `Orientation` | Lays the slider across or down. Default: `Horizontal`. |
| `IsDirectionReversed` | property | `bool` | Puts the largest value at the other end. Default: `false`. |
| `IsMoveToPointEnabled` | property | `bool` | Moves the handle straight to the clicked point. Default: `false`. |
| `Delay` | property | `int` | Milliseconds before a held track repeats. Default: the system keyboard delay. A negative value throws `ArgumentException`. |
| `Interval` | property | `int` | Milliseconds between repeats. Default: the system keyboard speed. Zero or less throws `ArgumentException`. |
| `TickFrequency` | property | `double` | The step between tick marks. Default: `1`. It must be finite and above zero, or `ArgumentException` is thrown. |
| `Ticks` | property | `DoubleCollection` | The exact values that get a tick mark. Default: empty. |
| `TickPlacement` | property | `TickPlacement` | Where tick marks show. Default: `None`. |
| `IsSnapToTickEnabled` | property | `bool` | Moves the handle only to tick values. Default: `false`. |
| `IsSelectionRangeEnabled` | property | `bool` | Shows a highlighted range on the track. Default: `false`. |
| `SelectionStart`, `SelectionEnd` | property | `double` | The two ends of that range. Default: `0`. A non-finite value throws `ArgumentException`. |
| `AutoToolTipPlacement` | property | `AutoToolTipPlacement` | Where a value hint shows while dragging. Default: `None`. |
| `AutoToolTipPrecision` | property | `int` | Decimal places in that hint. Default: `0`. A negative value throws `ArgumentException`. |
| `IncreaseLarge`, `DecreaseLarge` | property | `RoutedCommand`, read-only | Commands that move the value by `LargeChange`. |
| `IncreaseSmall`, `DecreaseSmall` | property | `RoutedCommand`, read-only | Commands that move the value by `SmallChange`. |
| `MaximizeValue`, `MinimizeValue` | property | `RoutedCommand`, read-only | Commands that jump to the largest or smallest value. |

</details>

## Text and spelling

`TextBlock` shows text. `TextBox`, `PasswordBox` and `RichTextBox` let the user type. The shared editing members are on [`TextBoxBase`](system-windows-controls-primitives.md#text-input).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextBlock` | class | Shows text that the user reads. See [TextBlock](../controls/text-block.md). | `Text`, `Inlines`, `TextWrapping`, `TextTrimming`, `TextAlignment`, `LineStackingStrategy` (how line height is chosen), `BaselineOffset` (distance from the top to the line the letters sit on) |
| `AccessText` | class | Shows text where an underscore marks a keyboard shortcut letter. See [AccessText](../controls/access-text.md). | `Text`, `AccessKey` |
| `TextBox` | class | Edits plain text. See [TextBox](../controls/text-box.md). | `Text`, `SelectedText`, `CaretIndex`, `MaxLength`, `TextChanged` |
| `CharacterCasing` | enum | Changes the case of typed letters in a text box. | Values: `Normal`, `Lower`, `Upper` |
| `PasswordBox` | class | Edits secret text and hides it. See [PasswordBox](../controls/password-box.md). | `Password`, `SecurePassword`, `PasswordChar`, `PasswordChanged` |
| `RichTextBox` | class | Edits text with formatting. See [RichTextBox](../controls/rich-text-box.md). | `Document`, `Selection`, `CaretPosition`, `GetCharacterRect` (the rectangle of a character position), `HitTestPosition` (the position nearest a point) |
| `SpellCheck` | class | Turns spelling checks on for a text control. See [spell check](../documents/spell-check.md). | `IsEnabled`, `SpellingReform`, `CustomDictionaries`, `GetCustomDictionaries` (the list, as an attached property) |
| `SpellingReform` | enum | Picks which spelling rules the checker follows. | Values: `PreAndPostreform`, `Prereform`, `Postreform` |
| `SpellingError` | class | Describes one misspelled word. | `Suggestions`, `Correct`, `IgnoreAll` |
| `TextChangedEventArgs` | class | Tells a `TextChanged` handler how the text changed. | `Changes`, `UndoAction` |
| `TextChangedEventHandler` | delegate | Handles `TextChanged`. | Takes `object` and `TextChangedEventArgs` |
| `TextChange` | class | Describes one edit: where it happened and how much changed. | `Offset`, `AddedLength`, `RemovedLength` |
| `UndoAction` | enum | Says how a text change relates to the undo history. | Values: `None`, `Merge`, `Undo`, `Redo`, `Clear`, `Create` |

> [!IMPORTANT]
> **Limit: custom dictionary locations.** `SpellCheck.CustomDictionaries` accepts local, relative, network share and pack addresses only. Other addresses throw `NotSupportedException`.

<details>
<summary><code>AccessText</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Text` | property | `string` | The text, with `_` before the shortcut letter. Default: empty. |
| `AccessKey` | property | `char`, read-only | The shortcut letter found in the text. |
| `Background`, `Foreground` | property | `Brush` | The brushes behind the text and for the text. |
| `FontFamily`, `FontSize`, `FontStretch`, `FontStyle`, `FontWeight` | property | `FontFamily`: `FontFamily`<br>`FontSize`: `double`<br>`FontStretch`: `FontStretch`<br>`FontStyle`: `FontStyle`<br>`FontWeight`: `FontWeight` | Typeface, size, width, slant and boldness. |
| `LineHeight` | property | `double` | The height of each line. Default: `NaN`, which uses the font height. |
| `LineStackingStrategy` | property | `LineStackingStrategy` | Whether a line can grow past `LineHeight` to fit tall content. |
| `BaselineOffset` | property | `double` | The distance from the top to the line the letters sit on. The default is `NaN`, which means not set. `TextBlock` has it too. |
| `TextAlignment` | property | `TextAlignment` | Aligns lines left, right, center or justified. Default: `Left`. |
| `TextWrapping` | property | `TextWrapping` | Whether long lines break. Default: `NoWrap`. |
| `TextTrimming` | property | `TextTrimming` | How to cut text that does not fit. Default: `None`. |
| `TextDecorations` | property | `TextDecorationCollection` | Lines such as underline or strikethrough. |
| `TextEffects` | property | `TextEffectCollection` | Extra drawing effects on ranges of letters. |

</details>

<details>
<summary><code>TextBlock</code> and <code>SpellCheck</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TextBlock.HostedElementsCore` | property | `IEnumerator<IInputElement>`, read-only | Protected. Lists the content elements. `HostedElementsCore` throws `InvalidOperationException` while the text is changing. |
| `SpellCheck.IsEnabled` | attached property | `bool` | Turns spelling checks on for a text control. The default for `IsEnabled` is `false`. |

</details>

<details>
<summary><code>TextBox</code> members</summary>

The members that every text editor shares are under [`TextBoxBase`](system-windows-controls-primitives.md#text-input).

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Text` | property | `string` | All the text. Default: empty. Binds two ways, and updates the source when focus leaves. |
| `SelectedText` | property | `string` | The selected text. Setting `null` throws `ArgumentNullException`. Reading it can throw `ArgumentOutOfRangeException` inside a `Text` callback added with `DependencyPropertyDescriptor.AddValueChanged`. This happens when the new text ends before the old selection does. |
| `SelectionStart`, `SelectionLength` | property | `int` | Where the selection starts and how long it is. A negative value throws `ArgumentOutOfRangeException`. |
| `CaretIndex` | property | `int` | The character position of the text cursor. A negative value throws `ArgumentOutOfRangeException`. |
| `Select` | method | `(int start, int length)` | Selects a range. A negative start or length throws `ArgumentOutOfRangeException`. |
| `Clear` | method | `()` | Removes all the text. |
| `CharacterCasing` | property | `CharacterCasing` | Changes typed letters to upper or lower case. Default: `Normal`. |
| `MaxLength` | property | `int` | The most characters the user can type. Default: `0`, which means no limit. A negative value throws `ArgumentOutOfRangeException`. |
| `MinLines`, `MaxLines` | property | `int` | The fewest and most lines shown. Defaults: `1` and `int.MaxValue`. A value below `1` throws `ArgumentException`. |
| `LineCount` | property | `int`, read-only | How many lines the text has on screen. |
| `TextWrapping` | property | `TextWrapping` | Whether long lines break. Default: `NoWrap`. |
| `TextAlignment` | property | `TextAlignment` | Aligns text left, right, center or justified. Default: `Left`. |
| `TextDecorations` | property | `TextDecorationCollection` | Lines such as underline or strikethrough. |
| `Typography` | property | `Typography`, read-only | Turns OpenType font features on or off. |
| `GetLineText`, `GetLineLength` | method | `GetLineText`: `(int lineIndex)` returns `string`<br>`GetLineLength`: `(int lineIndex)` returns `int` | The text or length of one line. A line index outside `0` to `LineCount - 1` throws `ArgumentOutOfRangeException`. |
| `GetCharacterIndexFromLineIndex` | method | `(int lineIndex)` returns `int` | The first character position of a line. A bad line index throws `ArgumentOutOfRangeException`. |
| `GetLineIndexFromCharacterIndex` | method | `(int charIndex)` returns `int` | The line that holds a position. A position outside `0` to the text length throws `ArgumentOutOfRangeException`. |
| `GetFirstVisibleLineIndex`, `GetLastVisibleLineIndex` | method | `()` returns `int` | The first and last lines in view. |
| `ScrollToLine` | method | `(int lineIndex)` | Scrolls a line into view. A bad line index throws `ArgumentOutOfRangeException`. |
| `GetCharacterIndexFromPoint` | method | `(Point point, bool snapToText)` returns `int` | The character position at a point. |
| `GetRectFromCharacterIndex` | method | `(int charIndex)` returns `Rect`<br>`(int charIndex, bool trailingEdge)` returns `Rect` | The rectangle of a character. A bad position throws `ArgumentOutOfRangeException`. |
| `GetSpellingError` | method | `(int charIndex)` returns `SpellingError?` | The spelling error at a position, or `null`. A bad position throws `ArgumentOutOfRangeException`. |
| `GetSpellingErrorStart`, `GetSpellingErrorLength` | method | `(int charIndex)` returns `int` | Where the misspelled word starts and how long it is. A bad position throws `ArgumentOutOfRangeException`. |
| `GetNextSpellingErrorCharacterIndex` | method | `(int charIndex, LogicalDirection direction)` returns `int` | Finds the next misspelled word before or after a position. A bad position throws `ArgumentOutOfRangeException`. |

</details>

<details>
<summary><code>RichTextBox</code> and <code>TextChangedEventArgs</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetCharacterRect` | method | `(int offset)` returns `Rect` | The rectangle of a position. Throws `ArgumentOutOfRangeException` when `offset` is outside the text, and `InvalidOperationException` if the document keeps changing during layout. |
| `HitTestPosition` | method | `(Point point)` returns `int` | The position nearest a point. Throws `InvalidOperationException` if the document keeps changing during text layout. |
| `GetPositionFromPoint` | method | `(Point point, bool snapToText)` returns `TextPointer?` | Finds the text position under a point. Throws `InvalidOperationException` when the document keeps changing during layout. |
| `GetSpellingErrorRange` | method | `(TextPointer position)` returns `TextRange?` | Gets the misspelled word at a position. Throws `ArgumentException` when the position is in another document. |
| `GetNextSpellingErrorPosition` | method | `(TextPointer position, LogicalDirection direction)` returns `TextPointer?` | Finds the next misspelled word. Throws `ArgumentException` when the position is in another document. |
| `TextChangedEventArgs` | constructor | `(RoutedEvent id, UndoAction action)`<br>`(RoutedEvent id, UndoAction action, ICollection<TextChange> changes)` | Throws `InvalidEnumArgumentException` when `action` is not a defined value. |

</details>

<details>
<summary><code>PasswordBox</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Password` | property | `string` | The typed text as a `string`. |
| `SecurePassword` | property | `SecureString`, read-only | A copy of the text as a `SecureString`. |
| `PasswordChar` | property | `char` | The symbol shown for each character. Default: `●`. |
| `MaxLength` | property | `int` | The most characters allowed. Default: `0`, which means no limit. A negative value throws `ArgumentException`. |
| `CaretBrush` | property | `Brush?` | The color of the text cursor. Default: `null`, which uses `Foreground`. |
| `SelectionBrush` | property | `Brush?` | The color behind selected characters. Default: `#FF4682E6`. |
| `SelectionTextBrush` | property | `Brush?` | The color of selected symbols. Default: white. |
| `SelectionOpacity` | property | `double` | How see-through the selection color is. Default: `0.4`. A value outside `0` to `1` throws `ArgumentException`. |
| `IsSelectionActive` | property | `bool`, read-only | Whether the box has the selection the user is working with. |
| `IsInactiveSelectionHighlightEnabled` | property | `bool` | Keeps the selection highlighted when the box is not active. Default: `false`. |
| `Clear` | method | `()` | Removes the password. |
| `Paste` | method | `()` | Inserts the clipboard text. |
| `SelectAll` | method | `()` | Selects every character. |
| `PasswordChanged` | event | `RoutedEventHandler` | The password changed. |

</details>

## Calendar and dates

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Calendar` | class | Shows a month, year or decade so the user picks dates. See [Calendar](../controls/calendar.md). | `SelectedDate`, `SelectedDates`, `DisplayDate`, `BlackoutDates`, `SelectedDatesChanged`, `SelectionModeChanged`, `CalendarItemStyle` (style of the month view), `CalendarButtonStyle` (style of the month and year buttons) |
| `CalendarMode` | enum | Says what a calendar shows. | Values: `Month`, `Year`, `Decade` |
| `CalendarSelectionMode` | enum | Says how many dates the user can pick. | Values: `SingleDate`, `SingleRange`, `MultipleRange`, `None` |
| `CalendarDateRange` | class | Holds a start date and an end date. | `Start`, `End`, `PropertyChanged` |
| `SelectedDatesCollection` | class | Holds the selected dates. | `Add`, `AddRange`, `Clear` |
| `CalendarBlackoutDatesCollection` | class | Holds dates the user cannot pick. | `Add`, `AddDatesInPast`, `Contains`, `ContainsAny` |
| `CalendarDateChangedEventArgs` | class | Tells a handler that the shown date moved. | `RemovedDate`, `AddedDate` |
| `CalendarModeChangedEventArgs` | class | Tells a handler that the view changed. | `OldMode`, `NewMode` |
| `DatePicker` | class | Lets the user type a date or pick it from a calendar. See [DatePicker](../controls/date-picker.md). | `SelectedDate`, `DisplayDate`, `SelectedDateFormat`, `Text`, `DateValidationError` |
| `DatePickerFormat` | enum | Picks the long or short date style. | Values: `Long`, `Short` |
| `DatePickerDateValidationErrorEventArgs` | class | Reports typed text that is not a valid date. | `Text`, `Exception`, `ThrowException` |

Set `ThrowException` to `true` in a `DateValidationError` handler to have the error thrown.

<details>
<summary><code>Calendar</code> and <code>DatePicker</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SelectedDate` | property | `DateTime?` | The chosen date, on both controls. The default is `null`. |
| `DisplayDate` | property | `DateTime` | The date whose month is shown, on both controls. The default is today. |
| `SelectedDateFormat` | property | `DatePickerFormat` | How `DatePicker` writes the date. The default is `Long`. |
| `CalendarItemStyle`, `CalendarButtonStyle` | property | `Style` | Styles of the month view and of the month and year buttons. The default of each is `null`. |
| `Calendar.DisplayMode` | property | `CalendarMode` | The view that shows. The default is `Month`. |
| `Calendar.SelectionMode` | property | `CalendarSelectionMode` | Which dates the user can pick. The default is `SingleDate`. |
| `Calendar.DisplayDateStart` | property | `DateTime?` | The first date to show. The default is `null`. |
| `Calendar.DisplayDateEnd` | property | `DateTime?` | The last date to show. The default is `null`. |
| `Calendar.IsTodayHighlighted` | property | `bool` | Whether today stands out. The default is `true`. |
| `Calendar.CalendarDayButtonStyle` | property | `Style?` | The style of the day buttons. The default is `null`. |
| `DatePicker.IsDropDownOpen` | property | `bool` | Whether the calendar is showing. The default is `false`. |
| `DatePicker.CalendarStyle` | property | `Style?` | The style of the drop-down calendar. The default is `null`. |
| `DatePicker.DisplayDateStart` | property | `DateTime?` | The first date to show. The default is `null`. |
| `DatePicker.DisplayDateEnd` | property | `DateTime?` | The last date to show. The default is `null`. |
| `DatePicker.IsTodayHighlighted` | property | `bool` | Whether today stands out in the calendar. The default is `false`. |

</details>

## Images, media, 3D and web

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Image` | class | Shows a picture. See [Image](../controls/image.md). | `Source`, `Stretch`, `ImageFailed`, `BaseUri` (protected, the address that relative sources start from) |
| `MediaElement` | class | Plays video and sound. See [MediaElement](../controls/media-element.md). | `Source`, `Play`, `Pause`, `Stop`, `Position`, `Volume`, `MediaOpened`, `MediaFailed` |
| `MediaState` | enum | Says what media does when it loads or unloads. | Values: `Manual`, `Play`, `Close`, `Pause`, `Stop` |
| `SoundPlayerAction` | class | Plays a sound when a trigger fires. | `Source` |
| `Viewport3D` | class | Shows a 3D scene. See [Viewport3D](../controls/viewport-3d.md). | `Camera`, `Children` |
| `WebBrowser` | class | Shows web pages. See [WebBrowser](../controls/web-browser.md). | `Navigate`, `NavigateToString`, `GoBack`, `InvokeScript`, `Navigated` |

> [!WARNING]
> **Watch out: sound needs a media provider.** `SoundPlayerAction` plays through the same media system as `MediaElement`. With no media provider registered, it plays nothing and reports no error. See [MediaElement](../controls/media-element.md#set-up-the-computer).

<details>
<summary><code>MediaElement</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Source` | property | `Uri?` | The address of the media file. Default: `null`. Setting it while `Clock` is set throws `InvalidOperationException`. |
| `Play`, `Pause`, `Stop` | method | `()` | Start, hold or rewind. Each throws `InvalidOperationException` while `Clock` drives playback. |
| `Close` | method | `()` | Releases the media. |
| `LoadedBehavior` | property | `MediaState` | What happens when the element appears. Default: `Play`. An undefined value throws `ArgumentException`. |
| `UnloadedBehavior` | property | `MediaState` | What happens when the element goes away. Default: `Close`. An undefined value throws `ArgumentException`. |
| `Position` | property | `TimeSpan` | The current play time. |
| `NaturalDuration` | property | `Duration`, read-only | The total length of the media. |
| `SpeedRatio` | property | `double` | The play speed. `1` is normal. |
| `Volume` | property | `double` | Loudness. Default: `0.5`. A value outside `0` to `1` throws `ArgumentException`. |
| `Balance` | property | `double` | Left to right balance. Default: `0`. A value outside `-1` to `1` throws `ArgumentException`. |
| `IsMuted` | property | `bool` | Silences the sound. Default: `false`. |
| `HasAudio`, `HasVideo` | property | `bool`, read-only | What the file contains. |
| `NaturalVideoWidth`, `NaturalVideoHeight` | property | `int`, read-only | The size of the video in pixels. |
| `CanPause` | property | `bool`, read-only | Whether this media can pause. |
| `Stretch` | property | `Stretch` | How the video fills the space. Default: `Uniform`. |
| `StretchDirection` | property | `StretchDirection` | Whether the video may grow, shrink or both. Default: `Both`. |
| `ScrubbingEnabled` | property | `bool` | Shows the matching frame when you set `Position` while paused. Default: `false`. |
| `IsBuffering`, `BufferingProgress`, `DownloadProgress` | property | `IsBuffering`: `bool`, read-only<br>`BufferingProgress`, `DownloadProgress`: `double`, read-only | Whether the player is loading ahead, and how far it got. |
| `Clock` | property | `MediaClock?` | A media clock that controls playback instead of your calls. |
| `MediaOpened`, `MediaEnded`, `MediaFailed` | event | `MediaOpened`, `MediaEnded`: `RoutedEventHandler`<br>`MediaFailed`: `EventHandler<ExceptionRoutedEventArgs>` | The file loaded, finished, or could not play. |
| `BufferingStarted`, `BufferingEnded` | event | `RoutedEventHandler` | The player began or stopped waiting for data. |
| `ScriptCommand` | event | `EventHandler<MediaScriptCommandRoutedEventArgs>` | The media file sent a script command. |

</details>

## Drawing with ink

See [InkCanvas](../controls/ink-canvas.md) and [ink](../documents/ink.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `InkCanvas` | class | Lets the user draw, erase and select strokes. | `Strokes`, `EditingMode`, `DefaultDrawingAttributes`, `StrokeCollected`, `Gesture` |
| `InkPresenter` | class | Draws a set of strokes without editing them. | `Strokes`, `AttachVisuals`, `DetachVisuals` |
| `InkCanvasEditingMode` | enum | Says what the pointer does on an ink canvas. | Values: `None`, `Ink`, `GestureOnly`, `InkAndGesture`, `Select`, `EraseByPoint`, `EraseByStroke` |
| `InkCanvasClipboardFormat` | enum | Names a format the canvas can paste. | Values: `InkSerializedFormat`, `Text`, `Xaml` |
| `InkCanvasSelectionHitResult` | enum | Says which part of a selection box is under a point. | Values: `None`, `TopLeft`, `Top`, `TopRight`, `Right`, `BottomRight`, `Bottom`, `BottomLeft`, `Left`, `Selection` |

These types carry the data of ink events. An event data class holds the details of one event. Each delegate takes an `object` sender and the matching event data.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `InkCanvasStrokeCollectedEventArgs` | class | Gives the stroke the user just drew. | `Stroke` |
| `InkCanvasStrokeCollectedEventHandler` | delegate | Handles `StrokeCollected`. | Takes `InkCanvasStrokeCollectedEventArgs` |
| `InkCanvasStrokeErasingEventArgs` | class | Lets you stop a stroke from being erased. | `Stroke`, `Cancel` |
| `InkCanvasStrokeErasingEventHandler` | delegate | Handles `StrokeErasing`. | Takes `InkCanvasStrokeErasingEventArgs` |
| `InkCanvasStrokesReplacedEventArgs` | class | Gives the old and new stroke sets. | `PreviousStrokes`, `NewStrokes` |
| `InkCanvasStrokesReplacedEventHandler` | delegate | Handles `StrokesReplaced`. | Takes `InkCanvasStrokesReplacedEventArgs` |
| `InkCanvasGestureEventArgs` | class | Gives a recognized gesture, such as a scratch-out mark. | `Strokes`, `GetGestureRecognitionResults`, `Cancel` |
| `InkCanvasGestureEventHandler` | delegate | Handles `Gesture`. | Takes `InkCanvasGestureEventArgs` |
| `InkCanvasSelectionChangingEventArgs` | class | Lets you change or stop a new selection. | `GetSelectedStrokes`, `SetSelectedStrokes`, `GetSelectedElements`, `Cancel` |
| `InkCanvasSelectionChangingEventHandler` | delegate | Handles `SelectionChanging`. | Takes `InkCanvasSelectionChangingEventArgs` |
| `InkCanvasSelectionEditingEventArgs` | class | Lets you stop a move or resize of the selection. | `OldRectangle`, `NewRectangle`, `Cancel` |
| `InkCanvasSelectionEditingEventHandler` | delegate | Handles `SelectionMoving` and `SelectionResizing`. | Takes `InkCanvasSelectionEditingEventArgs` |

<details>
<summary><code>InkCanvasGestureEventArgs</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `InkCanvasGestureEventArgs` | constructor | `(StrokeCollection strokes, IEnumerable<GestureRecognitionResult> gestureRecognitionResults)` | Throws `ArgumentException` when either collection is empty. |

</details>

<details>
<summary><code>InkCanvas</code> members</summary>

The attached position methods throw `ArgumentNullException` for a `null` element.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Strokes` | property | `StrokeCollection` | The ink on the canvas. The default is a new empty collection for each `InkCanvas`. |
| `Children` | property | `UIElementCollection`, read-only | Elements placed on the canvas. |
| `Background` | property | `Brush?` | The brush behind the ink. Default: `null`. |
| `DefaultDrawingAttributes` | property | `DrawingAttributes` | The color and size of new strokes. The registered default is `null`, but each new canvas sets its own object. |
| `InkPresenter.Strokes` | property | `StrokeCollection` | The ink to draw. The registered default of `Strokes` is `null`, but each new presenter sets an empty collection. |
| `DefaultStylusPointDescription` | property | `StylusPointDescription` | The data stored for each point of a new stroke, such as pen pressure. `null` throws `ArgumentNullException`. |
| `EditingMode` | property | `InkCanvasEditingMode` | What the pointer does. Default: `Ink`. |
| `EditingModeInverted` | property | `InkCanvasEditingMode` | What the pointer does when the pen is turned to its eraser end. Default: `EraseByStroke`. |
| `ActiveEditingMode` | property | `InkCanvasEditingMode`, read-only | The mode in use right now. Default: `Ink`. |
| `EraserShape` | property | `StylusShape` | The shape of the point eraser. `null` throws `ArgumentNullException`. |
| `MoveEnabled`, `ResizeEnabled` | property | `bool` | Whether the user can move or resize the selection. |
| `UseCustomCursor` | property | `bool` | Uses your `Cursor` value instead of the cursor for the mode. |
| `IsGestureRecognizerAvailable` | property | `bool`, read-only | Whether gestures can be recognized. |
| `GetEnabledGestures`, `SetEnabledGestures` | method | `GetEnabledGestures`: `()` returns `ReadOnlyCollection<ApplicationGesture>`<br>`SetEnabledGestures`: `(IEnumerable<ApplicationGesture> applicationGestures)` | Read or choose the gestures to look for. |
| `Select` | method | `(IEnumerable<UIElement> selectedElements)`<br>`(StrokeCollection selectedStrokes)`<br>`(StrokeCollection? selectedStrokes, IEnumerable<UIElement>? selectedElements)` | Selects strokes, elements or both. |
| `GetSelectedStrokes`, `GetSelectedElements` | method | `GetSelectedStrokes`: `()` returns `StrokeCollection`<br>`GetSelectedElements`: `()` returns `ReadOnlyCollection<UIElement>` | What is selected. |
| `GetSelectionBounds` | method | `()` returns `Rect` | The rectangle around the selection. |
| `HitTestSelection` | method | `(Point point)` returns `InkCanvasSelectionHitResult` | Which part of the selection box is at a point. |
| `CopySelection`, `CutSelection` | method | `()` | Copy or cut the selection to the clipboard. Both throw `InvalidOperationException` for a selected element that cannot be copied as XAML, such as a `MediaElement`, a `Frame` or a generic type. |
| `CanPaste` | method | `()` returns `bool` | Whether the clipboard holds a format the canvas accepts. |
| `Paste` | method | `()`<br>`(Point point)` | Pastes the clipboard content, optionally at a point. A non-finite point throws `ArgumentException`. |
| `PreferredPasteFormats` | property | `IEnumerable<InkCanvasClipboardFormat>` | The clipboard formats to accept, in order of preference. |
| `GetLeft`, `SetLeft`, `GetTop`, `SetTop`, `GetRight`, `SetRight`, `GetBottom`, `SetBottom` | method | `GetLeft`, `GetTop`, `GetRight`, `GetBottom`: `(UIElement element)` returns `double`<br>`SetLeft`, `SetTop`, `SetRight`, `SetBottom`: `(UIElement element, double length)` | Read or set the position of a child. Default: `NaN`, which means not set. |
| `LeftProperty`, `TopProperty`, `RightProperty`, `BottomProperty` | field | `DependencyProperty` | Identifiers of those four attached properties. |
| `DynamicRenderer` | property | `DynamicRenderer?` | Protected. The object that draws a stroke while the pen moves. |
| `InkPresenter` | property | `InkPresenter`, read-only | Protected. The element that draws the strokes. |
| `StrokeCollected`, `StrokeErasing`, `StrokeErased` | event | `StrokeCollected`: `InkCanvasStrokeCollectedEventHandler`<br>`StrokeErasing`: `InkCanvasStrokeErasingEventHandler?`<br>`StrokeErased`: `RoutedEventHandler` | A stroke was drawn, is about to be erased, or was erased. |
| `StrokesReplaced` | event | `InkCanvasStrokesReplacedEventHandler?` | `Strokes` was set to a new collection. |
| `Gesture` | event | `InkCanvasGestureEventHandler` | A gesture was recognized. |
| `SelectionChanging`, `SelectionChanged` | event | `SelectionChanging`: `InkCanvasSelectionChangingEventHandler?`<br>`SelectionChanged`: `EventHandler?` | The selection is about to change, or changed. |
| `SelectionMoving`, `SelectionMoved` | event | `SelectionMoving`: `InkCanvasSelectionEditingEventHandler?`<br>`SelectionMoved`: `EventHandler?` | The selection is moving, or moved. |
| `SelectionResizing`, `SelectionResized` | event | `SelectionResizing`: `InkCanvasSelectionEditingEventHandler?`<br>`SelectionResized`: `EventHandler?` | The selection is being resized, or was resized. |
| `ActiveEditingModeChanged`, `EditingModeChanged`, `EditingModeInvertedChanged` | event | `RoutedEventHandler` | One of the three mode properties changed. |
| `DefaultDrawingAttributesReplaced` | event | `DrawingAttributesReplacedEventHandler?` | `DefaultDrawingAttributes` was set to a new object. |

</details>

## Pages, documents and printing

A page is a screen of content you can move to and back from. See [Frame and Page](../controls/frame-and-page.md), [document viewers](../controls/document-viewers.md) and [printing](../documents/printing.md). The full member lists of the viewers and `Frame` are on [document and frame members](system-windows-controls-documents-members.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Frame` | class | Shows pages and keeps a back and forward history. | `Source`, `Navigate`, `GoBack`, `GoForward`, `Navigated`. [All members](system-windows-controls-documents-members.md) |
| `Page` | class | Holds the content of one screen. | `Content`, `Title`, `NavigationService`, `KeepAlive`, `WindowWidth` and `WindowHeight` (size of the window that shows the page) |
| `DocumentViewer` | class | Shows fixed pages with zoom and search. | `Document`, `Zoom`, `FitToWidth`, `Find`, `Print`. [All members](system-windows-controls-documents-members.md) |
| `FlowDocumentReader` | class | Shows a flowing document and lets the user switch view. | `Document`, `ViewingMode`, `Zoom`, `Find`, `Print`. [All members](system-windows-controls-documents-members.md) |
| `FlowDocumentReaderViewingMode` | enum | Names a view of a flowing document. | Values: `Page`, `TwoPage`, `Scroll` |
| `FlowDocumentPageViewer` | class | Shows a flowing document one page at a time. | `Document`, `Zoom`, `Find`, `Selection`. [All members](system-windows-controls-documents-members.md) |
| `FlowDocumentScrollViewer` | class | Shows a flowing document in one scrolling area. | `Document`, `Zoom`, `Find`, `IsToolBarVisible`. [All members](system-windows-controls-documents-members.md) |
| `StickyNoteControl` | class | Shows a text or ink note attached to a document. See [StickyNoteControl](../controls/sticky-note-control.md). | `Author`, `StickyNoteType`, `IsExpanded` |
| `StickyNoteType` | enum | Says whether a note takes text or ink. | Values: `Text`, `Ink` |
| `PrintDialog` | class | Lets the user pick a printer and print. See [PrintDialog](../controls/print-dialog.md). | `ShowDialog`, `PrintVisual`, `PrintDocument`, `PrintQueue`, `PrintTicket` |
| `PageRange` | struct | Holds a first and last page number. | `PageFrom`, `PageTo` |
| `PageRangeSelection` | enum | Says which pages to print. | Values: `AllPages`, `UserPages`, `CurrentPage`, `SelectedPages` |
| `PrintDialogException` | class | Is an error from a print dialog. | `Message`, `InnerException` |

> [!WARNING]
> **Watch out: custom DocumentViewer templates.** A `DocumentViewer` style needs a `ScrollViewer` named `PART_ContentHost`. Without it, the viewer throws `NotSupportedException`.

<details>
<summary><code>Page</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Content` | property | `object` | What the page shows. The default for `Content` is `null`. |

</details>

<details>
<summary><code>StickyNoteControl</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Author` | property | `string`, read-only | Who wrote the note. Default: empty. |
| `StickyNoteType` | property | `StickyNoteType`, read-only | Whether the note takes text or ink. Default: `Text`. |
| `IsExpanded` | property | `bool` | Whether the note is open or shown as an icon. Default: `true`. |
| `IsActive` | property | `bool`, read-only | Whether the note is the one being used. Default: `false`. |
| `IsMouseOverAnchor` | property | `bool`, read-only | Whether the pointer is over the text the note is attached to. Default: `false`. |
| `AnchorInfo` | property | `IAnchorInfo?`, read-only | The place in the document the note is attached to. |
| `CaptionFontFamily`, `CaptionFontSize`, `CaptionFontStretch`, `CaptionFontStyle`, `CaptionFontWeight` | property | `CaptionFontFamily`: `FontFamily`<br>`CaptionFontSize`: `double`<br>`CaptionFontStretch`: `FontStretch`<br>`CaptionFontStyle`: `FontStyle`<br>`CaptionFontWeight`: `FontWeight` | The font of the author and date caption. Default: the system message font. |
| `PenWidth` | property | `double` | The thickness of ink in an ink note. Default: the width of new `DrawingAttributes`. |
| `DeleteNoteCommand` | field | `RoutedCommand` | A command that deletes the note. |
| `InkCommand` | field | `RoutedCommand` | A command that changes the ink tool. |
| `TextSchemaName`, `InkSchemaName` | field | `XmlQualifiedName` | The annotation type names saved for text notes and ink notes. |

</details>

## Menus, tool bars and hints

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Menu` | class | Shows the command menu at the top of a window. See [Menu](../controls/menu.md). | `Items`, `IsMainMenu` |
| `MenuItem` | class | Is one entry in a menu, and can hold more entries. | `Header`, `Command`, `Click`, `IsCheckable`, `IsChecked`, `Icon` |
| `MenuItemRole` | enum | Says where a menu item sits and whether it has a submenu. | Values: `TopLevelItem`, `TopLevelHeader`, `SubmenuItem`, `SubmenuHeader` |
| `ContextMenu` | class | Shows the right-click menu. See [ContextMenu](../controls/context-menu.md). | `Items`, `IsOpen`, `Placement`, `Opened`, `Closed`, `PlacementRectangle` (area the menu is placed against), `HasDropShadow` (theme styles draw a shadow when it is `true`; the Fluent theme sets it to `false`) |
| `ContextMenuService` | static class | Sets menu options on any element. | `SetContextMenu`, `SetIsEnabled`, `SetPlacement`, `AddContextMenuOpeningHandler` |
| `ContextMenuEventArgs` | class | Tells a handler where the pointer was when a menu was asked for. | `CursorLeft`, `CursorTop` |
| `ContextMenuEventHandler` | delegate | Handles a context menu request. | Takes `object` and `ContextMenuEventArgs` |
| `ToolTip` | class | Shows a hint near the pointer. See [ToolTip](../controls/tool-tip.md). | `Content`, `IsOpen`, `Placement`, `StaysOpen`, `PlacementRectangle` (area the hint is placed against), `HasDropShadow` (some theme styles draw a shadow when it is `true`; Aero2 and AeroLite set it to `false`) |
| `ToolTipService` | static class | Sets hint options on any element. | `SetToolTip`, `SetInitialShowDelay`, `SetShowDuration`, `SetShowOnDisabled` |
| `ToolTipEventArgs` | class | Carries a request to open or close a hint. | `Handled` |
| `ToolTipEventHandler` | delegate | Handles a hint open or close request. | Takes `object` and `ToolTipEventArgs` |
| `ToolBar` | class | Shows a row of commands, with an overflow menu for extras. See [ToolBar](../controls/tool-bar.md). | `Items`, `Band`, `BandIndex`, `IsOverflowOpen`, `SetOverflowMode` |
| `ToolBarTray` | class | Arranges several tool bars in bands. | `ToolBars`, `Orientation`, `IsLocked` |
| `OverflowMode` | enum | Says when a tool bar item moves to the overflow menu. | Values: `AsNeeded`, `Always`, `Never` |

<details>
<summary><code>MenuItem</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Command`, `CommandParameter`, `CommandTarget` | property | `Command`: `ICommand?`<br>`CommandParameter`: `object?`<br>`CommandTarget`: `IInputElement?` | The command to run, the value to pass, and the element it acts on. Default: `null`. |
| `Icon` | property | `object` | The picture beside the header. Default: `null`. |
| `InputGestureText` | property | `string` | The shortcut text on the right, such as `Ctrl+S`. It does not create the shortcut. The default is empty, and a routed command's shortcut then shows. |
| `IsCheckable`, `IsChecked` | property | `bool` | Whether the item can carry a check mark, and whether it is checked. Default: `false`. |
| `IsSubmenuOpen` | property | `bool` | Whether the submenu is showing. Default: `false`. |
| `StaysOpenOnClick` | property | `bool` | Keeps the menu open after the click. Default: `false`. |
| `IsHighlighted`, `IsPressed` | property | `bool`, protected set | Whether the item is highlighted or held down. |
| `Role` | property | `MenuItemRole`, read-only | Where the item sits and whether it has a submenu. Default: `TopLevelItem`. |
| `IsSuspendingPopupAnimation` | property | `bool`, read-only | Limit: always `false`, which is its default. |
| `UsesItemContainerTemplate`, `ItemContainerTemplateSelector` | property | `UsesItemContainerTemplate`: `bool`<br>`ItemContainerTemplateSelector`: `ItemContainerTemplateSelector` | Create child items from templates, and choose which one. |
| `SeparatorStyleKey` | property | `ResourceKey`, read-only | Resource key of the style for separators in a menu. |
| `TopLevelItemTemplateKey`, `TopLevelHeaderTemplateKey`, `SubmenuItemTemplateKey`, `SubmenuHeaderTemplateKey` | property | `ResourceKey`, read-only | Resource keys of the templates for each `Role`. |
| `Click` | event | `RoutedEventHandler` | The item was chosen. |
| `Checked`, `Unchecked` | event | `RoutedEventHandler` | The check mark appeared or went away. |
| `SubmenuOpened`, `SubmenuClosed` | event | `RoutedEventHandler` | The submenu opened or closed. |

</details>

<details>
<summary><code>ContextMenuService</code> members</summary>

Each option has a `Get` and a `Set` method that take the element. They throw `ArgumentNullException` for a `null` element.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetContextMenu`, `SetContextMenu` | method | `GetContextMenu`: `(DependencyObject element)` returns `ContextMenu`<br>`SetContextMenu`: `(DependencyObject element, ContextMenu value)` | The menu of the element. Default: `null`. |
| `GetIsEnabled`, `SetIsEnabled` | method | `GetIsEnabled`: `(DependencyObject element)` returns `bool`<br>`SetIsEnabled`: `(DependencyObject element, bool value)` | Turns the menu on or off. Default: `true`. |
| `GetShowOnDisabled`, `SetShowOnDisabled` | method | `GetShowOnDisabled`: `(DependencyObject element)` returns `bool`<br>`SetShowOnDisabled`: `(DependencyObject element, bool value)` | Shows the menu on a disabled element. Default: `false`. |
| `GetPlacement`, `SetPlacement` | method | `GetPlacement`: `(DependencyObject element)` returns `PlacementMode`<br>`SetPlacement`: `(DependencyObject element, PlacementMode value)` | Where the menu opens. Default: `MousePoint`. |
| `GetPlacementTarget`, `SetPlacementTarget` | method | `GetPlacementTarget`: `(DependencyObject element)` returns `UIElement`<br>`SetPlacementTarget`: `(DependencyObject element, UIElement value)` | The element the position is measured from. Default: `null`. |
| `GetPlacementRectangle`, `SetPlacementRectangle` | method | `GetPlacementRectangle`: `(DependencyObject element)` returns `Rect`<br>`SetPlacementRectangle`: `(DependencyObject element, Rect value)` | The area the menu is placed against. Default: `Rect.Empty`. |
| `GetHorizontalOffset`, `SetHorizontalOffset`, `GetVerticalOffset`, `SetVerticalOffset` | method | `GetHorizontalOffset`, `GetVerticalOffset`: `(DependencyObject element)` returns `double`<br>`SetHorizontalOffset`, `SetVerticalOffset`: `(DependencyObject element, double value)` | Shift the menu across or down. Default: `0`. |
| `GetHasDropShadow`, `SetHasDropShadow` | method | `GetHasDropShadow`: `(DependencyObject element)` returns `bool`<br>`SetHasDropShadow`: `(DependencyObject element, bool value)` | Limit: a value set on an element never reaches its menu. Set `ContextMenu.HasDropShadow` instead. Default: `false`. |
| `AddContextMenuOpeningHandler`, `RemoveContextMenuOpeningHandler` | method | `(DependencyObject element, ContextMenuEventHandler handler)` | Add or remove a handler that runs before the menu opens. A content element that cannot take input throws `ArgumentException`. |
| `AddContextMenuClosingHandler`, `RemoveContextMenuClosingHandler` | method | `(DependencyObject element, ContextMenuEventHandler handler)` | Add or remove a handler that runs as the menu closes. A content element that cannot take input throws `ArgumentException`. |
| `ContextMenuOpeningEvent`, `ContextMenuClosingEvent` | field | `RoutedEvent` | Identifiers of those two events. |
| `ContextMenuProperty`, `IsEnabledProperty`, `ShowOnDisabledProperty`, `PlacementProperty` | field | `DependencyProperty` | Identifiers of the attached properties. |
| `PlacementTargetProperty`, `PlacementRectangleProperty`, `HorizontalOffsetProperty`, `VerticalOffsetProperty`, `HasDropShadowProperty` | field | `DependencyProperty` | Identifiers of the other attached properties. |

</details>

<details>
<summary><code>ToolTipService</code> members</summary>

Each method takes the element, and throws `ArgumentNullException` for a `null` element.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetToolTip`, `SetToolTip` | method | `GetToolTip`: `(DependencyObject element)` returns `object`<br>`SetToolTip`: `(DependencyObject element, object value)` | The hint of the element. Default: `null`. |
| `GetIsEnabled`, `SetIsEnabled` | method | `GetIsEnabled`: `(DependencyObject element)` returns `bool`<br>`SetIsEnabled`: `(DependencyObject element, bool value)` | Turns the hint on or off. Default: `true`. |
| `GetIsOpen` | method | `(DependencyObject element)` returns `bool` | Whether the hint is showing. Default: `false`. |
| `GetInitialShowDelay`, `SetInitialShowDelay` | method | `GetInitialShowDelay`: `(DependencyObject element)` returns `int`<br>`SetInitialShowDelay`: `(DependencyObject element, int value)` | Milliseconds the pointer rests before the hint shows. Default: `400`. A negative value throws `ArgumentException`. |
| `GetBetweenShowDelay`, `SetBetweenShowDelay` | method | `GetBetweenShowDelay`: `(DependencyObject element)` returns `int`<br>`SetBetweenShowDelay`: `(DependencyObject element, int value)` | Milliseconds after a hint closes when the next one shows at once. Default: `100`. A negative value throws `ArgumentException`. |
| `GetShowDuration`, `SetShowDuration` | method | `GetShowDuration`: `(DependencyObject element)` returns `int`<br>`SetShowDuration`: `(DependencyObject element, int value)` | Milliseconds the hint stays open. Default: `5000`. A negative value throws `ArgumentException`. |
| `GetShowOnDisabled`, `SetShowOnDisabled` | method | `GetShowOnDisabled`: `(DependencyObject element)` returns `bool`<br>`SetShowOnDisabled`: `(DependencyObject element, bool value)` | Shows the hint on a disabled element. Default: `false`. |
| `GetShowsToolTipOnKeyboardFocus`, `SetShowsToolTipOnKeyboardFocus` | method | `GetShowsToolTipOnKeyboardFocus`: `(DependencyObject element)` returns `bool?`<br>`SetShowsToolTipOnKeyboardFocus`: `(DependencyObject element, bool? value)` | Whether keyboard focus also shows the hint. Default: `null`. |
| `GetPlacement`, `SetPlacement` | method | `GetPlacement`: `(DependencyObject element)` returns `PlacementMode`<br>`SetPlacement`: `(DependencyObject element, PlacementMode value)` | Where the hint opens. Default: `Mouse`. |
| `GetPlacementTarget`, `SetPlacementTarget` | method | `GetPlacementTarget`: `(DependencyObject element)` returns `UIElement`<br>`SetPlacementTarget`: `(DependencyObject element, UIElement value)` | The element the position is measured from. Default: `null`. |
| `GetPlacementRectangle`, `SetPlacementRectangle` | method | `GetPlacementRectangle`: `(DependencyObject element)` returns `Rect`<br>`SetPlacementRectangle`: `(DependencyObject element, Rect value)` | The area the hint is placed against. Default: `Rect.Empty`. |
| `GetHorizontalOffset`, `SetHorizontalOffset`, `GetVerticalOffset`, `SetVerticalOffset` | method | `GetHorizontalOffset`, `GetVerticalOffset`: `(DependencyObject element)` returns `double`<br>`SetHorizontalOffset`, `SetVerticalOffset`: `(DependencyObject element, double value)` | Shift the hint across or down. Default: `0`. A non-finite value throws `ArgumentException`. |
| `GetHasDropShadow`, `SetHasDropShadow` | method | `GetHasDropShadow`: `(DependencyObject element)` returns `bool`<br>`SetHasDropShadow`: `(DependencyObject element, bool value)` | Limit: a value set on an element never reaches its hint. Set `ToolTip.HasDropShadow` instead. Default: `false`. |
| `AddToolTipOpeningHandler`, `RemoveToolTipOpeningHandler`, `AddToolTipClosingHandler`, `RemoveToolTipClosingHandler` | method | `(DependencyObject element, ToolTipEventHandler handler)` | Add or remove handlers for opening and closing. A content element that cannot take input throws `ArgumentException`. |
| `ToolTipOpeningEvent`, `ToolTipClosingEvent` | field | `RoutedEvent` | Identifiers of those two events. |
| `ToolTipProperty`, `IsEnabledProperty`, `IsOpenProperty`, `InitialShowDelayProperty`, `BetweenShowDelayProperty`, `ShowDurationProperty`, `ShowOnDisabledProperty` | field | `DependencyProperty` | Identifiers of the attached properties. |
| `ShowsToolTipOnKeyboardFocusProperty`, `PlacementProperty`, `PlacementTargetProperty`, `PlacementRectangleProperty`, `HorizontalOffsetProperty`, `VerticalOffsetProperty`, `HasDropShadowProperty` | field | `DependencyProperty` | Identifiers of the other attached properties. |

</details>

<details>
<summary><code>ToolBar</code> members</summary>

The attached methods throw `ArgumentNullException` for a `null` element.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsLocked` | property | `bool` | On `ToolBarTray`. Stops the user moving its tool bars. The default is `false`. |
| `Band`, `BandIndex` | property | `int` | The row of the tray the bar is in, and its place in that row. Default: `0`. |
| `Orientation` | property | `Orientation`, read-only | Whether the bar runs across or down. Default: `Horizontal`. |
| `HasOverflowItems` | property | `bool`, read-only | Whether some items did not fit. Default: `false`. |
| `IsOverflowOpen` | property | `bool` | Opens or closes the overflow list. Default: `false`. |
| `GetOverflowMode`, `SetOverflowMode` | method | `GetOverflowMode`: `(DependencyObject element)` returns `OverflowMode`<br>`SetOverflowMode`: `(DependencyObject element, OverflowMode mode)` | When an item may move to the overflow list. Default: `AsNeeded`. |
| `OverflowModeProperty` | field | `DependencyProperty` | Identifier of that attached property. |
| `GetIsOverflowItem` | method | `(DependencyObject element)` returns `bool` | Whether an item is in the overflow list now. |
| `IsOverflowItemProperty` | field | `DependencyProperty` | Identifier of that attached property. |
| `ButtonStyleKey`, `ToggleButtonStyleKey`, `CheckBoxStyleKey`, `RadioButtonStyleKey` | property | `ResourceKey`, read-only | Resource keys of the styles that buttons get inside a tool bar. |
| `ComboBoxStyleKey`, `TextBoxStyleKey`, `MenuStyleKey`, `SeparatorStyleKey` | property | `ResourceKey`, read-only | Resource keys of the styles that other controls get inside a tool bar. |

</details>

## Validation

Validation is checking what the user entered before your app trusts it. See [validation](../data/validation.md) for how to choose a check.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Validation` | static class | Reads and draws the error state of an element. | `GetHasError`, `GetErrors`, `SetErrorTemplate`, `AddErrorHandler`, `MarkInvalid`, `ClearInvalid` |
| `ValidationRule` | abstract class | Is your own check of one value. | `Validate`, `ValidationStep`, `ValidatesOnTargetUpdated` |
| `ValidationResult` | class | Says whether a check passed, and why not. | `IsValid`, `ErrorContent`, `ValidResult` |
| `ValidationStep` | enum | Says at which point of saving a rule runs. | Values: `RawProposedValue`, `ConvertedProposedValue`, `UpdatedValue`, `CommittedValue` |
| `ValidationError` | class | Describes one failed check. | `ErrorContent`, `RuleInError`, `BindingInError`, `Exception` |
| `ValidationErrorEventArgs` | class | Tells an `Error` handler what was added or removed. | `Action`, `Error` |
| `ValidationErrorEventAction` | enum | Says whether an error appeared or cleared. | Values: `Added`, `Removed` |
| `ExceptionValidationRule` | class | Turns an exception from your property setter into an error. | Used in `Binding.ValidationRules` |
| `DataErrorValidationRule` | class | Reads errors from `IDataErrorInfo` on your data. | Used in `Binding.ValidationRules` |
| `NotifyDataErrorValidationRule` | class | Marks errors that come from `INotifyDataErrorInfo`. | Appears as `ValidationError.RuleInError` |

<details>
<summary><code>Validation</code> members</summary>

Each method that takes an element throws `ArgumentNullException` when it is `null`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetHasError` | method | `(DependencyObject element)` returns `bool` | Whether an element has any error. Default: `false`. |
| `GetErrors` | method | `(DependencyObject element)` returns `ReadOnlyObservableCollection<ValidationError>` | The errors of an element. Default: empty. |
| `GetErrorTemplate`, `SetErrorTemplate` | method | `GetErrorTemplate`: `(DependencyObject element)` returns `ControlTemplate`<br>`SetErrorTemplate`: `(DependencyObject element, ControlTemplate value)` | The template that draws around an element with an error. Default: the built-in red border template. |
| `GetValidationAdornerSite`, `SetValidationAdornerSite` | method | `GetValidationAdornerSite`: `(DependencyObject element)` returns `DependencyObject?`<br>`SetValidationAdornerSite`: `(DependencyObject element, DependencyObject? value)` | Another element that shows the error drawing instead. Default: `null`. |
| `GetValidationAdornerSiteFor`, `SetValidationAdornerSiteFor` | method | `GetValidationAdornerSiteFor`: `(DependencyObject element)` returns `DependencyObject?`<br>`SetValidationAdornerSiteFor`: `(DependencyObject element, DependencyObject? value)` | The reverse link, back to the element with the error. |
| `MarkInvalid` | method | `(BindingExpressionBase bindingExpression, ValidationError validationError)` | Adds your own error to a binding. A `null` argument throws `ArgumentNullException`. |
| `ClearInvalid` | method | `(BindingExpressionBase bindingExpression)` | Removes the errors of a binding. A `null` argument throws `ArgumentNullException`. |
| `AddErrorHandler`, `RemoveErrorHandler` | method | `(DependencyObject element, EventHandler<ValidationErrorEventArgs> handler)` | Add or remove a handler for the `Error` event. A `null` handler throws `ArgumentNullException`. An element that cannot take input throws `ArgumentException`. |
| `ErrorEvent` | field | `RoutedEvent` | Identifier of that event. |
| `HasErrorProperty`, `ErrorsProperty`, `ErrorTemplateProperty`, `ValidationAdornerSiteProperty`, `ValidationAdornerSiteForProperty` | field | `DependencyProperty` | Identifiers of the attached properties. |

</details>

## Attaching text for keyboard search

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextSearch` | class | Says which text of an item matches what the user types. | `SetTextPath`, `SetText`, `TextPathProperty`, `TextProperty` (identifiers of the two attached properties) |

`ComboBox` uses it when `IsTextSearchEnabled` is `true`. `ListBox` does not jump to items by typing.

## Converters for templates

A [value converter](../data/value-converters.md) changes a value from one type to another. Most of these serve the built-in control styles.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BooleanToVisibilityConverter` | class | Shows an element when a `bool` is `true` and hides it otherwise. | `Convert`, `ConvertBack` |
| `AlternationConverter` | class | Picks a value from a repeating list by number, for striped rows. | `Values` |
| `BorderGapMaskConverter` | class | Cuts a gap in a `GroupBox` edge line for its header. | `Convert` |
| `MenuScrollingVisibilityConverter` | class | Shows or hides the scroll arrows of a long menu. | `Convert` |

## See also

- [Lists, data grid and virtualization](system-windows-controls-data-grid-and-lists.md)
- [System.Windows.Controls.Primitives](system-windows-controls-primitives.md)
- [Controls guide](../controls/README.md)
