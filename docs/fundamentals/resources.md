# Resources

[Docs](../README.md) > [Fundamentals](README.md) > Resources

**In one line:** a resource is an object stored under a key so that many elements can share it.

Brushes, styles and templates are the usual ones. Change the definition and every use follows.

## Define and use a resource

Put resources in the `Resources` property of an element. Give each one an `x:Key`, which is its name.

```xml
<Window.Resources>
    <SolidColorBrush x:Key="Accent" Color="#FF2D7D9A" />
</Window.Resources>

<Button Background="{StaticResource Accent}" Content="Save" />
```

`Resources` is a `ResourceDictionary`, a collection of objects stored under keys.

## Know where RPF looks

A resource lookup starts at the element that asks, then climbs.

1. The element's own `Resources`.
2. Each parent element, up to the window.
3. The application resources in `App.xaml`.
4. The values of the system, such as system colors.

The first match wins. A resource on a `Grid` is therefore visible to the `Grid` and its children.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Element(["The element's Resources"]):::view --> Parents(["Each parent, up to the window"]):::view
    Parents --> App(["Application resources"]):::vm
    App --> System(["Theme and system values"]):::model
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

## Choose static or dynamic

| Markup | When it is looked up | Changes later |
| --- | --- | --- |
| `{StaticResource Accent}` | Once, when the object is built. | No. |
| `{DynamicResource Accent}` | Each time the resource changes. | Yes. |

Use `StaticResource` by default. Use `DynamicResource` for values that can change while the app runs, such as theme colors.

> [!WARNING]
> **Watch out: define a `StaticResource` first.** It must be defined before the line that uses it. An element cannot use its own `Resources` in its own attributes, because XAML reads the attributes first. Use `DynamicResource` there. A `DynamicResource` with no match shows the property's default value until one appears.

## Change a resource at run time

```csharp
Resources["Accent"] = new SolidColorBrush(Colors.DarkRed);
```

Elements that use `DynamicResource` update. Elements that use `StaticResource` keep the old brush.

To link a property to a resource from C#:

```csharp
saveButton.SetResourceReference(Control.BackgroundProperty, "Accent");
```

To read a resource:

```csharp
var brush = (Brush)saveButton.FindResource("Accent");
var found = saveButton.TryFindResource("Accent") as Brush;
```

`FindResource` throws when the key is missing. `TryFindResource` returns `null`.

## Use system colors

System keys resolve to colors and sizes from the operating system.

> [!IMPORTANT]
> **Limit: set system keys in C#.** In `Portable` XAML, a resource key must be text or `{x:Type ...}`. Keys such as `{x:Static SystemColors.WindowBrushKey}` do not work there.

```csharp
panel.SetResourceReference(Panel.BackgroundProperty, SystemColors.WindowBrushKey);
```

See [themes](themes.md).

## Split resources into files

A merged dictionary is a dictionary that another dictionary includes. Put shared brushes and styles in their own file.

`Themes/Colors.xaml`:

```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <SolidColorBrush x:Key="Accent" Color="#FF2D7D9A" />
</ResourceDictionary>
```

`App.xaml`:

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source="Themes/Colors.xaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

Entries in the dictionary itself beat merged ones. Among merged dictionaries, the one added last wins.

## Give a type a default

A [style](styles-and-triggers.md) with no `x:Key` is stored under its type. It therefore applies to every element of that type within reach.

> [!IMPORTANT]
> **Limit: create other kinds of resource in C#.** The portable XAML compiler does not accept every kind of object as a resource yet. Add one with `Resources[key] = value`.

## Name a file inside your app

A resource file is a file, such as an image, built into your application. It is not the same as a resource under a key.

A pack URI is an address that names a file packed inside your application. It looks like this:

```csharp
var address = new Uri("pack://application:,,,/Assets/photo.png");
```

See [images and bitmaps](../graphics/images-and-bitmaps.md) to add a picture and show it.

## Go deeper

The types on this page are listed in the [framework reference](../reference/system-windows-framework.md).

### How it works

`FindResource` walks from the element toward the root. At each element it checks these places in order:

1. The element's `Resources`.
2. The resources of the element's style.
3. The resources of its theme style.
4. The resources of its template.

It then moves to the next element. The logical parent wins over the visual parent.

After the tree, RPF checks `Application.Resources`, then the theme dictionaries, then the system resource keys. An implicit style lookup stops after the application. So a theme style is never taken for your implicit style.

`InheritanceBehavior` on an element can end the walk early. It can also skip the application resources.

A `ResourceDictionary` checks its own entries first. It then checks `MergedDictionaries` from last to first. A dictionary that includes itself throws.

A compiled XAML file registers each dictionary with `ResourceDictionary.RegisterSource`. Setting `Source` then runs the registered factory. It does not parse XAML. A URI that no factory matches is loaded from a package or a local file.

`DynamicResource` stores a reference in the property. RPF resolves it again when a dictionary changes or the element moves.

### When a static resource is looked up

| Where you write it | Where RPF looks | When |
| --- | --- | --- |
| An attribute on an element in a page | The full walk above | At the end of `InitializeComponent()` |
| An attribute that uses a key from its own element's `Resources` | The full walk, starting at the parent. For the root of a page, the application and then the theme | At the end of `InitializeComponent()` |
| Inside a style, template or dictionary in compiled XAML | That one dictionary and its merged ones | When the entry is built |
| Markup read by `XamlReader` | Enclosing dictionaries, then the application, then the theme | While loading |

> [!WARNING]
> **Watch out: compiled styles and templates do not see `App.xaml`.** A `StaticResource` inside them, including `BasedOn`, reads only the local dictionary. A missing key throws `KeyNotFoundException`.

Use `DynamicResource` in the setter or template instead. `BasedOn` cannot be dynamic. For it, merge the file that holds the base style into the same dictionary.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `Source` | `Uri?` | `null` | Replaces the content with the dictionary at this address. |
| `MergedDictionaries` | collection | Empty | Included dictionaries. |
| `Keys`, `Values`, `Count` | | | Cover local entries only, not merged ones. |
| `Contains`, `ContainsKey`, `TryGetValue` | `bool` | | Search local and merged entries. |
| `IsReadOnly` | `bool` | `false` | `true` for dictionaries of sealed styles and templates. |
| `RegisterSource` | static method | | Maps an address to a factory that builds a dictionary. |
| `InvalidatesImplicitDataTemplateResources` | `bool` | `false` | Present for WPF compatibility. |

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `ResourceReferenceKeyNotFoundException` | `FindResource` finds no entry. |
| `KeyNotFoundException` | The indexer, such as `Resources["Accent"]`, finds no entry. |
| `ArgumentNullException` | The key is `null`. |
| `InvalidOperationException` | You change a read-only dictionary, or dictionaries or sources form a cycle. |

A key stored with the value `null` counts as found. `TryFindResource` returns `null` for it and for a missing key.

### Threading

A lookup from an element needs that element's thread. A dictionary protects its own entries with a lock. Theme dictionaries are shared by every thread, and RPF freezes their brushes.

### Performance

RPF caches the implicit style that each element selected. A dictionary change or a new parent ends the cache. A `StaticResource` costs one lookup. A `DynamicResource` costs a lookup again after each relevant change.

### Extend or replace it

- Define a theme key, such as a `ComponentResourceKey`, in your application resources. Your entry wins, because the application comes before the theme.
- Derive from `ResourceDictionary` and override `OnGettingValue` to build values on request.
- Call `RegisterSource` to serve a dictionary that you build in C#.

### Differences from WPF

- The indexer throws for a missing key. In WPF it returns `null`.
- In compiled XAML, `StaticResource` inside a style, template or dictionary does not climb the tree.
- Compiled XAML accepts only text and `{x:Type ...}` keys.

### Source

- `src/RPF.PresentationFramework/FrameworkElement.ResourceLookup.cs`
- `src/RPF.PresentationFramework/ResourceDictionary.cs`
- `src/RPF.PresentationFramework/ThemeResources.cs`
- `src/RPF.Xaml.Compiler/ResourceEmitter.cs`
- `src/RPF.Xaml.Compiler/AttributeEmitter.StaticResources.cs`

## See also

- [Styles and triggers](styles-and-triggers.md)
- [Control templates](templates.md)
- [Themes](themes.md)
- [The application](application.md)
