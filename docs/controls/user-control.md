# UserControl

[Docs](../README.md) > [Controls](README.md) > UserControl

**In one line:** A `UserControl` lets you build a new control from existing controls.

Use it to split a large window into smaller, reusable parts. It is the usual choice for parts of your own app.

## Create a user control

A user control has two files: XAML for the layout and C# code-behind.

```xml
<!-- SearchBar.xaml -->
<UserControl x:Class="MyApp.SearchBar"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <DockPanel>
        <Button DockPanel.Dock="Right" Content="Search" Click="OnSearchClick" />
        <TextBox x:Name="Query" />
    </DockPanel>
</UserControl>
```

```csharp
// SearchBar.xaml.cs
namespace MyApp;

public partial class SearchBar : UserControl
{
    public event EventHandler<string>? SearchRequested;

    public SearchBar() => InitializeComponent();

    private void OnSearchClick(object sender, RoutedEventArgs e) => SearchRequested?.Invoke(this, Query.Text);
}
```

An event keeps this example short. If a view model should handle the search, give the control a command property for it to bind. See [commands](../fundamentals/commands.md).

## Use it in a window

```xml
<Window xmlns:local="clr-namespace:MyApp" ...>
    <local:SearchBar />
</Window>
```

![One window that uses SearchBar three times. Each copy has a text box with a Search button on its right.](../images/controls/user-control-reused-search-bar.jpg)

## Add a property that XAML can bind

Make it a [dependency property](../fundamentals/dependency-properties.md), so that data binding and styles can set it.

```csharp
public static readonly DependencyProperty HintProperty = DependencyProperty.Register(
    nameof(Hint), typeof(string), typeof(SearchBar), new PropertyMetadata(string.Empty));

public string Hint
{
    get => (string)GetValue(HintProperty);
    set => SetValue(HintProperty, value);
}
```

```xml
<local:SearchBar Hint="Search contacts" />
```

To use it inside the control's own XAML, bind with a name for the control.

```xml
<UserControl x:Name="Root" ...>
    <TextBlock Text="{Binding Hint, ElementName=Root}" />
</UserControl>
```

> [!WARNING]
> **Watch out: do not set `DataContext` on the user control itself.** `DataContext="{Binding RelativeSource={RelativeSource Self}}"` or `DataContext = this` replaces the data the window passes down. Bindings on `<local:SearchBar>` then read the wrong object.

## Choose a user control or a custom control

| Choose | When |
| --- | --- |
| `UserControl` | You group existing controls for your own app. |
| [Custom control](custom-controls.md) | Others need to restyle it, or it must work in many apps. |

## Observe it reactively

Controls inside your user control have `ObserveX()` members. This example watches the search box.

```csharp
using ReactiveUI.Primitives;

var subscription = Query.ObserveText()
    .Subscribe(static text => Console.WriteLine(text));
```

See [the reactive guide](../reactive/README.md).

## Go deeper

The type is [`UserControl`](../reference/system-windows-controls.md).

### How it works

`UserControl` derives from [`ContentControl`](content-control.md). Your XAML becomes its `Content`. It changes only these defaults:

| Property | Default on `UserControl` |
| --- | --- |
| `Focusable` | `false` |
| `IsTabStop` | `false` |
| `HorizontalContentAlignment` | `Stretch` |
| `VerticalContentAlignment` | `Stretch` |

The theme template is a `Border` around a content presenter. So `Background`, `BorderBrush`, `BorderThickness` and `Padding` work.

Keyboard focus skips the user control and goes to the controls inside it.

### Extend or replace it

`VisualStateManager` looks for state groups on the root element of `Content`. Put your `VisualStateManager.VisualStateGroups` on that element.

### Differences from WPF

A screen reader tool does not see the user control as an element of its own. It sees the controls inside. WPF reports a `Custom` element with your class name.

`UserControlAutomationPeer` exists, but `UserControl` does not create it. To get one, override `OnCreateAutomationPeer`:

```csharp
using System.Windows.Automation.Peers;

protected override AutomationPeer OnCreateAutomationPeer() => new UserControlAutomationPeer(this);
```

### Source

- `src/RPF.PresentationFramework/UserControl.cs`
- `src/RPF.PresentationFramework/VisualStateManager.cs`
- `src/RPF.PresentationFramework/Automation/Peers/UserControlAutomationPeer.cs`

## See also

- [Custom controls](custom-controls.md)
- [ContentControl](content-control.md)
- [Fundamentals](../fundamentals/README.md)
