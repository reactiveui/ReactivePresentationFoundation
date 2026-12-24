# ContentControl

[Docs](../README.md) > [Controls](README.md) > ContentControl

**In one line:** a content control shows one piece of content, such as text, an element or your data.

`ContentControl` is the class. `Button`, `Label`, `Window` and many other controls are content controls. Knowing how content works helps with all of them.

## Show text or an element

```xml
<Button Content="Save" />

<Button>
    <StackPanel Orientation="Horizontal">
        <Image Source="save.png" Width="16" />
        <TextBlock Text=" Save" />
    </StackPanel>
</Button>
```

An element you write inside the tags becomes the `Content`.

> [!NOTE]
> There can be **only one** content element. Use a panel to group several.

> [!WARNING]
> **Watch out: one element, one parent.** An element that already sits inside another cannot also be your `Content`. It throws `InvalidOperationException`. Create a second element instead.

## Show your own data

`Content` accepts any object. Set `ContentTemplate` to choose how to show it.

```xml
<ContentControl Content="{Binding CurrentCustomer}">
    <ContentControl.ContentTemplate>
        <DataTemplate>
            <TextBlock Text="{Binding Name}" FontWeight="Bold" />
        </DataTemplate>
    </ContentControl.ContentTemplate>
</ContentControl>
```

Without a template, RPF shows the text from `ToString()`. See [data templates](../data/data-templates.md).

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    set{"Is ContentTemplate set?"}:::neutral
    selector{"Does ContentTemplateSelector<br/>return a template?"}:::neutral
    element{"Is Content an element?"}:::neutral
    resource{"Is there a DataTemplate resource<br/>for its type?"}:::neutral
    chosen(["Draw Content with that template"]):::view
    itself(["Show the element itself"]):::neutral
    text(["Show Content as text"]):::neutral
    set -->|"yes"| chosen
    set -->|"no"| selector
    selector -->|"yes"| chosen
    selector -->|"no"| element
    element -->|"yes"| itself
    element -->|"no"| resource
    resource -->|"yes"| chosen
    resource -->|"no"| text
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Pick a template from the type of data

A `DataTemplate` with a `DataType` in resources applies to every object of that type. Change `CurrentPage` and the view changes with it.

```xml
<Window.Resources>
    <DataTemplate DataType="{x:Type local:SettingsModel}">
        <local:SettingsView />
    </DataTemplate>
</Window.Resources>

<ContentControl Content="{Binding CurrentPage}" />
```

## Format a number or date

```xml
<Label Content="{Binding Total}" ContentStringFormat="C2" />
```

> [!TIP]
> For plain text that only shows a value, a **`TextBlock`** is the lighter and more usual choice.

```xml
<TextBlock Text="{Binding Total, StringFormat=C2}" />
```

## Most used members

| Member | What it does |
| --- | --- |
| `Content` | What to show. |
| `ContentTemplate` | How to draw the data. |
| `ContentTemplateSelector` | Code that picks a template. |
| `ContentStringFormat` | Format for text and numbers. |
| `HasContent` | Whether content is set. |

## Observe it reactively

This example writes the type name of the content each time it changes.

```csharp
using ReactiveUI.Primitives;

var subscription = pageHost.ObserveContent()
    .Subscribe(static page => Console.WriteLine(page?.GetType().Name));
```

## Show content in your own template

In a control template, put a `ContentPresenter` where the content belongs.

```xml
<ControlTemplate TargetType="Button">
    <Border Background="{TemplateBinding Background}" Padding="8">
        <ContentPresenter />
    </Border>
</ControlTemplate>
```

See [`TemplateBinding`](../fundamentals/templates.md).

## Go deeper

`ContentControl` derives from `Control`. See the [`ContentControl` and `ContentPresenter`](../reference/system-windows-controls.md#base-classes-and-templates) reference rows.

### How it works

#### How a presenter picks a view

A `ContentPresenter` takes the first rule that matches.

1. `ContentTemplate`.
2. The result of `ContentTemplateSelector`.
3. The element itself, if the content is a `UIElement`. Data templates never apply to elements.
4. A `DataTemplate` resource for the type or a base type, but not `object`.
5. A resource whose key is the type itself.
6. For a string with `_` and `RecognizesAccessKey`, an [`AccessText`](access-text.md).
7. A `TextBlock`, with the string or the text of the value.

A control with no template shows the content itself, with the same rules, inside its `Padding`. New content of the same data type keeps the chosen data template or text view. This does not apply with a selector.

#### Text formatting

A `ContentStringFormat` without braces, such as `C2`, formats the whole value. A format that fails is ignored and the plain text shows. A string is formatted with the current culture. Other values use the element's `Language`, which is `en-US` unless set.

#### Events and hooks

The type adds no events. It calls `OnContentChanged`, `OnContentTemplateChanged`, `OnContentTemplateSelectorChanged` and `OnContentStringFormatChanged`. Call `base.OnContentChanged`, because it moves the content in the logical tree.

#### Measure and arrange

Without a template, the content gets the space minus `Padding`. The control asks for the content size plus `Padding`. With a template, the template decides.

### Every option

| Property | Type | Default |
| --- | --- | --- |
| `Content` | `object` | `null` |
| `ContentTemplate` | `DataTemplate?` | `null` |
| `ContentTemplateSelector` | `DataTemplateSelector?` | `null` |
| `ContentStringFormat` | `string?` | `null` |
| `HasContent` | `bool`, read-only | `false` |
| `HorizontalContentAlignment` | `HorizontalAlignment` | `Left` |
| `VerticalContentAlignment` | `VerticalAlignment` | `Top` |

`ContentPresenter` adds `ContentSource` (default `Content`) and `RecognizesAccessKey` (default `false`). A theme style can change the alignments, as the button styles do.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| A second child added by XAML or `AddChild` | `InvalidOperationException` |
| `Content` set to `null` | `HasContent` is `false` and nothing shows. |

### Extend or replace it

Derive from `ContentControl`, or override `ContentPresenter.ChooseTemplate`. Use the `[ContentProperty]` attribute to name another property that XAML fills.

#### Template

The Aero2 `ContentControl` template is one `ContentPresenter`. There are no template parts. A presenter with no local `Content` copies `Content`, the template, the selector and the string format from its control. `ContentSource="Header"` copies the header set instead.

### Source

- `src/RPF.PresentationFramework/ContentControl.cs`
- `src/RPF.PresentationFramework/ContentPresenter.cs`
- `src/RPF.PresentationFramework/ContentPresenter.DefaultTemplates.cs`
- `src/RPF.PresentationFramework/ContentControl.Markup.cs`

## See also

- [UserControl](user-control.md)
- [Custom controls](custom-controls.md)
