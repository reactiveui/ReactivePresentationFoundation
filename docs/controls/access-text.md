# AccessText

[Docs](../README.md) > [Controls](README.md) > AccessText

**In one line:** `AccessText` shows text with an [access key](../fundamentals/focus-and-keyboard-navigation.md), so Alt and a letter work.

You often do not need this element. [Button](button.md), [Label](label.md) and menu items already understand an underscore in their text. Use `AccessText` when you build the content yourself.

> [!IMPORTANT]
> **Limit: create `AccessText` in C#.** The portable XAML compiler does not accept it yet.

## Show text with an access key

Declare the button in XAML and build its content in C#.

```xml
<Button x:Name="PrintButton" />
```

```csharp
using System.Windows.Media.Imaging;

var content = new StackPanel { Orientation = Orientation.Horizontal };
content.Children.Add(new Image
{
    Source = new BitmapImage(new Uri("pack://application:,,,/Assets/print.png")),
    Width = 16,
});

var text = new AccessText { Text = "_Print", Margin = new Thickness(4, 0, 0, 0) };
content.Children.Add(text);
PrintButton.Content = content;
```

Alt and P now press the button. The letter alone also works when the focus is on something that does not accept typing.

![A button with a printer icon and the label "Print", with the letter P underlined. A callout says Alt + P presses it.](../images/controls/access-text-underlined-key.jpg)

The image uses a [pack URI](../fundamentals/resources.md) (`pack://...`).

## Show a real underscore

Type two underscores.

```csharp
var fileName = new AccessText { Text = "my__file" };
```

## Find the access key in code

```csharp
char key = text.AccessKey;
```

## Properties you use most

| Property | What it does |
| --- | --- |
| `Text` | The text, including the underscore. |
| `AccessKey` | The access key. Read-only. |
| `TextWrapping`, `TextTrimming` | The same as on a [TextBlock](text-block.md). |
| `Foreground`, `FontSize`, `FontWeight` | The type style. |

## Observe the text reactively

This example puts the text in the window title each time it changes.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

IDisposable changes = text.ObserveText()
    .Subscribe(value => Title = value);
Closed += (_, _) => changes.Dispose();
```

## Go deeper

`AccessText` derives from `FrameworkElement`. It draws through a private `TextBlock` child. See the [`AccessText`](../reference/system-windows-controls.md#text-and-spelling) reference row.

### How it works

1. Setting `Text` puts the string in one `Run` inside the private `TextBlock`.
2. The first single underscore marks the next text element as the key. A surrogate pair counts as one.
3. Each double underscore becomes one underscore.
4. The key is registered with `AccessKeyManager`, which ignores letter case.
5. A new `Text` removes the old registration and adds the new one.

The key is underlined only while keyboard cues show: after Alt, or when the system setting asks for cues. `ContentPresenter` creates an `AccessText` itself when `RecognizesAccessKey` is `true` and a string has an underscore.

#### How a key finds its target

The key press is offered to elements in the same scope, normally the window. Typing the letter without Alt also works when nothing else uses the key. Only enabled and visible targets count. When several match, each press moves focus to the next one without activating it.

### Every option

| Property | Type | Default |
| --- | --- | --- |
| `Text` | `string` | `""` |
| `AccessKey` | `char`, read-only | `'\0'` when there is no key |
| `TextWrapping` | `TextWrapping` | `NoWrap` |
| `TextTrimming` | `TextTrimming` | `None` |
| `TextDecorations`, `TextEffects` | collections | empty, one per element |

It also has `Background`, `Foreground`, the font properties, `LineHeight`, `LineStackingStrategy`, `TextAlignment` and `BaselineOffset`.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| Text ends with a single underscore | No key. The underscore shows. |
| A character outside the 16-bit range is the key | `AccessKey` returns only its first UTF-16 half. |
| `AccessKeyManager.Register` with more than one character | `ArgumentException` |

### Extend or replace it

`MeasureOverride` and `ArrangeOverride` are sealed. Set `CoreCompatibilityPreferences.IsAltKeyRequiredInAccessKeyDefaultScope` to `true` early in startup to require Alt in windows.

### Source

- `src/RPF.PresentationFramework/AccessText.cs`
- `src/RPF.PresentationFramework/TextBlock.AccessText.cs`
- `src/RPF.PresentationCore/Input/AccessKeyManager.cs`

## See also

- [Label](label.md)
- [Button](button.md)
