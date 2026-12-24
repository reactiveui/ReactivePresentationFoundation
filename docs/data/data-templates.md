# Data templates

[Docs](../README.md) > [Data](README.md) > Data templates

**In one line:** a data template sets how each data object looks, such as one row of a list.

A data template is a description of how to show one data object. A list uses it to draw each item. Without one, a list shows only the text from `ToString()`.

## Design each row

Set `ItemTemplate` on a list. Inside the template, the [data context](data-binding.md#give-elements-their-data-with-the-data-context) is one item.

```xml
<ListBox ItemsSource="{Binding People}">
  <ListBox.ItemTemplate>
    <DataTemplate>
      <StackPanel Orientation="Horizontal">
        <TextBlock Text="{Binding Name}" Width="120" />
        <TextBlock Text="{Binding Age, StringFormat='Age {0}'}" />
      </StackPanel>
    </DataTemplate>
  </ListBox.ItemTemplate>
</ListBox>
```

![A Person object with Name Ada and Age 36 passes through a DataTemplate with two bindings. It becomes a row in a ListBox that reads Ada, Age 36.](../images/data/data-template-row.jpg)

> [!NOTE]
> **A template has one root element.** Put several elements inside a panel, such as a `StackPanel`.

## Reuse a template

Store the template as a resource. Then use it in more than one place.

```xml
<Window.Resources>
  <DataTemplate x:Key="PersonRow">
    <TextBlock Text="{Binding Name}" />
  </DataTemplate>
</Window.Resources>

<ListBox ItemsSource="{Binding People}" ItemTemplate="{StaticResource PersonRow}" />
<ContentControl Content="{Binding SelectedPerson}" ContentTemplate="{StaticResource PersonRow}" />
```

`ContentControl` is a [content control](../controls/content-control.md). It uses `ContentTemplate` in the same way.

## Pick a template by type with DataType

A template with `DataType` and no key applies to every object of that type in its scope. You do not set `ItemTemplate`.

```xml
<Window.Resources>
  <DataTemplate DataType="{x:Type local:Book}">
    <TextBlock Text="{Binding Title}" />
  </DataTemplate>
  <DataTemplate DataType="{x:Type local:Film}">
    <TextBlock Text="{Binding Name}" FontStyle="Italic" />
  </DataTemplate>
</Window.Resources>

<ListBox ItemsSource="{Binding Library}" />
```

A list that mixes books and films now shows each one correctly. `xmlns:local="clr-namespace:MyApp"` on the root element maps your namespace.

## Change the look when data changes

Use a style with a [data trigger](../fundamentals/styles-and-triggers.md) inside the template. Here the text turns gray when `IsDone` is `true`.

> [!IMPORTANT]
> **Limit: no `DataTemplate.Triggers` in portable XAML.** Use a style with triggers inside the template, as shown here.

```xml
<DataTemplate>
  <TextBlock Text="{Binding Title}">
    <TextBlock.Style>
      <Style TargetType="TextBlock">
        <Style.Triggers>
          <DataTrigger Binding="{Binding IsDone}" Value="True">
            <Setter Property="Foreground" Value="Gray" />
          </DataTrigger>
        </Style.Triggers>
      </Style>
    </TextBlock.Style>
  </TextBlock>
</DataTemplate>
```

## Go deeper

See `DataTemplate` and `HierarchicalDataTemplate` in the [framework reference](../reference/system-windows-framework.md), and `DataTemplateSelector` in the [controls reference](../reference/system-windows-controls.md).

### How it works

A `ContentPresenter` shows one object. It picks a template in this order:

1. `ContentTemplate`.
2. The template that `ContentTemplateSelector` returns.
3. For an element, the element itself. A data template never applies to an element.
4. A `DataType` template for the object's class. RPF then tries each base class. It does not search interfaces.
5. A resource whose key is the object's exact `Type`.
6. A built-in text template.

The built-in template shows a `TextBlock`. It uses `ContentStringFormat`, or `ToString()` with the element's language. A string with an `_` becomes access text where the presenter recognizes access keys.

When the content changes, the presenter keeps its template if the type is the same and no selector is set. With a selector, it chooses again.

Inside the template, the data context of the built elements is the object.

### Every option

| Member | Type and default | Effect |
|---|---|---|
| `DataTemplate.DataType` | `object`, `null` | The type the template applies to. |
| `DataTemplate.Factory` | `Func<object, FrameworkElement>`, `null` | Builds the visual with a method. Portable only. |
| `ItemsControl.ItemTemplate` | `DataTemplate`, `null` | The template for every item. |
| `ItemsControl.ItemTemplateSelector` | `DataTemplateSelector`, `null` | Picks a template for each item. |
| `ContentControl.ContentTemplate` | `DataTemplate`, `null` | The template for one object. |
| `HierarchicalDataTemplate.ItemsSource` | `BindingBase`, `null` | Finds the children. |
| `HierarchicalDataTemplate.ItemTemplate` | `DataTemplate`, `null` | A different template for the next level. |

`HierarchicalDataTemplate` also sets `ItemContainerStyle`, `ItemStringFormat`, `ItemBindingGroup` and `AlternationCount` for the next level.

### Exceptions and edge cases

| Situation | Result |
|---|---|
| Set `DisplayMemberPath` with `ItemTemplate` or `ItemTemplateSelector` | `InvalidOperationException` |
| Change a template after it was used | `InvalidOperationException` |
| `Factory` returns `null` | `InvalidOperationException` |
| `Factory` returns an element that already has a parent | `InvalidOperationException` |
| Use a data template on a control other than a `ContentPresenter` | `ArgumentException` |
| A selector returns `null` | The next choice in the list above |

### Threading

Create and apply templates on the UI thread.

### Performance

Each shown item builds its own elements. A [virtualizing](../controls/virtualization.md) list builds them only for the rows on screen. Keep a row template small.

### Extend or replace it

A `DataTemplateSelector` picks a template for each item. Use it when the choice depends on a value, not only on the type. When the type decides, [`DataType` templates](#pick-a-template-by-type-with-datatype) are simpler and need no code.

```csharp
using System.Windows;
using System.Windows.Controls;

public sealed class TaskTemplateSelector : DataTemplateSelector
{
    public DataTemplate? Urgent { get; set; }

    public DataTemplate? Normal { get; set; }

    public override DataTemplate SelectTemplate(object item, DependencyObject container) =>
        item is TaskItem { IsUrgent: true } ? Urgent! : Normal!;
}
```

```xml
<Window.Resources>
  <DataTemplate x:Key="UrgentTask">
    <TextBlock Text="{Binding Title}" FontWeight="Bold" />
  </DataTemplate>
  <DataTemplate x:Key="NormalTask">
    <TextBlock Text="{Binding Title}" />
  </DataTemplate>
</Window.Resources>

<ListBox x:Name="TaskList" ItemsSource="{Binding Tasks}" />
```

Create the selector in the window's constructor:

```csharp
InitializeComponent();
TaskList.ItemTemplateSelector = new TaskTemplateSelector
{
    Urgent = (DataTemplate)FindResource("UrgentTask"),
    Normal = (DataTemplate)FindResource("NormalTask"),
};
```

> [!WARNING]
> **Watch out: the selector does not watch your data.** It runs when the row is built, not when `IsUrgent` changes. Use a data trigger for values that change.

On the `Portable` backend, you can give `DataTemplate.Factory` a method that builds each row. Microsoft's WPF does not have it. See [build a template with a method](../reactive/portable-only-api.md#build-a-template-with-a-method).

A `HierarchicalDataTemplate` is a data template that also says where to find the children of an item. A `TreeView`, a control that shows items as a tree, uses it to build each level.

This code builds the template in C#, so it works in every build. It uses a [`FrameworkElementFactory`](../fundamentals/templates.md).

`FrameworkElementFactory` is an older way to build templates. If your app only uses Microsoft's WPF, write the template in XAML instead. Portable builds cannot do that yet, so use this code there.

```csharp
var text = new FrameworkElementFactory(typeof(TextBlock));
text.SetBinding(TextBlock.TextProperty, new Binding(nameof(Folder.Name)));

FolderTree.ItemTemplate = new HierarchicalDataTemplate
{
    ItemsSource = new Binding(nameof(Folder.Children)),
    VisualTree = text,
};
FolderTree.ItemsSource = folders;
```

Each level uses the same template, so folders can nest to any depth.

`DisplayMemberPath` on a `TreeView` applies to the first level only. Use a template for the levels below.

### Differences from WPF

These apply to portable builds:

- `HierarchicalDataTemplate` cannot be written in XAML. Create it in C#.
- `DataTemplate.Triggers` cannot be written in XAML. Use a style with triggers inside the template.
- You cannot set your own property, such as `Urgent`, to `{StaticResource ...}` in XAML. Set it in C#.

### Source

- `src/RPF.PresentationFramework/ContentPresenter.DefaultTemplates.cs`
- `src/RPF.PresentationFramework/ContentControl.TemplateSelection.cs`
- `src/RPF.PresentationFramework/DataTemplate.cs`


## See also

- [Collections](collections.md)
- [Templates](../fundamentals/templates.md)
- [Styles and triggers](../fundamentals/styles-and-triggers.md)
- [Tree view](../controls/tree-view.md)
