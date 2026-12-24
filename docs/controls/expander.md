# Expander

[Docs](../README.md) > [Controls](README.md) > Expander

**In one line:** an `Expander` shows a header that the user clicks to open or close its content.

Use it to hide options that most people do not need.

## Show a closed section

```xml
<Expander Header="Advanced options">
    <StackPanel>
        <CheckBox Content="Keep a log" />
        <CheckBox Content="Check for updates" />
    </StackPanel>
</Expander>
```

![Two expanders titled Advanced options. The collapsed one shows only its header with a down arrow, and the expanded one has an up arrow and two check boxes below.](../images/controls/expander-collapsed-and-expanded.jpg)

## Open it from the start

```xml
<Expander Header="Details" IsExpanded="True">
```

## Open in another direction

```xml
<Expander Header="Tools" ExpandDirection="Right">
```

`ExpandDirection` is `Down` (default), `Up`, `Left` or `Right`.

## Respond when it opens

An `Expander` raises the routed events `Expanded` and `Collapsed`.

```xml
<Expander Header="History" Expanded="OnHistoryExpanded" />
```

```csharp
private async void OnHistoryExpanded(object sender, RoutedEventArgs e)
{
    try
    {
        historyList.ItemsSource = await historyStore.LoadAsync(CancellationToken.None);
    }
    catch (IOException error)
    {
        statusText.Text = error.Message;
    }
}
```

The `await` keeps the window responsive while the data loads.

## Most used members

| Member | What it does |
| --- | --- |
| `Header` | The text or element shown at the top. |
| `IsExpanded` | Whether the content shows. |
| `ExpandDirection` | Where the content opens. |
| `Expanded`, `Collapsed` | Raised when the state changes. |

## Observe it reactively

This example writes whether the expander is open each time that changes.

```csharp
using ReactiveUI.Primitives;

var subscription = history.ObserveIsExpanded()
    .Subscribe(static isOpen => Console.WriteLine(isOpen));
```

`ObserveExpanded()` reports only when the expander opens.

## Go deeper

[`Expander`](../reference/system-windows-controls.md) derives from [`HeaderedContentControl`](headered-controls.md).

### How it works

The default Aero2 template is a `Border` around a `DockPanel`. It holds two parts:

| Template element | Type | Job |
| --- | --- | --- |
| `HeaderSite` | `ToggleButton` | Shows the header. Its `IsChecked` binds two-way to `IsExpanded`. |
| `ExpandSite` | `ContentPresenter` | Shows the content. It is collapsed until `IsExpanded` is `true`. |

Triggers move the two parts for `ExpandDirection` and give the button an arrow that turns. The template has no visual states and no open or close animation.

The code looks up `HeaderSite` only. It uses that button for keyboard focus and UI Automation.

### Events in order

A change of `IsExpanded` does two things, in this order:

1. UI Automation gets the new expand or collapse state.
2. `Expanded` or `Collapsed` is raised. Both bubble. `OnExpanded()` and `OnCollapsed()` raise them.

This happens for every change, whether the user, your code or a binding makes it.

### Every option

| Property | Type | Default | Effect |
| --- | --- | --- | --- |
| `IsExpanded` | `bool` | `false` | Shows the content. It binds two-way by default. Page history does not restore it. |
| `ExpandDirection` | `ExpandDirection` | `Down` | Binds two-way by default. |
| `IsTabStop` | `bool` | `false` | Tab stops on the header button instead. |

A value outside the `ExpandDirection` enum throws `ArgumentException`.

### Keyboard and automation

The header button takes focus, so Space and Enter work as on any [ToggleButton](toggle-button.md). The automation control type is `Group`. It offers the expand and collapse pattern. `Expand()` and `Collapse()` throw `ElementNotEnabledException` when the expander is disabled.

### Extend or replace it

A new template needs a `ToggleButton` named `HeaderSite` for the focus and automation features. Bind its `IsChecked` to `IsExpanded`, and hide your content while it is `false`.

### Source

- `src/RPF.PresentationFramework/Expander.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/ExpanderStyles.cs`
- `src/RPF.PresentationFramework/Automation/Peers/ExpanderAutomationPeer.cs`

## See also

- [GroupBox](group-box.md)
- [TabControl](tab-control.md)
