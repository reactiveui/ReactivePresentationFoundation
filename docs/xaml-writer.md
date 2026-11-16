# XamlWriter.Save

`System.Windows.Markup.XamlWriter.Save` serializes an object graph to XAML. The implementation is a port of the dotnet/wpf v11.0.0 markup writer: `MarkupWriter` writes the XML, `ElementMarkupObject` and its property classes describe a live object, `ExtensionSimplifierMarkupObject` writes markup extensions as `{...}` text and `FrameworkElementFactoryMarkupObject` describes template content.

```csharp
using System.Windows.Controls;
using System.Windows.Markup;

var canvas = new Canvas { Width = 100 };
canvas.Children.Add(new Button { Content = "Hello" });
var xaml = XamlWriter.Save(canvas);
var clone = (Canvas)XamlReader.Parse(xaml);
```

## What is written

- Locally set dependency properties, including attached properties (`Canvas.Left="5"`), and CLR properties with a public getter and setter.
- Read-only collection properties that carry `DesignerSerializationVisibility.Content`, written as property elements or, for the content property, as child elements. Panel children, grid definitions, text inlines, list items, style setters and triggers, resource dictionaries and transform and gradient stop collections work this way.
- Properties that a value serializer or type converter can convert to text, as attributes. Everything else is written as a property element. `XamlWriter.Save` writes strings that start with a brace as `{}` followed by the text, `null` as `{x:Null}`, enumerations of object typed properties as `{x:Static}`, types as `{x:Type}` and arrays as `x:Array`.
- Dictionary entries with `x:Key`, in the order of the text of their keys.
- `xml:lang` for the `XmlLangProperty` of a type, `x:Uid` for `UIElement.Uid`, `xml:space="preserve"` when whitespace of text content would be changed by XAML normalization, and `x:XData` for `IXmlSerializable` content.
- Namespaces and prefixes as upstream assigns them: the namespace of the root element is the default namespace, other namespaces use the `XmlnsPrefix` of their assembly (`x` for the XAML namespace, `av` for the presentation namespace when it is not the root) or the capital letters of the CLR namespace, and CLR namespaces without an `XmlnsDefinition` become `clr-namespace:Ns;assembly=Name`.
- The `ShouldSerialize<Name>` methods with a `DependencyObject`, `XamlDesignerSerializationManager` or `XamlWriterMode` parameter, `ShouldSerialize<Name>()`, `DefaultValueAttribute`, `DesignerSerializationVisibilityAttribute` and `DependsOnAttribute` ordering.
- With `XamlWriterMode.Expression`, dynamic resource references and template bindings of a `FrameworkElementFactory` are kept as `{DynamicResource}` and `{TemplateBinding}`. With `XamlWriterMode.Value`, and for all other expressions, the current value is written. Bindings are written by value in both modes, as in WPF, because the converter of a binding expression cannot create a markup extension.

## What is not written

- `BaseUriHelper.BaseUri`, the `XmlnsDictionary` attached properties, name scopes, values from styles and templates, inherited values and default values.
- `ControlTemplate.Factory` (an RPF addition), `InkCanvas.EraserShape`, `InkCanvas.DefaultStylusPointDescription` and the other members that WPF marks `DesignerSerializationVisibility.Hidden`.
- Nested public types, non-public types and generic types raise `InvalidOperationException`, as in WPF.
- Constructor argument pseudo properties are only used while reading the description of a markup extension; a markup extension with constructor arguments that is written as an element raises `InvalidOperationException`, as in WPF.

## Differences from WPF

- Serialization attributes that WPF declares and RPF lacked were added to the public properties of PresentationFramework and PresentationCore (`DesignerSerializationVisibility`, `TypeConverter`, `DefaultValue`, `ContentProperty`, `ContentWrapper` and others) so that the same properties are written. `FrameworkElement`, `UIElement`, `Border`, `VirtualizingStackPanel` and the converters `ThemeModeConverter`, `RowDefinitionCollectionConverter` and `ColumnDefinitionCollectionConverter` are not covered yet.
- A type whose `ValueSerializer.GetSerializerFor` is null but whose type converter converts to and from text, such as numbers, booleans and enumerations, is written as text through that converter. RPF's discovery of value serializers only uses declared converters.
- `InlineCollection` has no `ContentWrapper` and `WhitespaceSignificantCollection` attributes, so the runs of a text block are written as `<Run>` elements, and `Bold`, `Italic` and `Underline` write the `FontWeight`, `FontStyle` or `TextDecorations` they set locally, because RPF has no default styles for them. `XamlServices.Save` would otherwise write indentation that the whitespace significant collection reads back as text.
- `DependencyPropertyValueSerializer` reads `Owner.Name` correctly. WPF cuts the type name one character short.
- The expression value of a dependency property is read with `GetValue`, because `Expression` has no `GetValue(DependencyObject, DependencyProperty)` in RPF.
- A `FrameworkElementFactory` exposes its property values to the writer through an internal method. `BeginStoryboard` triggers and storyboards are not written for templates, because upstream's `FrameworkElementFactoryMarkupObject` never returns them either (its condition `Name == "Triggers" && Name == "Storyboard"` cannot be true).
- The text of the exceptions is the English WPF text.

## Native AOT

The writer reads type information through `TypeDescriptor`, `DependencyPropertyDescriptor`, `ValueSerializer` and the registered converters, which use the same registrations and feature switches as the reader. `ShouldSerialize` methods are found with `XamlShouldSerializeRegistry.GetMethod`, which uses reflection only while `RPF.XamlShouldSerializeReflectionFallbackEnabled` is true and otherwise requires the declaring type to be registered. `MarkupNamespaceCache` reads the `XmlnsDefinition` and `XmlnsPrefix` attributes of assemblies and loads assemblies named by an `XmlnsDefinition` only while `RPF.ReflectionFallbackEnabled` is true. Calling a `ShouldSerialize` method uses `MethodInfo.Invoke`.

Verified on Linux. Not verified on Windows or macOS, and the output was not compared with a real WPF installation.
