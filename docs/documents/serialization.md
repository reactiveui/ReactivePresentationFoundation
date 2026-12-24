# Save and load XAML

[Docs](../README.md) > [Documents](README.md) > Save and load XAML

**In one line:** turn UI objects into XAML text and back, to store or copy them.

This page is advanced. Serialization means turning objects into text or bytes so you can store them.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    what{"What do you need to save?"}:::neutral
    text(["Text a user wrote: TextRange.Save"]):::neutral
    ink(["Drawing strokes: StrokeCollection.Save"]):::neutral
    pages(["Pages: XPS"]):::neutral
    save(["1. A tree of UI objects: XamlWriter.Save"]):::view
    stored(["2. Store or copy the XAML text"]):::neutral
    load(["3. XamlReader.Parse or XamlReader.Load"]):::view
    attach(["4. Attach event handlers again"]):::neutral
    what -->|"user text"| text
    what -->|"ink"| ink
    what -->|"pages"| pages
    what -->|"UI objects"| save
    save --> stored --> load --> attach
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

> [!WARNING]
> **Watch out: loading XAML can call code.** For XAML you do not trust, see [Read XAML you do not trust](#read-xaml-you-do-not-trust).

## Choose a way

| Need | Use |
|---|---|
| Save text a user wrote | `TextRange.Save`. See [Edit rich text](rich-text-editing.md) |
| Save drawing strokes | `StrokeCollection.Save`. See [Ink](ink.md) |
| Save pages | [XPS](fixed-documents-and-xps.md) |
| Save a tree of UI objects | `XamlWriter` and `XamlReader` |

`XamlWriter.Save` was made to write a tree of objects as XAML.

> [!TIP]
> **Do not use it for app data.** Save the data with a JSON serializer, not the controls.

This saves a settings record as JSON:

```csharp
using System.IO;
using System.Text.Json;

await using var file = File.Create(path);
await JsonSerializer.SerializeAsync(file, new Settings("Sam", 3));

public sealed record Settings(string UserName, int Volume);
```

## Write an object as XAML

```csharp
using System.Windows.Markup;

var xaml = XamlWriter.Save(panel);
```

`Save` also writes to a `Stream`, a `TextWriter` or an `XmlWriter`.

`XamlWriter` writes the object, its set properties and its content.

It does not write:

- default values and inherited values
- values that come from styles or templates
- event handlers, so attach them again after you load

> [!WARNING]
> **Watch out: bindings are lost.** `XamlWriter` writes the current value instead of the binding.

`Save` throws `InvalidOperationException` for non-public, nested or generic types.

## Read XAML

```csharp
using System.Windows;
using System.Windows.Markup;

var element = (UIElement)XamlReader.Parse(xaml);
```

`XamlReader.Load` reads a `Stream` or an `XmlReader`. `LoadAsync` raises `LoadCompleted`. See [Go deeper](#go-deeper) for when it loads in steps.

### Read XAML you do not trust

> [!WARNING]
> **Watch out: XAML can create objects and call code.** Never parse XAML from a stranger with the normal reader. Pass `useRestrictiveXamlReader: true` to allow only a limited set of framework types.

```csharp
var safer = XamlReader.Parse(untrustedXaml, useRestrictiveXamlReader: true);
```

A restricted reader lowers risk. It does not make unknown input safe by itself.

## Copy a flow document

`XamlWriter.Save(document)` writes a whole [flow document](README.md) as XAML. `TextRange.Save` with `DataFormats.XamlPackage` also keeps images.

```csharp
using System.Windows.Documents;
using System.Windows.Markup;

var copy = (FlowDocument)XamlReader.Parse(XamlWriter.Save(document));
```

## Turn single values into text

`ValueSerializer.GetSerializerFor(type)` returns a [value serializer](../fundamentals/xaml.md) for a type, or `null` when the type has none. Use it for values such as a font family or a color. Numbers and enums have a [type converter](../fundamentals/xaml.md) instead, which does the same job.

```csharp
using System.Windows.Markup;
using System.Windows.Media;

var serializer = ValueSerializer.GetSerializerFor(typeof(FontFamily));
var text = serializer?.ConvertToString(new FontFamily("Segoe UI"), null);
```

## Parse XAML in a published app

Loading XAML at run time looks up types by name. XAML files in your project are turned into C# at build time, so they do not have this need. Test your published app if it parses XAML at run time.

> [!IMPORTANT]
> **Limit: no trimming or Native AOT.** A `Portable` app cannot publish with either yet. See [Native AOT and trimming](../platform/native-aot-and-trimming.md).

## Limits

- `XamlWriter` output can differ from WPF in namespaces and attribute order.
- `XamlReaderSettings` stores options, but the reader does not act on them yet.
- Some XAML writer and reader members can behave differently from WPF.
- Loading XAML into a `TextRange` accepts a fixed list of framework types only.

## Go deeper

The types are [`XamlWriter` and `XamlReader`](../reference/system-windows-markup-framework.md).

### How it works

`XamlWriter` walks the object and writes its set properties. `{DynamicResource}` and `{TemplateBinding}` values are written back as markup extensions. Bindings are written as their current values.

`LoadAsync` reads the whole document before it returns, unless the root element has `x:SynchronousMode="Async"`. With that setting, it returns the root early. The rest loads in slices of up to 200 ms at background priority. `x:AsyncRecords` limits the items in each slice.

### The restricted reader

With `useRestrictiveXamlReader: true`, these can be created:

- primitive types
- `DependencyObject` types in `System.Windows` namespaces from the framework assemblies
- `ResourceDictionary`, `StaticResource` and the document structure types

Frames, `WebBrowser` and `MediaElement` types are blocked. Of the `x:` directives, only `x:Key`, `x:Name` and content directives stay.

> [!WARNING]
> **Watch out: the restricted reader skips, not throws.** A blocked element is left out of the result without an error.

### Every option

| Member | Effect |
|---|---|
| `XamlWriter.Save(object, XamlDesignerSerializationManager)` | Uses your manager and its `XamlWriterMode` |
| `XamlReader.Load(stream, ParserContext)` | Supplies a base address and namespaces |
| `XamlReader.CancelAsync()` | Stops an async load |
| `XamlReader.GetWpfSchemaContext()` | Returns the schema context the reader uses |

### Exceptions and edge cases

| Exception | When |
|---|---|
| `ArgumentNullException` | A `null` object, stream or writer |
| `InvalidOperationException` | `Save` of a non-public, nested or generic type |
| `XamlParseException` | Bad XAML, with line information |

`XamlReader.Load(Stream)` closes the stream. A failed or canceled async load reports through `LoadCompleted`.

### Threading

Load XAML that creates UI objects on a UI thread. Async loading continues on the same dispatcher.

### Performance

The reader finds types and members by reflection at run time. Compiled XAML files in your project avoid that work.

### Source

- `src/RPF.PresentationFramework/Markup/XamlWriter.cs`
- `src/RPF.PresentationFramework/Markup/Primitives/MarkupWriter.cs`
- `src/RPF.PresentationFramework/Markup/XamlReader.Xml.cs`
- `src/RPF.PresentationFramework/Markup/XamlReader.Async.cs`
- `src/RPF.PresentationFramework/Markup/RestrictiveXamlNodeReader.cs`

## See also

- [XAML](../fundamentals/xaml.md)
- [Edit rich text](rich-text-editing.md)
- [Troubleshooting](../getting-started/troubleshooting.md)
