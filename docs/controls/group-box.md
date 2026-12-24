# GroupBox

[Docs](../README.md) > [Controls](README.md) > GroupBox

**In one line:** a `GroupBox` draws a box with a title around a set of related controls.

It is a normal choice for desktop forms. For a lighter look, use a bold `TextBlock` as a heading and leave space between groups.

## Group related controls

```xml
<GroupBox Header="Delivery">
    <StackPanel>
        <RadioButton Content="Pick up" IsChecked="True" />
        <RadioButton Content="Post" />
    </StackPanel>
</GroupBox>
```

![A group box with the header Delivery set into the top of its border. Inside are two radio buttons, Pick up (selected) and Post.](../images/controls/group-box-parts.jpg)

> [!NOTE]
> A `GroupBox` holds **one child**, so put a panel inside it.

## Use more than text as the title

```xml
<GroupBox>
    <GroupBox.Header>
        <CheckBox Content="Send a receipt" x:Name="SendReceipt" />
    </GroupBox.Header>
    <TextBox IsEnabled="{Binding IsChecked, ElementName=SendReceipt}" />
</GroupBox>
```

The binding enables the text box only when the check box is checked. See [data binding](../data/data-binding.md).

## Most used members

| Member | What it does |
| --- | --- |
| `Header` | The title. |
| `HeaderTemplate` | A data template for a title that is data. |
| `Content` | The element inside the box. |

## Observe it reactively

This example writes the title each time it changes.

```csharp
using ReactiveUI.Primitives;

var subscription = deliveryGroup.ObserveHeader()
    .Subscribe(static header => Console.WriteLine(header));
```

## Go deeper

[`GroupBox`](../reference/system-windows-controls.md) derives from [`HeaderedContentControl`](headered-controls.md). It adds no properties or events.

### How it works

The Aero2 template is a `Grid` with the header at the top and the content below. A converter masks the border so that a gap shows behind the header. The template finds the header by the name `Header`. Keep that name if you copy the template.

The theme sets `BorderThickness` to `1` and a light gray `BorderBrush`. `Padding` becomes the margin of the content.

### Focus and access keys

- `Focusable` is `false`.
- An access key in the header, such as `_Delivery`, moves focus to the first element inside the box.
- UI Automation sees a `Group`. Its name is the automation name, or else the text of the header.

### Source

- `src/RPF.PresentationFramework/GroupBox.cs`
- `src/RPF.PresentationFramework/GroupBox.AccessKey.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/GroupBoxStyles.cs`

## See also

- [Expander](expander.md), for a group the user can close
- [Border](border.md)
