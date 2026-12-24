# ComboBox

[Docs](../README.md) > [Controls](README.md) > ComboBox

**In one line:** a `ComboBox` shows one chosen item and opens a drop-down list to choose another.

It takes less space than a list.

## Offer a choice

```xml
<ComboBox x:Name="ColorBox">
    <ComboBoxItem Content="Red" />
    <ComboBoxItem Content="Green" />
    <ComboBoxItem Content="Blue" />
</ComboBox>
```

Choose the first item in the constructor, after `InitializeComponent()`:

```csharp
ColorBox.SelectedIndex = 0;
```

> [!IMPORTANT]
> **Limit: set `SelectedIndex` after the items exist.** A `SelectedIndex` set before the items are added selects nothing. This includes `SelectedIndex="0"` on a `ComboBox` that lists its items in XAML.

![An open combo box. The closed box at the top shows Red, and the drop-down list below holds Red, Green and Blue, with Red highlighted as the selected item.](../images/controls/combo-box-drop-down.jpg)

## Fill the list from data

```xml
<ComboBox ItemsSource="{Binding Countries}"
          DisplayMemberPath="Name"
          SelectedValuePath="Code"
          SelectedValue="{Binding CountryCode}" />
```

`ItemsSource` is the collection to show. `DisplayMemberPath` names the property shown for each item. `SelectedValuePath` names the property that `SelectedValue` reads and sets.

You can also draw each item with a data template. See [items control](items-control.md) and [data templates](../data/data-templates.md).

## React to a new choice

For application logic, bind `SelectedItem` or `SelectedValue` and act when your property changes. Use the event for work that only concerns the window.

```xml
<ComboBox x:Name="CountryBox" SelectionChanged="OnCountryChanged" />
```

```csharp
private void OnCountryChanged(object sender, SelectionChangedEventArgs e)
{
    if (CountryBox.SelectedItem is Country country)
    {
        CountryLabel.Text = country.Name;
    }
}
```

## Let the user type

Set `IsEditable` to add a text box at the top. `Text` holds what is in the box.

```xml
<ComboBox x:Name="SuburbBox"
          IsEditable="True"
          ItemsSource="{Binding Suburbs}"
          Text="{Binding Suburb}" />
```

As the user types, the box completes the text from a matching item.

> [!WARNING]
> **Watch out: typing does not filter.** The list keeps every item. For results that narrow as the user types, filter a [collection view](../data/collection-views.md) yourself.

Set `IsTextSearchEnabled="False"` to stop the completion. Set `IsTextSearchCaseSensitive="True"` to match letter case.

Set `IsReadOnly="True"` with `IsEditable="True"` to show the text box but block typing.

## Jump to an item by typing

In a combo box that is not editable, typing letters selects the first item that starts with them. The search uses the text of each item. For your own objects, say which property to search:

```xml
<ComboBox ItemsSource="{Binding Countries}"
          DisplayMemberPath="Name"
          TextSearch.TextPath="Name" />
```

`TextSearch.TextPath` is an attached property.

## Open and close the drop-down

`IsDropDownOpen` opens or closes the list from code. `DropDownOpened` and `DropDownClosed` tell you when it changes. `MaxDropDownHeight` limits how tall it gets.

## Most used members

| Member | What it does |
| --- | --- |
| `SelectedItem`, `SelectedIndex`, `SelectedValue` | The chosen item. See [selector](selector.md). |
| `IsEditable` | Adds a text box for typing. |
| `Text` | The text in the box. |
| `IsReadOnly` | Blocks typing in an editable box. |
| `IsDropDownOpen` | Whether the list is showing. |
| `MaxDropDownHeight` | The tallest the list can be. |
| `StaysOpenOnEdit` | Asks to keep the list open during editing. RPF's `ComboBox` stores it but does not read it. |

Each item in the list sits in a `ComboBoxItem`.

## Observe it reactively

This example writes each change of the typed text to the debug output.

```csharp
using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using ReactiveUI.Primitives;

private readonly IDisposable _typed;

public MainWindow()
{
    InitializeComponent();
    _typed = SuburbBox.ObserveText()
        .Subscribe(static text => Debug.WriteLine($"Typed: {text}"));
}

protected override void OnClosed(EventArgs e)
{
    _typed.Dispose();
    base.OnClosed(e);
}
```

Other useful methods are `ObserveSelectedItem()`, `ObserveIsDropDownOpen()`, `ObserveDropDownOpened()` and `ObserveDropDownClosed()`.

## Speed up a very long drop-down

A `ComboBox` creates a control for every item by default. For a very long list, give it a panel that creates only the visible ones. This is [virtualization](virtualization.md).

> [!IMPORTANT]
> **Limit: set `ItemsPanel` in C#.** The portable XAML compiler does not accept `ItemsPanelTemplate` yet.

```csharp
using System.Windows;
using System.Windows.Controls;

StationBox.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));
```

`StationBox` is a `ComboBox` with `x:Name="StationBox"`.

## Go deeper

`ComboBox` derives from [`Selector`](selector.md). See the [`ComboBox` and `ComboBoxItem`](../reference/system-windows-controls-data-grid-and-lists.md#lists-drop-downs-tabs-and-trees) reference rows.

### How it works

Opening the list runs these steps.

1. The box captures the mouse for itself and its parts.
2. Item containers are created and put in the drop-down panel.
3. The popup opens.
4. Focus moves to the selected item, or to the first item.
5. `DropDownOpened` is raised.

Closing releases the capture, the popup and the containers, then raises `DropDownClosed`. A press outside the box, or a capture lost to another element, closes it.

`IsDropDownOpen` stays `false` until the box is loaded. A value set earlier is kept and applies on load.

On a selection change, `Text` and the closed box update before `SelectionChanged` is raised. The closed box shows a drawn copy of a selected element that has no template. The element itself stays in the list.

#### Keyboard

| Key | Effect |
| --- | --- |
| F4, Alt+Down, Alt+Up | Opens or closes the list. |
| Enter, Escape | Closes an open list. |
| Up, Down, Home, End | Selects another item. |
| Typed letters | Selects the first item that starts with them. |

> [!NOTE]
> Arrow keys **change the selection at once**, even with the list open. Escape does not restore the old item.

Letters typed within one second join into one search. The search uses the current culture. Completion in an editable box happens only while you add text at the end, not while you delete.

#### Automation

`ComboBoxAutomationPeer` offers Expand/Collapse and Selection. It offers Value only when `IsEditable` is `true`.

### Every option

| Member | Type | Default | Notes |
| --- | --- | --- | --- |
| `IsDropDownOpen` | `bool` | `false` | Binds two ways by default. |
| `Text` | `string` | `""` | Binds two ways by default. |
| `MaxDropDownHeight` | `double` | `360` | |
| `IsEditable`, `IsReadOnly` | `bool` | `false` | |
| `IsTextSearchEnabled` | `bool` | `true` | |
| `ShouldPreserveUserEnteredPrefix` | `bool` | `false` | Completion keeps the letter case you typed. |
| `SelectionBoxItem`, `SelectionBoxItemTemplate`, `SelectionBoxItemStringFormat` | read-only | | What the closed box shows. |
| `ComboBoxItem.IsHighlighted` | `bool`, protected set | `false` | The selected item while the list is open. |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `MaxDropDownHeight` negative or `NaN` | `ArgumentException` |
| `GetContainerForItemOverride` returns something that is not a free `ComboBoxItem` | `InvalidOperationException` |
| The selected element contains the combo box | `InvalidOperationException` |
| Disabled or hidden `ComboBoxItem` | Keys and search skip it. |

### Performance

The default drop-down panel is a `StackPanel`, so every item gets a control when the list opens. The containers are released when it closes. Text search calls each item's text in order until one matches. Use a virtualizing panel for long lists.

### Extend or replace it

#### Template and visual states

| Part | Type | Use |
| --- | --- | --- |
| `PART_EditableTextBox` | `TextBox` | Editing |
| `PART_Popup` | `Popup` | The drop-down |
| `ItemsPresenter` | `ItemsPresenter` | Items in the popup |

Without a popup and items presenter, the box makes a popup of its own. That popup is at least 48 units wide, or as wide as the box.

The Aero2 style has two templates and picks one from `IsEditable`. Both use triggers.

### Differences from WPF

- `MaxDropDownHeight` defaults to a fixed `360`. It does not depend on the screen height.
- `StaysOpenOnEdit` has no effect. A click in the editor does not close the list.

### Source

- `src/RPF.PresentationFramework/ComboBox.cs`
- `src/RPF.PresentationFramework/ComboBox.Editable.cs`
- `src/RPF.PresentationFramework/ComboBoxDropDown.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/ComboBoxStyles.cs`

## See also

- [Selector](selector.md)
- [ListBox](list-box.md)
- [TextBox](text-box.md)
