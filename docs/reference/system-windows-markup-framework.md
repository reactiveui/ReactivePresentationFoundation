# System.Windows.Markup (PresentationFramework)

[Docs](../README.md) > [API reference](README.md) > System.Windows.Markup (PresentationFramework)

These namespaces read and write XAML, translate compiled screens and read BAML. BAML is the compiled binary form of XAML. Start with [XAML](../fundamentals/xaml.md) and [save and load](../documents/serialization.md). For naming patterns, see [member conventions](member-conventions.md).

Most apps only need `XamlReader` and `XamlWriter`.

## Read and write XAML

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XamlReader` | class | Creates objects from XAML at run time. | `Parse`, `Load`, `LoadAsync`, `LoadCompleted`, `CancelAsync`, `GetWpfSchemaContext` |
| `XamlWriter` | class | Writes an object tree as XAML text. | `Save` |
| `XamlParseException` | class | Reports an error in XAML. | `LineNumber`, `LinePosition`, `BaseUri`, `NameContext`, `UidContext`, `KeyContext` (the dictionary key where it failed) |
| `ParserContext` | class | Gives the reader extra facts, such as namespaces and the base address. Setting `XamlTypeMapper` back to `null` throws `NullReferenceException`, as in WPF. | `BaseUri`, `XmlnsDictionary`, `XamlTypeMapper`, `XmlLang`, `XmlSpace`, `ToXmlParserContext` (makes an `XmlParserContext` copy) |
| `XmlnsDictionary` | class | Holds XML namespace prefixes. | `Add`, `LookupNamespace`, `LookupPrefix`, `PushScope`, `PopScope`, `Seal`; all are in the block below |
| `XamlTypeMapper` | class | Maps XAML element names to .NET types. `SetAssemblyPath` throws `XamlParseException` for an empty name or path. `GetType` throws `XamlParseException` for a type that is not public and that the mapper does not allow. | `AddMappingProcessingInstruction`, `SetAssemblyPath`, `GetType`, `DefaultMapper`, `AllowInternalType` (protected: a derived mapper can accept an internal type) |
| `NamespaceMapEntry` | class | Pairs an XML namespace with a .NET namespace and assembly. | `XmlNamespace`, `ClrNamespace`, `AssemblyName` |
| `XmlAttributeProperties` | class | Holds XML facts attached to loaded objects. | `GetXmlSpace`, `SetXmlSpace`, `GetXmlnsDictionary`, `SetXmlnsDictionary`, `GetXmlNamespaceMaps`, `GetXmlnsDefinition`, over `XmlSpaceProperty`, `XmlnsDictionaryProperty`, `XmlNamespaceMapsProperty` and `XmlnsDefinitionProperty` |

<details>
<summary><code>XmlnsDictionary</code> members</summary>

A `null` argument throws `ArgumentNullException`. Changing a sealed dictionary throws `InvalidOperationException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `this` | indexer | `object this[object prefix]`<br>`string this[string prefix]` | The namespace of a prefix. |
| `Add` | method | `void (object prefix, object xmlNamespace)`<br>`void (string prefix, string xmlNamespace)` | Adds or replaces a mapping in the current scope. Throws `InvalidOperationException` when the dictionary is sealed. |
| `Remove` | method | `void (object prefix)`<br>`void (string prefix)` | Removes a mapping from the newest scope. Throws `InvalidOperationException` when the dictionary is sealed. |
| `Clear` | method | `void ()` | Removes every mapping. Throws `InvalidOperationException` when the dictionary is sealed. |
| `Contains` | method | `bool (object key)` | Says whether a prefix is mapped. |
| `LookupNamespace`, `GetNamespace` | method | `string (string prefix)` | The namespace of a prefix. |
| `LookupPrefix` | method | `string (string xmlNamespace)` | The newest prefix of a namespace. |
| `DefaultNamespace` | method | `string ()` | The namespace with no prefix, or an empty string. |
| `GetNamespacePrefixes` | method | `IEnumerable<NamespaceDeclaration> ()` | All mappings, inner scope first. |
| `PushScope`, `PopScope` | method | `void ()` | Starts or ends a nested scope. `PushScope` and `PopScope` throw `InvalidOperationException` when the dictionary is sealed. |
| `Seal` | method | `void ()` | Stops all changes. |
| `Sealed`, `IsReadOnly` | property | `bool`, get only | Changes are stopped. Default `false`. |
| `Count` | property | `int`, get only | The number of mappings. |
| `Keys`, `Values` | property | `ICollection`, get only | Copies of the prefixes and namespaces. |
| `CopyTo` | method | `void (Array array, int index)`<br>`void (DictionaryEntry[] array, int index)` | Copies the entries to an array. |
| `GetEnumerator`, `GetDictionaryEnumerator` | method | `GetEnumerator`: `protected IEnumerator ()`<br>`GetDictionaryEnumerator`: `protected IDictionaryEnumerator ()` | Walks the prefixes or the entries. Protected. |
| `IsFixedSize` | property | `bool`, get only | Always `false`. |
| `IsSynchronized`, `SyncRoot` | property | `IsSynchronized`: `bool`, get only<br>`SyncRoot`: `object`, get only | The standard collection members. |

</details>

> [!WARNING]
> **Watch out: XAML you do not trust.** XAML can create objects and call code. Pass `useRestrictiveXamlReader: true` for text from a stranger. See [save and load](../documents/serialization.md).

Reading XAML at run time looks up types by name. Trimming can remove types that it needs.

## Writing options and the markup model

These types support design tools and custom writers.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XamlDesignerSerializationManager` | class | Sets how `XamlWriter.Save` writes. Setting `XamlWriterMode` to an unknown value throws `InvalidEnumArgumentException`. | `XamlWriterMode` |
| `XamlWriterMode` | enum | Chooses whether to keep markup expressions or write current values. | Values: `Expression`, `Value` |
| `XamlWriterState` | enum | Says which stage a custom writer is in. | Values: `Starting`, `Finished` |
| `MarkupWriter` | class | Describes an object as markup parts. This type is in `System.Windows.Markup.Primitives`. | `GetMarkupObjectFor`, `Dispose` |

A markup expression is a value written in braces, such as `{Binding Name}`.

## Loader services

The XAML loader and compiled code use these types. You rarely call them.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IStyleConnector` | interface | Lets compiled code attach event handlers inside styles. | `Connect` |
| `CompiledTemplate` | class | Connects a generated data template to its setup code. It is an RPF addition that generated code calls. | `SetFactory` |
| `XamlInstanceCreator` | class | Is a base for creating an object later from stored XAML data. | `CreateObject` |

## Converters

A type converter turns text in XAML into a value, and turns the value back into text. Each one has `CanConvertFrom`, `ConvertFrom`, `CanConvertTo` and `ConvertTo`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DependencyPropertyConverter` | class | Converts a property name into a `DependencyProperty`. | `ConvertFrom` |
| `RoutedEventConverter` | class | Converts an event name into a `RoutedEvent`. | `ConvertFrom` |
| `EventSetterHandlerConverter` | class | Converts a method name into the handler of an `EventSetter`. | `ConvertFrom` |
| `SetterTriggerConditionValueConverter` | class | Converts the `Value` of a setter, trigger or condition. | `ConvertFrom` |
| `TemplateKeyConverter` | class | Converts template keys. | `ConvertFrom` |
| `ComponentResourceKeyConverter` | class | Converts a `ComponentResourceKey` for XAML writing. | `ConvertTo` |
| `ResourceReferenceExpressionConverter` | class | Converts a resource reference for XAML writing. | `ConvertTo` |

## BAML reading (`Baml2006`)

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Baml2006Reader` | class | Reads BAML as a stream of XAML parts. | Constructors that take a file name or a `Stream` |

It is in `System.Windows.Baml2006`. To load a compiled WPF library, see [precompiled WPF assemblies](../platform/precompiled-wpf-assemblies.md).

> [!IMPORTANT]
> **Limit: part of BAML.** `Baml2006Reader` supports only part of the format. Unsupported records, some custom data and system resource key references throw `NotSupportedException`.

## Translate compiled screens (`Localizer`)

`System.Windows.Markup.Localizer` reads the text in a BAML file and writes a translated copy. For a new app, use resource files instead. See [localization](../fundamentals/localization.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BamlLocalizer` | class | Extracts text from BAML and writes a new BAML file. The `BamlLocalizer` constructor throws `XamlParseException` when the stream is not valid BAML. | `ExtractResources`, `UpdateBaml`, `ErrorNotify` |
| `BamlLocalizationDictionary` | class | Holds the extracted text by key. `CopyTo` throws `ArgumentOutOfRangeException` for a negative index, and `ArgumentException` when the array is too small or not one-dimensional. | `Add`, `Remove`, `Count`, `Keys`, `Values`, indexer by resource key, `RootElementKey` |
| `BamlLocalizationDictionaryEnumerator` | class | Steps through that dictionary. | `MoveNext`, `Current`, `Key`, `Value`, `Entry`, `Reset` |
| `BamlLocalizableResourceKey` | class | Names one translatable value. | `Uid`, `ClassName`, `PropertyName`, `AssemblyName` |
| `BamlLocalizableResource` | class | Holds the value and facts about translating it. | `Content`, `Comments`, `Category`, `Readable`, `Modifiable` |
| `BamlLocalizabilityResolver` | class | Is your source of translation rules for elements and properties. | `GetElementLocalizability`, `GetPropertyLocalizability`, `ResolveAssemblyFromClass`, `ResolveFormattingTagToClass` (which class a tag stands for) |
| `ElementLocalizability` | class | Holds the rules for one element. | `Attribute`, `FormattingTag` |
| `BamlLocalizerError` | enum | Names a translation problem. | Values: `DuplicateUid`, `DuplicateElement`, `IncompleteElementPlaceholder`, `InvalidCommentingXml`, `InvalidLocalizationAttributes`, `InvalidLocalizationComments`, `InvalidUid`, `MismatchedElements`, `SubstitutionAsPlaintext`, `UidMissingOnChildElement`, `UnknownFormattingTag` |
| `BamlLocalizerErrorNotifyEventArgs` | class | Holds one problem. | `Error`, `Key` |
| `BamlLocalizerErrorNotifyEventHandler` | delegate | Handles `ErrorNotify`. | Takes the sender and a `BamlLocalizerErrorNotifyEventArgs` |
