# XAML

[Docs](../README.md) > [Fundamentals](README.md) > XAML

**In one line:** XAML is a markup language that describes a user interface as a tree of elements.

XAML stands for Extensible Application Markup Language. It is based on XML. You use it to lay out a screen without writing every object by hand in C#.

## Create your first window

A window has two files. The XAML file describes what the window shows. The code-behind is the C# file that belongs to a XAML file. It holds the event handlers for that window or control.

`MainWindow.xaml`:

```xml
<Window x:Class="HelloApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Hello" Width="300" Height="160">
    <StackPanel Margin="16">
        <TextBlock x:Name="Greeting" Text="Press the button." />
        <Button Content="Say hello" Click="OnSayHello" />
    </StackPanel>
</Window>
```

`MainWindow.xaml.cs`:

```csharp
using System.Windows;

namespace HelloApp;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void OnSayHello(object sender, RoutedEventArgs e) => Greeting.Text = "Hello.";
}
```

> [!NOTE]
> **Call `InitializeComponent()` first.** This method in the constructor creates the objects described in the XAML.

> [!IMPORTANT]
> **Limit: not all WPF XAML works.** `Rectangle`, `Ellipse`, `ToggleButton`, `ListView`, `TreeView`, `DataGrid` and `Frame` are not on the `Portable` list. See [the list](#check-which-elements-the-portable-compiler-accepts).

The click handler keeps this first example small. In a real app, put application logic in a view model. Join it to the XAML with [data binding](../data/data-binding.md) and [commands](commands.md). Keep code-behind for work that only concerns the screen, such as moving focus.

## Write elements and attributes

An element is one object in your user interface, such as a button or a panel. You create it with a XAML tag or in C#. In XAML, `<Button />` creates a `Button`.

An attribute sets a property (`Content="Say hello"`) or names an event handler (`Click="OnSayHello"`). An event handler is a method that runs when an event happens.

Elements nest. The `StackPanel` above holds two children.

## Set a property with its own tag

Property element syntax is a tag that sets a property when a short string is not enough. The tag name is the type, a dot, then the property.

```xml
<Button>
    <Button.Content>
        <TextBlock Text="Say hello" FontWeight="Bold" />
    </Button.Content>
</Button>
```

Many elements have a content property. It is the property that receives whatever you put between the tags. For a `Button` it is `Content`, so you can leave out the `Button.Content` tags.

## Name your own types with namespaces

An `xmlns` line maps a prefix to a set of types. Declare it on the root element.

| Declaration | What it brings in |
| --- | --- |
| `xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"` | The controls, panels and brushes. |
| `xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"` | XAML language features such as `x:Name`. |
| `xmlns:local="clr-namespace:HelloApp"` | Your own C# namespace. |

Use a type from your own namespace with its prefix:

```xml
<local:TemperatureDial Level="0.5" />
```

## Name elements and classes with x: attributes

| Attribute | What it does |
| --- | --- |
| `x:Class` | Names the C# class that the XAML file and the code-behind build together. The class is `partial`. |
| `x:Name` | Gives an element a name that your C# can use, such as `Greeting`. |
| `x:Key` | Names a [resource](resources.md) so you can look it up. |

## Use markup extensions

A markup extension is a value in braces, such as `{Binding Name}`. It is worked out when the XAML loads, instead of being read as plain text.

| Extension | What it gives you | Example |
| --- | --- | --- |
| `{Binding}` | A [data binding](../data/data-binding.md). | `Text="{Binding Name}"` |
| `{StaticResource}` | A resource, looked up once. | `Background="{StaticResource Accent}"` |
| `{DynamicResource}` | A resource that updates when it changes. | `Background="{DynamicResource Accent}"` |
| `{TemplateBinding}` | A [template binding](templates.md#use-the-controls-own-values). | `Background="{TemplateBinding Background}"` |
| `{x:Static}` | A static field or property. | `Title="{x:Static local:AppText.WindowTitle}"` |
| `{x:Type}` | A `Type` object. | `TargetType="{x:Type Button}"` |
| `{x:Null}` | A null value. | `TargetNullValue={x:Null}` inside a binding |
| `x:Array` | A list of items written in XAML. | Run-time loading only. See the limits below. |

To write text that starts with a curly brace, put `{}` first, as in `Text="{}{0}"`.

## Know how text becomes a value

A type converter is a class that turns text in XAML into a value of another type, and back. It is how `Margin="8,4"` can become a `Thickness`.

A value serializer is a class that turns a value into text. `XamlWriter.Save` uses them when it writes objects out as XAML.

You rarely write either one. Both matter when you give your own type a text form. The `Portable` compiler uses its own fixed conversions for built-in properties.

## See how RPF turns XAML into C#

RPF compiles XAML when you build. The compiler reads each XAML file and writes a C# file from it. You never edit the generated files.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Xaml(["Your .xaml file"]):::view --> Compiler(["XAML compiler"]):::model
    Compiler --> Generated(["Generated C# file"]):::neutral
    Generated --> CSharp(["C# compiler"]):::model
    Code(["Your code-behind"]):::vm --> CSharp
    CSharp --> App(["Your app"]):::neutral
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

The generated C# creates objects with `new` and sets properties directly. A wrong name or value fails the build, with the file and line.

Which compiler runs depends on the backend.

| Backend | XAML compiler |
| --- | --- |
| `WindowsWpf` | Microsoft's compiler, the same as in WPF. |
| `Portable` | RPF's own compiler, which works on Windows, Linux and macOS. |

The SDK picks up `App.xaml` and every other `.xaml` file in your project. You do not list them yourself. To choose a backend, see [getting started](../getting-started/README.md).

### Change which XAML files build

These [MSBuild properties](../getting-started/project-options.md) apply to the `Portable` backend.

| Property | What it does when `false` | Default | Values |
| --- | --- | --- | --- |
| `EnableDefaultPageItems` | Stops adding every `.xaml` file as a page. | `true` | `true`, `false` |
| `EnableDefaultApplicationDefinition` | Stops using `App.xaml` as the application definition. | `true` | `true`, `false` |
| `EnableDefaultItems` | Does both of the above. | `true` | `true`, `false` |

You can also use a XAML file from outside your project folder. Set `Link` to give it a path inside your app. Your code and URIs use that path.

```xml
<ItemGroup>
  <Page Include="../Shared/Controls.xaml" Link="Themes/Controls.xaml" />
</ItemGroup>
```

## Load XAML at run time

`XamlReader` reads XAML text while the app runs and builds the objects. Use it for layouts that you do not know at build time. For every other screen, compiled XAML is the usual choice, because the build checks it.

```csharp
using System.Windows.Controls;
using System.Windows.Markup;

const string Markup = """
    <Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
            Content="Loaded at run time" />
    """;

var button = (Button)XamlReader.Parse(Markup);
```

`XamlReader.Load` takes a `Stream` or an `XmlReader`. Markup loaded this way cannot use `x:Class` or name event handlers. Connect events in C# after you load it.

Run-time loading finds types while the app runs. Trimming and Native AOT publishing can remove types that only the XAML text names.

This matters on the `WindowsWpf` backend. A `Portable` app cannot be published that way today. See [Native AOT and trimming](../platform/native-aot-and-trimming.md).

> [!WARNING]
> **Watch out: XAML can create any object.** Only load XAML from sources that you trust.

## Check which elements the portable compiler accepts

The `Portable` XAML compiler accepts a set list of elements and markup. It does not accept everything that WPF does. The `WindowsWpf` backend does not have this list.

These are the main elements in the default namespace:

| Group | Elements |
| --- | --- |
| App and screens | `Application`, `Window`, `Page`, `PageFunction`, `UserControl` |
| Layout | `Grid`, `RowDefinition`, `ColumnDefinition`, `StackPanel`, `DockPanel`, `WrapPanel`, `Canvas`, `UniformGrid`, `Border`, `Decorator`, `ScrollViewer`, `GridSplitter` |
| Controls | `Button`, `RepeatButton`, `CheckBox`, `RadioButton`, `Label`, `TextBlock`, `TextBox`, `PasswordBox`, `RichTextBox`, `Slider`, `ProgressBar`, `ScrollBar`, `Thumb`, `GroupBox`, `Expander`, `Separator`, `Image`, `MediaElement`, `WebBrowser`, `Viewport3D`, `ToolTip`, `Popup`, `Control`, `ContentControl`, `HeaderedContentControl` |
| Lists and menus | `ItemsControl`, `HeaderedItemsControl`, `ListBox`, `ListBoxItem`, `ComboBox`, `ComboBoxItem`, `TabControl`, `TabItem`, `Menu`, `MenuItem` |
| Looks and resources | `ResourceDictionary`, `Style`, `Setter`, `ControlTemplate`, `DataTemplate`, `ContentPresenter`, `ItemsPresenter`, `SolidColorBrush`, `LinearGradientBrush`, `GradientStop` |
| Documents | `FlowDocument`, `Paragraph`, `Run`, `Span`, `Bold`, `Italic`, `Underline`, `Hyperlink`, `LineBreak`, `Section`, `List`, `ListItem`, `Table`, `TableRowGroup`, `TableRow`, `TableCell` |

An element that the compiler does not know stops the build. The error has the code `RPF1001` and names the file, the line and the element, such as `Unsupported element 'DataGrid'.` Nothing is skipped silently. Create that object in C# instead.

```csharp
var grid = new DataGrid { ItemsSource = orders };
Root.Children.Add(grid);
```

Here `Root` is a panel that you named in XAML, and `orders` is your own list.

Elements from your own namespaces, such as custom controls, are accepted with their own properties.

## Work around compiler limits

These limits apply to compiled XAML on the `Portable` backend.

- Not every built-in property can be set as plain text. `WindowStartupLocation`, `ShutdownMode`, `FlowDirection` and `Cursor` are examples.
- The compiler connects only common events, such as `Click`, `Loaded`, `KeyDown` and `TextChanged`. Events such as `MouseDown` and `Closing` are not on the list.
- It supports `x:Class`, `x:Name`, `x:Key`, `x:DataType` and `x:TypeArguments`. Other `x:` attributes, such as `x:Uid`, are errors.
- It does not support `x:Array`, `EventTrigger` or `VisualStateManager` markup.
- It reads `{x:Null}` only in binding options.
- Resource keys must be text or `{x:Type ...}`, not `{x:Static ...}`.

When the compiler rejects something, you have two choices:

1. Create the object, set the property or add the handler in C#.
2. Load that part with `XamlReader`.

## Go deeper

The reference lists [`XamlReader` and `XamlWriter`](../reference/system-windows-markup-framework.md).

### How it works

The SDK passes `App.xaml` and your `Page` items to `RPF.Xaml.Compiler`. The compiler parses every page, then writes one `.g.cs` file for each `x:Class`. Dictionaries go into one registry file that maps each address to a factory.

`InitializeComponent()` runs once for each object. It works in this order for each element:

1. Create the object and call `BeginInit`.
2. Add its resources.
3. Set its attributes.
4. Add its children and call `EndInit`.

Some assignments wait until the whole tree exists. These are `StaticResource` attributes, bindings that use a resource, and `x:Bind` on the page. Templates become C# factories.

Each `x:Name` becomes an `internal` field and a name in the page's name scope. Each event attribute becomes a lambda that calls your method. The `App.xaml` class also gets a generated `Main`. It registers your windows and pages, so `StartupUri` and navigation can create them without reflection.

### Every option

The element table above lists the common names. The compiler also accepts these:

| Group | Accepted |
| --- | --- |
| Base and data | `FrameworkElement`, `AdornedElementPlaceholder`, `Validation`, `DataErrorValidationRule`, `ExceptionValidationRule` |
| Lists | `GroupItem`, `GroupStyle`, `StyleSelector`, `DataTemplateSelector`, `CollectionViewSource`, `CollectionViewGroup`, `PropertyGroupDescription` |
| Binding objects | `BindingGroup`, `MultiBinding`, `PriorityBinding` |
| Documents | `BlockUIContainer`, `InlineUIContainer` |
| Input | `FocusManager`, `KeyboardNavigation`, `ApplicationCommands`, `NavigationCommands`, `ComponentCommands`, `MediaCommands`, `EditingCommands` |
| 3D | The scene types in `SceneTypes.cs` |

Resources can be strings, colors, the three brush types above (`SolidColorBrush`, `ImageBrush`, `LinearGradientBrush`), `BitmapImage`, `DoubleAnimation`, styles, templates and objects of your own classes.

| Markup | Support |
| --- | --- |
| `{Binding}` | `Path`, `XPath`, `Mode`, `UpdateSourceTrigger`, `Delay`, `IsAsync`, `ElementName`, `RelativeSource`, `StringFormat`, `FallbackValue`, `TargetNullValue`, validation and notify options |
| `Source=`, `Converter=` in a binding | `{StaticResource}` only |
| `ConverterParameter=` | Plain text only |
| `{x:Bind}` | Needs `x:DataType`. See [compiled bindings](../data/compiled-bindings.md). |
| `x:TypeArguments` | Generic types. `PageFunction` requires it. |
| Your own markup extensions | Not accepted |

These events can be named in XAML:

| Group | Events |
| --- | --- |
| Lifetime | `Initialized`, `Loaded`, `Unloaded` |
| Input and focus | `Click`, `KeyDown`, `KeyUp`, `TextInput`, `GotFocus`, `LostFocus` |
| Values | `TextChanged`, `PasswordChanged`, `SelectionChanged`, `ValueChanged`, `Checked`, `Unchecked`, `Indeterminate`, `Selected`, `Unselected` |
| Open and close | `Opened`, `Closed`, `Expanded`, `Collapsed`, `DropDownOpened`, `DropDownClosed`, `SubmenuOpened`, `SubmenuClosed` |
| Drag | `DragStarted`, `DragDelta`, `DragCompleted` |
| Media and web | `MediaOpened`, `MediaEnded`, `MediaFailed`, `BufferingStarted`, `BufferingEnded`, `ScriptCommand`, `Navigating`, `Navigated`, `LoadCompleted` |

Built-in attached attributes are the `Grid` cell properties, `Canvas` offsets, `DockPanel.Dock`, `Panel.ZIndex`, `ScrollViewer` scroll settings and `TextSearch`. Also `InputMethod.InputScope`, and some `ToolTipService`, `KeyboardNavigation` and `FocusManager` settings. Attached properties from your own classes work with a `clr-namespace` prefix.

### Exceptions and edge cases

| Result | When |
| --- | --- |
| Build error `RPF1001` | Unknown element, attribute, value or namespace. |
| Build error `RPF0005` | The compiler file is missing from the SDK package. |
| Exception at run time | Text for a property of your own class cannot be converted. |
| `KeyNotFoundException` | A `StaticResource` in a dictionary, style or template is not in that dictionary. |

`Name` and `x:Name` cannot both be set on one object.

### Threading

`InitializeComponent()` creates elements, so call it on the UI thread.

### Performance

A compiled page parses no XML at run time. Text values for built-in properties become C# at build time. Text values for your own classes are converted at run time.

### Extend or replace it

- Set `EnableDefaultPageItems` or `EnableDefaultApplicationDefinition` to `false` to list files yourself.
- Use `Page Remove` or `Update` to change the selected files.
- Set `RPFCompilerPath` to use another compiler file.

### Differences from WPF

- The compiler writes C#. It produces no BAML.
- It needs the .NET 10 runtime to run, whatever your app targets.
- It accepts the fixed lists above, and fails the build for anything else.

### Source

- `src/RPF.Xaml.Compiler/Compiler.cs`
- `src/RPF.Xaml.Compiler/XamlTypes.cs`
- `src/RPF.Xaml.Compiler/AttributeEmitter.cs`
- `src/RPF.Xaml.Compiler/ResourceEmitter.cs`
- `src/RPF.Sdk/Sdk/Sdk.targets`

## See also

- [The application](application.md)
- [Resources](resources.md)
- [Data binding](../data/data-binding.md)
- [Controls](../controls/README.md)
