# Label

[Docs](../README.md) > [Controls](README.md) > Label

**In one line:** a `Label` is a caption with a keyboard shortcut that moves focus to another control.

## Show a label

```xml
<Label Content="Your name" />
```

> [!TIP]
> For plain text, use a **[TextBlock](text-block.md)**. It is the usual choice in WPF and does less work than a `Label`.

Use a `Label` when you need the shortcut to another control.

```xml
<TextBlock Text="Your total is shown below." />
```

## Label a text box

Put an underscore before the [access key](../fundamentals/focus-and-keyboard-navigation.md). Set `Target` to the control the label describes.

```xml
<StackPanel>
    <Label Content="_Name" Target="{Binding ElementName=NameBox}" />
    <TextBox x:Name="NameBox" />
</StackPanel>
```

Press Alt and N, and the focus moves to `NameBox`.

![A label that reads Name, with the N underlined, above a text box. An arrow marked Alt + N moves from the label to the focused text box.](../images/controls/label-access-key-focus.jpg)

## Write a real underscore

Type two underscores to show one.

```xml
<Label Content="file__name" />
```

## Show something other than text

`Content` can hold any element, such as a panel with an icon and text. Use [AccessText](access-text.md) to draw the access key inside your own content.

> [!IMPORTANT]
> **Limit: create `AccessText` in C#.** The portable XAML compiler does not accept it yet.

```xml
<StackPanel>
    <Label x:Name="SearchLabel" />
    <TextBox x:Name="SearchBox" />
</StackPanel>
```

```csharp
using System.Windows.Media.Imaging;

var content = new StackPanel { Orientation = Orientation.Horizontal };
content.Children.Add(new Image
{
    Source = new BitmapImage(new Uri("pack://application:,,,/Assets/search.png")),
    Width = 16,
});
content.Children.Add(new AccessText { Text = "_Search" });

SearchLabel.Content = content;
SearchLabel.Target = SearchBox;
```

The `pack://` address is a [pack URI](../fundamentals/resources.md). Add the picture as a [resource file](image.md) first.

## Properties you use most

| Property | What it does |
| --- | --- |
| `Content` | What the label shows. |
| `Target` | The control that gets focus from the access key. |
| `ContentTemplate` | The data template that draws `Content`. |
| `HorizontalContentAlignment` | Where the content sits inside the label. |

A label does not take focus itself.

## Observe the label reactively

This example copies the content of `TitleLabel`, a `Label` in your XAML, to the window title.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

IDisposable content = TitleLabel.ObserveContent()
    .Subscribe(value => Title = value?.ToString() ?? string.Empty);
Closed += (_, _) => content.Dispose();
```

`ObserveTarget()` watches the target.

## Go deeper

Type row: [`Label` in the reference](../reference/system-windows-controls.md#buttons-labels-and-simple-containers).

### How it works

`Label` is a [content control](content-control.md). The default Aero2 template is a `Border` around a `ContentPresenter` with `RecognizesAccessKey` set to `true`. It has no named template parts that code looks for, and no visual states. A disabled label draws in gray text.

The access key works in these steps:

1. The presenter draws the text with an `AccessText`, which registers the key.
2. When the user presses the key, `Label` handles `AccessKeyManager.AccessKeyPressed`.
3. It names `Target` as the element to act on.
4. That element runs `OnAccessKey`. The base method moves focus to it.

A handler earlier in the route that marks the event handled, or sets its own target, wins.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `Target` | `UIElement` | `null` | Gets the access key. |
| `Focusable` | `bool` | `false` | `Label` changes the inherited default. |
| `Padding` | `Thickness` | `5` | Set by the Aero2 style. |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `Target` is `null` | The access key does nothing. |
| `Target` is disabled | The access key does not reach it. |

The automation peer reports the control type `Text`. Its name is `AutomationProperties.Name`, and otherwise the text of `Content`.

### Differences from WPF

- Setting `Target` does not name the target for screen readers. In WPF, the label also becomes the target's accessible label.

> [!TIP]
> **Link the label for screen readers.** Call `AutomationProperties.SetLabeledBy(NameBox, NameLabel)`, so that a screen reader reads the label with the box.

### Source

- `src/RPF.PresentationFramework/Label.cs`
- `src/RPF.PresentationFramework/Label.AccessKey.cs`
- `src/RPF.PresentationFramework/Label.Parity.cs`
- `src/RPF.PresentationCore/Input/AccessKeyManager.cs`

## See also

- [AccessText](access-text.md)
- [TextBox](text-box.md)
