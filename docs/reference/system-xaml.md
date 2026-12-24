# System.Xaml

[Docs](../README.md) > [API reference](README.md) > System.Xaml

`System.Xaml` reads and writes XAML while your program runs. It turns XAML text into objects, and objects back into text. It is separate from the compiler that builds your app's `.xaml` files. [XAML](../fundamentals/xaml.md) teaches the language itself.

You rarely need these types. Use `XamlServices` to save or load your own objects. The other types are for tools such as designers. For members that follow a naming pattern, see [member conventions](member-conventions.md).

> [!WARNING]
> **Watch out: reflection.** These services use reflection, which means they look up types and members by name while the program runs. Trimmed and Native AOT apps must keep the types their XAML names.

## Load and save objects (`System.Xaml`)

```csharp
using System.Xaml;

string xaml = XamlServices.Save(new List<string> { "one", "two" });
object copy = XamlServices.Parse(xaml);
```

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XamlServices` | class | The simplest way to load and save XAML. | `Load`, `Parse`, `Save`, `Transform` |

> [!WARNING]
> **Watch out: untrusted XAML.** Loading XAML can create any type that the XAML names and run its code. Only load XAML from a source you trust.

## Readers and writers

Readers and writers handle XAML as a stream of **nodes**. A node is one small step, such as "start object" or "value". A reader produces nodes and a writer consumes them.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XamlReader` | class | Base class for all node readers. | `Read`, `NodeType`, `Type`, `Member`, `Value`, `Skip`, `ReadSubtree` |
| `XamlWriter` | class | Base class for all node writers. | `WriteStartObject`, `WriteStartMember`, `WriteValue`, `WriteEndMember`, `WriteEndObject`, `WriteNode` |
| `XamlXmlReader` | class | Reads nodes from XAML text or a file. | `Read`, `LineNumber`, `LinePosition` |
| `XamlXmlWriter` | class | Writes nodes as XAML text. | `WriteStartObject`, `Flush`, `Settings` |
| `XamlObjectReader` | class | Reads nodes that describe an object you already have. | `Instance`, `Read` |
| `XamlObjectWriter` | class | Builds objects from nodes. | `Result`, `RootNameScope`, `SetLineInfo` |
| `XamlBackgroundReader` | class | Reads on a second thread while you consume the nodes. | `StartThread`, `Read` |
| `XamlNodeList` | class | Stores nodes so you can read them again. | `Writer`, `GetReader`, `Count`, `Clear` |
| `XamlNodeQueue` | class | Passes nodes from a writer to a reader, first in first out. | `Writer`, `Reader`, `IsEmpty` |
| `XamlNodeType` | enum | The kind of one node. | Values: `None`, `StartObject`, `GetObject`, `EndObject`, `StartMember`, `EndMember`, `Value`, `NamespaceDeclaration` |
| `NamespaceDeclaration` | class | A prefix and the XML namespace it stands for. | `Prefix`, `Namespace` |

<details>
<summary><code>XamlReader</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsDisposed` | protected property | `bool (get only)` | `true` after `Close` or `Dispose`. The default is `false`. |
| `IsEof` | property | `bool (get only)` | `true` when no node is left. |
| `Member` | property | `XamlMember (get only)` | The property of the current member node. |
| `Namespace` | property | `NamespaceDeclaration (get only)` | The namespace of the current declaration node. |
| `NodeType` | property | `XamlNodeType (get only)` | The kind of the current node. |
| `SchemaContext` | property | `XamlSchemaContext (get only)` | The type catalog the reader uses. |
| `Type` | property | `XamlType (get only)` | The type of the current object node. |
| `Value` | property | `object (get only)` | The value of the current value node. |
| `Close` | method | `() → void` | Closes the reader and releases its resources. |
| `Dispose` | protected method | `(bool disposing) → void` | Releases resources. Override it in your own reader. |
| `Read` | method | `() → bool` | Moves to the next node. Returns `false` at the end. |
| `ReadSubtree` | method | `() → XamlReader` | Returns a reader that sees only the current node and its children. |
| `Skip` | method | `() → void` | Jumps past the current node and everything inside it. |

</details>

<details>
<summary><code>XamlWriter</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsDisposed` | protected property | `bool (get only)` | `true` after `Close` or `Dispose`. The default is `false`. |
| `SchemaContext` | property | `XamlSchemaContext (get only)` | The type catalog the writer uses. |
| `Close` | method | `() → void` | Closes the writer and releases its resources. |
| `Dispose` | protected method | `(bool disposing) → void` | Releases resources. Override it in your own writer. |
| `WriteEndMember` | method | `() → void` | Ends the current property. |
| `WriteEndObject` | method | `() → void` | Ends the current object. |
| `WriteGetObject` | method | `() → void` | Uses the object that the property already holds, such as a list. |
| `WriteNamespace` | method | `(NamespaceDeclaration namespaceDeclaration) → void` | Declares a prefix and namespace. |
| `WriteNode` | method | `(XamlReader reader) → void` | Copies the reader's current node without moving the reader. A `null` reader throws `ArgumentNullException`. A node kind it does not know throws `NotImplementedException`. |
| `WriteStartMember` | method | `(XamlMember xamlMember) → void` | Starts a property. |
| `WriteStartObject` | method | `(XamlType type) → void` | Starts an object of a type. |
| `WriteValue` | method | `(object value) → void` | Writes a value. |

</details>

<details>
<summary>Members of the other readers and writers</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `StartThread` | method | `()`<br>`(string threadName)` | On `XamlBackgroundReader`, starts the second thread. Throws `InvalidOperationException` when it already started. |
| `GetReader` | method | `() → XamlReader` | On `XamlNodeList`, reads the stored nodes. Throws `XamlException` until you close the writer. |
| `RootNameScope` | property | `INameScope (get only)` | On `XamlObjectWriter`, the names of the root. Throws `NullReferenceException` before a root starts, and `ObjectDisposedException` after closing. |
| `SetLineInfo` | method | `(int lineNumber, int linePosition)` | Records the source position. Throws `ObjectDisposedException` after closing. |
| `ShouldProvideLineInfo` | property | `bool (get only)` | `true` when the writer takes line numbers. Throws `ObjectDisposedException` after closing. |
| `Clear` | method | `()` | On `XamlObjectWriter`, resets the node stream and keeps the result. Throws `ObjectDisposedException` after closing. |
| `Save` | static method | `(string fileName, object instance)` | On `XamlServices`, writes a file. Throws `ArgumentException` for an empty file name. |

</details>

### Settings

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XamlReaderSettings` | class | Options shared by readers. | `BaseUri`, `LocalAssembly`, `ProvideLineInfo`, `ValuesMustBeString` |
| `XamlXmlReaderSettings` | class | Options for reading text. | `CloseInput`, `XmlLang`, `XmlSpacePreserve` |
| `XamlObjectReaderSettings` | class | Options for reading objects. | `RequireExplicitContentVisibility` |
| `XamlWriterSettings` | class | Base class for writer options. | |
| `XamlXmlWriterSettings` | class | Options for writing text. | `CloseOutput`, `AssumeValidInput` |
| `XamlObjectWriterSettings` | class | Options and hooks for building objects. | `RootObjectInstance`, `ExternalNameScope`, `AfterBeginInitHandler`, `XamlSetValueHandler`, `AccessLevel` |

<details>
<summary><code>XamlReaderSettings</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AllowProtectedMembersOnRoot` | property | `bool` | Lets XAML set protected members on the root object. The default is `false`. |
| `BaseUri` | property | `Uri` | The address used to resolve relative paths. The default is `null`. |
| `IgnoreUidsOnPropertyElements` | property | `bool` | Ignores `x:Uid` on property elements. The default is `false`. |
| `LocalAssembly` | property | `Assembly` | The assembly for types written without an assembly name. The default is `null`. |
| `ProvideLineInfo` | property | `bool` | Records line numbers. The default is `false`. |
| `ValuesMustBeString` | property | `bool` | Makes every value text. The default is `false`. |

</details>

<details>
<summary><code>XamlXmlReaderSettings</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CloseInput` | property | `bool` | Closes the input stream when the reader closes. The default is `false`. |
| `SkipXmlCompatibilityProcessing` | property | `bool` | Skips the markup compatibility rules such as `mc:Ignorable`. The default is `false`. |
| `XmlLang` | property | `string` | The `xml:lang` to start with. |
| `XmlSpacePreserve` | property | `bool` | Keeps spaces in text. The default is `false`. |

</details>

<details>
<summary><code>XamlXmlWriterSettings</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AssumeValidInput` | property | `bool` | Skips some checks because the nodes are already valid. The default is `false`. |
| `CloseOutput` | property | `bool` | Closes the output when the writer closes. The default is `false`. |
| `Copy` | method | `() → XamlXmlWriterSettings` | Returns a separate copy of these settings. |

</details>

<details>
<summary><code>XamlObjectWriterSettings</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AccessLevel` | property | `XamlAccessLevel` | Allows private types and members to be used. The default is `null`, which means public only. |
| `AfterBeginInitHandler` | property | `EventHandler<XamlObjectEventArgs>` | Called after an object starts initialization. The default is `null`. |
| `AfterEndInitHandler` | property | `EventHandler<XamlObjectEventArgs>` | Called after initialization ends. |
| `AfterPropertiesHandler` | property | `EventHandler<XamlObjectEventArgs>` | Called after the properties are set. |
| `BeforePropertiesHandler` | property | `EventHandler<XamlObjectEventArgs>` | Called before the properties are set. |
| `ExternalNameScope` | property | `INameScope` | A name table of yours for name lookups. The default is `null`. |
| `IgnoreCanConvert` | property | `bool` | Converts values without asking `CanConvertFrom` first. The default is `false`. |
| `PreferUnconvertedDictionaryKeys` | property | `bool` | Keeps dictionary keys as text when possible. The default is `false`. |
| `RegisterNamesOnExternalNamescope` | property | `bool` | Also registers `x:Name` values in `ExternalNameScope`. The default is `false`. |
| `RootObjectInstance` | property | `object` | An object you already have, used as the root. The default is `null`. |
| `SkipDuplicatePropertyCheck` | property | `bool` | Lets a property be set twice. The default is `false`. |
| `SkipProvideValueOnRoot` | property | `bool` | Returns a root markup extension itself instead of its value. The default is `false`. |
| `SourceBamlUri` | property | `Uri` | The address passed to the init handlers. The default is `null`. |
| `XamlSetValueHandler` | property | `EventHandler<XamlSetValueEventArgs>` | Called before a value is set, so you can set it yourself. |

</details>

## Errors

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XamlException` | class | Base error for XAML problems. It reports the line. | `LineNumber`, `LinePosition` |
| `XamlParseException` | class | The XAML text could not be parsed. | |
| `XamlObjectWriterException` | class | Objects could not be built. | |
| `XamlObjectReaderException` | class | An object could not be read. | |
| `XamlXmlWriterException` | class | XAML text could not be written. | |
| `XamlSchemaException` | class | The type information is not valid. | |
| `XamlDuplicateMemberException` | class | A property was set twice. | `DuplicateMember`, `ParentType` |
| `XamlInternalException` | class | An error inside the XAML system. | |

## Type and member information

A **schema** describes which types and properties XAML can use. These types build and query it.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XamlSchemaContext` | class | The catalog of types for one load or save. | `GetXamlType`, `ReferenceAssemblies`, `GetAllXamlNamespaces` |
| `XamlSchemaContextSettings` | class | Options for the catalog. | `FullyQualifyAssemblyNamesInClrNamespaces` |
| `XamlType` | class | Describes one type as XAML sees it. | `Name`, `UnderlyingType`, `ContentProperty`, `GetMember`, `IsCollection` |
| `XamlMember` | class | Describes one property or event. | `Name`, `Type`, `DeclaringType`, `IsAttachable`, `IsReadOnly` |
| `XamlDirective` | class | A built-in XAML keyword, such as `x:Name`. | `AllowedLocation` |
| `XamlLanguage` | class | The built-in XAML types and directives. | `Name`, `Key`, `Class`, `Null`, `Static`, `Type`, `Xaml2006Namespace` |
| `AllowedMemberLocations` | enum | Where a directive may appear. | Values: `None`, `Attribute`, `MemberElement`, `Any` |

<details>
<summary><code>XamlSchemaContext</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FullyQualifyAssemblyNamesInClrNamespaces` | property | `bool (get only)` | `true` when generated namespace addresses name the full assembly. |
| `ReferenceAssemblies` | property | `IList<Assembly> (get only)` | The assemblies to search, or `null` to use the loaded ones. |
| `SupportMarkupExtensionsWithDuplicateArity` | property | `bool (get only)` | `true` when a markup extension may have two constructors with the same number of parameters. |
| `GetAllXamlNamespaces` | method | `() → IEnumerable<string>` | Returns the XML namespaces the assemblies declare. |
| `GetAllXamlTypes` | method | `(string xamlNamespace) → ICollection<XamlType>` | Returns the types in one namespace. A `null` namespace throws `ArgumentNullException`. Invalid namespace declarations throw `XamlSchemaException`. |
| `GetPreferredPrefix` | method | `(string xmlns) → string` | Returns the suggested prefix for a namespace. `null` throws `ArgumentNullException`. |
| `GetValueConverter` | protected method | `<TConverterBase>(Type converterType, XamlType targetType) → XamlValueConverter<TConverterBase>` | Returns a shared converter description. |
| `GetXamlDirective` | method | `(string xamlNamespace, string name) → XamlDirective` | Returns a keyword such as `x:Name`, or `null`. A `null` argument throws `ArgumentNullException`. |
| `GetXamlType` | method | `(Type type) → XamlType`<br>`(XamlTypeName xamlTypeName) → XamlType`<br>`(string xamlNamespace, string name, params XamlType[] typeArguments) → XamlType` | Returns the description of a .NET type or a XAML type name. `null` throws `ArgumentNullException`. A name without a namespace or a `null` type argument throws `ArgumentException`. An unregistered namespace throws `XamlSchemaException` when reflection is off. |
| `OnAssemblyResolve` | protected method | `(string assemblyName) → Assembly` | Override it to find an assembly by name. |
| `TryGetCompatibleXamlNamespace` | method | `(string xamlNamespace, out string compatibleNamespace) → bool` | Finds a known namespace that replaces the one given. `null` throws `ArgumentNullException`. Invalid namespace declarations throw `XamlSchemaException`. |

</details>

<details>
<summary><code>XamlSchemaContextSettings</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FullyQualifyAssemblyNamesInClrNamespaces` | property | `bool` | Writes full assembly names in namespace addresses. The default is `false`. |
| `SupportMarkupExtensionsWithDuplicateArity` | property | `bool` | Allows two constructors with the same number of parameters. The default is `false`. |

</details>

<details>
<summary><code>XamlType</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AllowedContentTypes` | property | `IList<XamlType> (get only)` | The types a collection accepts. |
| `BaseType` | property | `XamlType (get only)` | The parent type. |
| `ConstructionRequiresArguments` | property | `bool (get only)` | `true` when there is no parameterless way to create it. |
| `ContentProperty` | property | `XamlMember (get only)` | The property that receives child content. |
| `ContentWrappers` | property | `IList<XamlType> (get only)` | Types that wrap content in a collection. |
| `DeferringLoader` | property | `XamlValueConverter<XamlDeferringLoader> (get only)` | The class that builds content later, or `null`. |
| `Invoker` | property | `XamlTypeInvoker (get only)` | Creates objects and fills collections. |
| `IsAmbient` | property | `bool (get only)` | `true` when children can read values from it while loading. |
| `IsArray` | property | `bool (get only)` | `true` for arrays. |
| `IsCollection` | property | `bool (get only)` | `true` for collections. |
| `IsConstructible` | property | `bool (get only)` | `true` when XAML can create it. |
| `IsDictionary` | property | `bool (get only)` | `true` for dictionaries. |
| `IsGeneric` | property | `bool (get only)` | `true` when it has generic arguments. |
| `IsMarkupExtension` | property | `bool (get only)` | `true` for markup extensions. |
| `IsNameScope` | property | `bool (get only)` | `true` when it holds names. |
| `IsNameValid` | property | `bool (get only)` | `true` when the name is legal in XAML. |
| `IsNullable` | property | `bool (get only)` | `true` when `null` is allowed. |
| `IsPublic` | property | `bool (get only)` | `true` when the type is public. |
| `IsUnknown` | property | `bool (get only)` | `true` when no .NET type was found. |
| `IsUsableDuringInitialization` | property | `bool (get only)` | `true` when it can be used before it is set up. A markup extension that claims this throws `XamlSchemaException`. |
| `IsWhitespaceSignificantCollection` | property | `bool (get only)` | `true` when spaces between items count. |
| `IsXData` | property | `bool (get only)` | `true` when it can hold raw XML. |
| `ItemType` | property | `XamlType (get only)` | The type of the items. |
| `KeyType` | property | `XamlType (get only)` | The type of dictionary keys. |
| `MarkupExtensionReturnType` | property | `XamlType (get only)` | The type a markup extension returns. |
| `Name` | property | `string (get only)` | The type name. |
| `PreferredXamlNamespace` | property | `string (get only)` | The namespace to write it in. |
| `SchemaContext` | property | `XamlSchemaContext (get only)` | The catalog it belongs to. |
| `TrimSurroundingWhitespace` | property | `bool (get only)` | `true` when spaces around it are removed. |
| `TypeArguments` | property | `IList<XamlType> (get only)` | The generic arguments, or `null`. |
| `TypeConverter` | property | `XamlValueConverter<TypeConverter> (get only)` | The converter from text, or `null`. |
| `UnderlyingType` | property | `Type (get only)` | The .NET type. |
| `ValueSerializer` | property | `XamlValueConverter<ValueSerializer> (get only)` | The serializer to text, or `null`. |
| `CanAssignTo` | method | `(XamlType xamlType) → bool` | `true` when a value of this type fits the other type. |
| `Equals` | method | `(XamlType other) → bool` | Compares two descriptions. |
| `GetAliasedProperty` | method | `(XamlDirective directive) → XamlMember` | The property that a keyword such as `x:Name` sets. A `null` keyword throws `ArgumentNullException`. |
| `GetAllAttachableMembers` | method | `() → ICollection<XamlMember>` | All attached properties and events. |
| `GetAllMembers` | method | `() → ICollection<XamlMember>` | All other properties and events. |
| `GetAttachableMember` | method | `(string name) → XamlMember` | One attached member by name, or `null`. |
| `GetMember` | method | `(string name) → XamlMember` | One property or event by name, or `null`. |
| `GetPositionalParameters` | method | `(int parameterCount) → IList<XamlType>` | The parameter types of the constructor with that many arguments. Throws `XamlSchemaException` for two constructors with that count, unless the context allows them. |
| `GetXamlNamespaces` | method | `() → IList<string>` | The namespaces that name this type. |
| `LookupAliasedProperty` | protected method | `(XamlDirective directive) → XamlMember` | Override to change which property a keyword sets. |
| `LookupAllAttachableMembers` | protected method | `() → IEnumerable<XamlMember>` | Override to list other attached members. |
| `LookupAllMembers` | protected method | `() → IEnumerable<XamlMember>` | Override to list other members. |
| `LookupAllowedContentTypes` | protected method | `() → IList<XamlType>` | Override to change what a collection accepts. |
| `LookupAttachableMember` | protected method | `(string name) → XamlMember` | Override to find one attached member. |
| `LookupBaseType` | protected method | `() → XamlType` | Override to set the parent type. |
| `LookupCollectionKind` | protected method | `() → XamlCollectionKind` | Override to say whether it is a collection, dictionary or array. Calling it on an unprepared custom type can throw `NullReferenceException`. |
| `LookupConstructionRequiresArguments` | protected method | `() → bool` | Override for `ConstructionRequiresArguments`. |
| `LookupContentProperty` | protected method | `() → XamlMember` | Override to pick the content property. |
| `LookupContentWrappers` | protected method | `() → IList<XamlType>` | Override for `ContentWrappers`. |
| `LookupCustomAttributeProvider` | protected method | `() → ICustomAttributeProvider` | Override to read attributes from elsewhere. |
| `LookupDeferringLoader` | protected method | `() → XamlValueConverter<XamlDeferringLoader>` | Override for `DeferringLoader`. |
| `LookupInvoker` | protected method | `() → XamlTypeInvoker` | Override to create objects your own way. |
| `LookupIsAmbient` | protected method | `() → bool` | Override for `IsAmbient`. |
| `LookupIsConstructible` | protected method | `() → bool` | Override for `IsConstructible`. |
| `LookupIsMarkupExtension` | protected method | `() → bool` | Override for `IsMarkupExtension`. |
| `LookupIsNameScope` | protected method | `() → bool` | Override for `IsNameScope`. |
| `LookupIsNullable` | protected method | `() → bool` | Override for `IsNullable`. |
| `LookupIsPublic` | protected method | `() → bool` | Override for `IsPublic`. |
| `LookupIsUnknown` | protected method | `() → bool` | Override for `IsUnknown`. |
| `LookupIsWhitespaceSignificantCollection` | protected method | `() → bool` | Override for `IsWhitespaceSignificantCollection`. |
| `LookupIsXData` | protected method | `() → bool` | Override for `IsXData`. |
| `LookupItemType` | protected method | `() → XamlType` | Override for `ItemType`. |
| `LookupKeyType` | protected method | `() → XamlType` | Override for `KeyType`. |
| `LookupMarkupExtensionReturnType` | protected method | `() → XamlType` | Override for `MarkupExtensionReturnType`. |
| `LookupMember` | protected method | `(string name, bool skipReadOnlyCheck) → XamlMember` | Override to find one member. |
| `LookupPositionalParameters` | protected method | `(int parameterCount) → IList<XamlType>` | Override for constructor parameter types. Two constructors with the same count throw `XamlSchemaException` unless the context allows them. |
| `LookupSetMarkupExtensionHandler` | protected method | `() → EventHandler<XamlSetMarkupExtensionEventArgs>` | Override for the markup extension handler. |
| `LookupSetTypeConverterHandler` | protected method | `() → EventHandler<XamlSetTypeConverterEventArgs>` | Override for the type converter handler. |
| `LookupTrimSurroundingWhitespace` | protected method | `() → bool` | Override for `TrimSurroundingWhitespace`. |
| `LookupTypeConverter` | protected method | `() → XamlValueConverter<TypeConverter>` | Override to supply another converter. |
| `LookupUnderlyingType` | protected method | `() → Type` | Override for `UnderlyingType`. |
| `LookupUsableDuringInitialization` | protected method | `() → bool` | Override for `IsUsableDuringInitialization`. |
| `LookupValueSerializer` | protected method | `() → XamlValueConverter<ValueSerializer>` | Override to supply another serializer. |

</details>

<details>
<summary><code>XamlMember</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DeclaringType` | property | `XamlType (get only)` | The class that declares it. |
| `DeferringLoader` | property | `XamlValueConverter<XamlDeferringLoader> (get only)` | Builds the value later, or `null`. Throws `XamlSchemaException` when a named loader type cannot be found. |
| `DependsOn` | property | `IList<XamlMember> (get only)` | Members that must be set first. |
| `Invoker` | property | `XamlMemberInvoker (get only)` | Reads and writes the value. |
| `IsAmbient` | property | `bool (get only)` | `true` when children can read it while loading. |
| `IsAttachable` | property | `bool (get only)` | `true` for an attached member. |
| `IsDirective` | property | `bool (get only)` | `true` for a keyword such as `x:Key`. |
| `IsEvent` | property | `bool (get only)` | `true` for an event. |
| `IsNameValid` | property | `bool (get only)` | `true` when the name is legal in XAML. |
| `IsReadOnly` | property | `bool (get only)` | `true` when there is no setter. |
| `IsReadPublic` | property | `bool (get only)` | `true` when anyone can read it. |
| `IsUnknown` | property | `bool (get only)` | `true` when no .NET member was found. |
| `IsWriteOnly` | property | `bool (get only)` | `true` when there is no getter. |
| `IsWritePublic` | property | `bool (get only)` | `true` when anyone can write it. |
| `MarkupExtensionBracketCharacters` | property | `IReadOnlyDictionary<char, char> (get only)` | Bracket pairs allowed in extension arguments. |
| `Name` | property | `string (get only)` | The member name. |
| `PreferredXamlNamespace` | property | `string (get only)` | The namespace to write it in. |
| `SerializationVisibility` | property | `DesignerSerializationVisibility (get only)` | Whether a saver writes it. |
| `TargetType` | property | `XamlType (get only)` | The type an attached member can be set on. |
| `Type` | property | `XamlType (get only)` | The type of the value. |
| `TypeConverter` | property | `XamlValueConverter<TypeConverter> (get only)` | The converter from text. Throws `XamlSchemaException` when a named converter type cannot be found. |
| `UnderlyingMember` | property | `MemberInfo (get only)` | The .NET member. |
| `ValueSerializer` | property | `XamlValueConverter<ValueSerializer> (get only)` | The serializer to text. Throws `XamlSchemaException` when a named serializer type cannot be found. |
| `Equals` | method | `(XamlMember other) → bool` | Compares two descriptions. |
| `GetXamlNamespaces` | method | `() → IList<string>` | The namespaces of the member. |
| `LookupCustomAttributeProvider` | protected method | `() → ICustomAttributeProvider` | Override to read attributes from elsewhere. |
| `LookupDeferringLoader` | protected method | `() → XamlValueConverter<XamlDeferringLoader>` | Override for `DeferringLoader`. The base method throws `XamlSchemaException` for a type name it cannot find. |
| `LookupDependsOn` | protected method | `() → IList<XamlMember>` | Override for `DependsOn`. |
| `LookupInvoker` | protected method | `() → XamlMemberInvoker` | Override to read and write your own way. |
| `LookupIsAmbient` | protected method | `() → bool` | Override for `IsAmbient`. |
| `LookupIsEvent` | protected method | `() → bool` | Override for `IsEvent`. |
| `LookupIsReadOnly` | protected method | `() → bool` | Override for `IsReadOnly`. |
| `LookupIsReadPublic` | protected method | `() → bool` | Override for `IsReadPublic`. |
| `LookupIsUnknown` | protected method | `() → bool` | Override for `IsUnknown`. |
| `LookupIsWriteOnly` | protected method | `() → bool` | Override for `IsWriteOnly`. |
| `LookupIsWritePublic` | protected method | `() → bool` | Override for `IsWritePublic`. |
| `LookupMarkupExtensionBracketCharacters` | protected method | `() → IReadOnlyDictionary<char, char>` | Override for the bracket pairs. |
| `LookupTargetType` | protected method | `() → XamlType` | Override for `TargetType`. |
| `LookupType` | protected method | `() → XamlType` | Override for `Type`. |
| `LookupTypeConverter` | protected method | `() → XamlValueConverter<TypeConverter>` | Override to supply another converter. The base method throws `XamlSchemaException` for a type name it cannot find. |
| `LookupUnderlyingGetter` | protected method | `() → MethodInfo` | Override to use another getter. |
| `LookupUnderlyingMember` | protected method | `() → MemberInfo` | Override to use another .NET member. |
| `LookupUnderlyingSetter` | protected method | `() → MethodInfo` | Override to use another setter. |
| `LookupValueSerializer` | protected method | `() → XamlValueConverter<ValueSerializer>` | Override to supply another serializer. The base method throws `XamlSchemaException` for a type name it cannot find. |

</details>

<details>
<summary>Constructors that check their arguments</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `XamlType` | constructor | `(string unknownTypeNamespace, string unknownTypeName, IList<XamlType> typeArguments, XamlSchemaContext schemaContext)` | Throws `ArgumentException` when a type argument is `null`. |
| `XamlMember` | constructor | `(string attachablePropertyName, MethodInfo getter, MethodInfo setter, XamlSchemaContext schemaContext)` | Throws `ArgumentException` when a getter or setter has the wrong shape. |
| `XamlDirective` | constructor | `(IEnumerable<string> xamlNamespaces, string name, XamlType xamlType, XamlValueConverter<TypeConverter> typeConverter, AllowedMemberLocations allowedLocation)` | Throws `ArgumentException` when a namespace is `null`. |

</details>

<details>
<summary><code>XamlLanguage</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Xaml2006Namespace` | static field | `string` | The address of the `x:` namespace. |
| `Xml1998Namespace` | static field | `string` | The address of the `xml:` namespace. |
| `AllDirectives` | static property | `ReadOnlyCollection<XamlDirective> (get only)` | Every built-in keyword, in order. |
| `AllTypes` | static property | `ReadOnlyCollection<XamlType> (get only)` | Every built-in type, in order. |
| `Arguments` | static property | `XamlDirective (get only)` | `x:Arguments`, the constructor arguments. |
| `Array` | static property | `XamlType (get only)` | The `x:Array` extension. |
| `AsyncRecords` | static property | `XamlDirective (get only)` | The `x:AsyncRecords` setting. |
| `Base` | static property | `XamlDirective (get only)` | `xml:base`. |
| `Boolean` | static property | `XamlType (get only)` | `x:Boolean`. |
| `Byte` | static property | `XamlType (get only)` | `x:Byte`. |
| `Char` | static property | `XamlType (get only)` | `x:Char`. |
| `Class` | static property | `XamlDirective (get only)` | `x:Class`. |
| `ClassAttributes` | static property | `XamlDirective (get only)` | `x:ClassAttributes`, attributes for the generated class. |
| `ClassModifier` | static property | `XamlDirective (get only)` | `x:ClassModifier`, the access level of the class. |
| `Code` | static property | `XamlDirective (get only)` | `x:Code`, inline code. |
| `ConnectionId` | static property | `XamlDirective (get only)` | `x:ConnectionId`, used by compiled XAML to link names and events. |
| `Decimal` | static property | `XamlType (get only)` | `x:Decimal`. |
| `Double` | static property | `XamlType (get only)` | `x:Double`. |
| `FactoryMethod` | static property | `XamlDirective (get only)` | `x:FactoryMethod`, a static method that creates the object. |
| `FieldModifier` | static property | `XamlDirective (get only)` | `x:FieldModifier`, the access level of a named field. |
| `Initialization` | static property | `XamlDirective (get only)` | The hidden text that creates an object from a string. |
| `Int16` | static property | `XamlType (get only)` | `x:Int16`. |
| `Int32` | static property | `XamlType (get only)` | `x:Int32`. |
| `Int64` | static property | `XamlType (get only)` | `x:Int64`. |
| `Items` | static property | `XamlDirective (get only)` | The hidden member that holds collection items. |
| `Key` | static property | `XamlDirective (get only)` | `x:Key`. |
| `Lang` | static property | `XamlDirective (get only)` | `xml:lang`. |
| `Member` | static property | `XamlType (get only)` | `x:Member`. |
| `Members` | static property | `XamlDirective (get only)` | `x:Members`. |
| `Name` | static property | `XamlDirective (get only)` | `x:Name`. |
| `Null` | static property | `XamlType (get only)` | `x:Null`. |
| `Object` | static property | `XamlType (get only)` | `x:Object`. |
| `PositionalParameters` | static property | `XamlDirective (get only)` | The hidden member for extension arguments without names. |
| `Property` | static property | `XamlType (get only)` | `x:Property`. |
| `Reference` | static property | `XamlType (get only)` | `x:Reference`. |
| `Shared` | static property | `XamlDirective (get only)` | `x:Shared`, whether a resource is reused. |
| `Single` | static property | `XamlType (get only)` | `x:Single`. |
| `Space` | static property | `XamlDirective (get only)` | `xml:space`. |
| `Static` | static property | `XamlType (get only)` | `x:Static`. |
| `String` | static property | `XamlType (get only)` | `x:String`. |
| `Subclass` | static property | `XamlDirective (get only)` | `x:Subclass`. |
| `SynchronousMode` | static property | `XamlDirective (get only)` | `x:SynchronousMode`. |
| `TimeSpan` | static property | `XamlType (get only)` | `x:TimeSpan`. |
| `Type` | static property | `XamlType (get only)` | `x:Type`. |
| `TypeArguments` | static property | `XamlDirective (get only)` | `x:TypeArguments`, generic arguments. |
| `Uid` | static property | `XamlDirective (get only)` | `x:Uid`, an id for localization. |
| `UnknownContent` | static property | `XamlDirective (get only)` | The hidden member for content with no known property. |
| `Uri` | static property | `XamlType (get only)` | `x:Uri`. |
| `XData` | static property | `XamlType (get only)` | `x:XData`. |
| `XamlNamespaces` | static property | `IList<string> (get only)` | The list of XAML language namespaces. |
| `XmlNamespaces` | static property | `IList<string> (get only)` | The list of XML language namespaces. |

</details>

### Extension points (`System.Xaml.Schema`)

Override these only when you change how XAML creates or sets things.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XamlTypeInvoker` | class | Creates objects and fills collections for a type. | `CreateInstance`, `AddToCollection`, `AddToDictionary`, `GetItems` |
| `XamlMemberInvoker` | class | Gets and sets one member. | `GetValue`, `SetValue`, `ShouldSerializeValue` |
| `XamlValueConverter<TConverterBase>` | class | Holds a converter class and creates it when needed. | `ConverterType`, `ConverterInstance` |
| `XamlTypeName` | class | A type name written the XAML way, with generic arguments. | `Parse`, `TryParse`, `ParseList`, `ToString` |
| `XamlTypeTypeConverter` | class | Converts a `XamlType` to text and back. | `ConvertFrom`, `ConvertTo` |
| `XamlCollectionKind` | enum | Says how a type holds items. | Values: `None`, `Collection`, `Dictionary`, `Array` |
| `ShouldSerializeResult` | enum | Whether a value should be saved. | Values: `Default`, `True`, `False` |

<details>
<summary><code>XamlMemberInvoker</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `UnderlyingGetter` | property | `MethodInfo (get only)` | The .NET getter method. |
| `UnderlyingSetter` | property | `MethodInfo (get only)` | The .NET setter or event add method. |
| `UnknownInvoker` | static property | `XamlMemberInvoker (get only)` | The invoker for members with no .NET information. Its calls throw `NotSupportedException`. |
| `GetValue` | method | `(object instance) → object` | Reads the value from an object. It throws `NotSupportedException` for a write-only member. A `null` argument throws `ArgumentNullException`. |
| `SetValue` | method | `(object instance, object value) → void` | Sets the value on an object. It throws `NotSupportedException` for a read-only member. A `null` argument throws `ArgumentNullException`. |
| `ShouldSerializeValue` | method | `(object instance) → ShouldSerializeResult` | Asks the class whether the value needs saving. |

</details>

<details>
<summary><code>XamlTypeInvoker</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SetMarkupExtensionHandler` | property | `EventHandler<XamlSetMarkupExtensionEventArgs> (get only)` | The method that handles markup extensions on members, or `null`. |
| `SetTypeConverterHandler` | property | `EventHandler<XamlSetTypeConverterEventArgs> (get only)` | The method that handles type converters on members, or `null`. |
| `UnknownInvoker` | static property | `XamlTypeInvoker (get only)` | The invoker for unknown types. Its calls throw `NotSupportedException`. |
| `AddToCollection` | method | `(object instance, object item) → void` | Adds an item. A non-collection throws `NotSupportedException`. No `Add` method throws `XamlSchemaException`. A `null` argument throws `ArgumentNullException`. |
| `AddToDictionary` | method | `(object instance, object key, object item) → void` | Adds a key and value. A non-dictionary throws `NotSupportedException`. A `null` argument throws `ArgumentNullException`. No `Add` method throws `XamlSchemaException`. |
| `CreateInstance` | method | `(object[] arguments) → object` | Creates an object with constructor arguments. An unknown type throws `NotSupportedException`. |
| `GetAddMethod` | method | `(XamlType contentType) → MethodInfo` | Returns the `Add` method that accepts the content type, or `null`. A `null` argument throws `ArgumentNullException`. |
| `GetEnumeratorMethod` | method | `() → MethodInfo` | Returns the method that lists the items. |
| `GetItems` | method | `(object instance) → IEnumerator` | Lists the items of a collection or dictionary. Other types throw `NotSupportedException`. A `null` argument throws `ArgumentNullException`. |

</details>

<details>
<summary><code>XamlTypeName</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Name` | property | `string` | The type name, with any `[]` suffix. |
| `Namespace` | property | `string` | The XAML namespace. |
| `TypeArguments` | property | `IList<XamlTypeName> (get only)` | The generic arguments you can add to. |
| `ToString` | method | `(INamespacePrefixLookup prefixLookup) → string`<br>`(IList<XamlTypeName> typeNameList, INamespacePrefixLookup prefixLookup) → string` | Writes one name or a comma-separated list, with prefixes. A `null` argument throws `ArgumentNullException`. A missing namespace, name or prefix throws `InvalidOperationException`. |
| `Parse` | static method | `(string typeName, IXamlNamespaceResolver namespaceResolver) → XamlTypeName` | Reads one type name. Bad text throws `FormatException`. A `null` argument throws `ArgumentNullException`. |
| `ParseList` | static method | `(string typeNameList, IXamlNamespaceResolver namespaceResolver) → IList<XamlTypeName>` | Reads a comma-separated list. Bad text throws `FormatException`. A `null` argument throws `ArgumentNullException`. |
| `TryParse` | static method | `(string typeName, IXamlNamespaceResolver namespaceResolver, out XamlTypeName result) → bool` | Like `Parse`, but returns `false` for bad text. A `null` argument throws `ArgumentNullException`. |
| `TryParseList` | static method | `(string typeNameList, IXamlNamespaceResolver namespaceResolver, out IList<XamlTypeName> result) → bool` | Like `ParseList`, but returns `false` for bad text. A `null` argument throws `ArgumentNullException`. |

</details>

<details>
<summary><code>XamlValueConverter</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `XamlValueConverter` | constructor | `(Type converterType, XamlType targetType)`<br>`(Type converterType, XamlType targetType, string name)` | Throws `ArgumentException` when every argument is `null`. |
| `ConverterInstance` | property | `TConverterBase (get only)` | The converter, created on first use. A class that is not the expected converter type throws `XamlSchemaException`. |
| `ConverterType` | property | `Type (get only)` | The converter class. |
| `Name` | property | `string (get only)` | The name of the description. |
| `TargetType` | property | `XamlType (get only)` | The type it converts to. |
| `CreateInstance` | protected method | `() → TConverterBase` | Creates the converter. Override it to build it yourself. A wrong converter type throws `XamlSchemaException`. |
| `Equals` | method | `(XamlValueConverter<TConverterBase> other) → bool` | Compares two descriptions. |

</details>

## Services for extensions and converters (`System.Xaml`)

A markup extension or type converter can ask the loader for information through these interfaces. Request them from the `IServiceProvider` that XAML passes in.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IRootObjectProvider` | interface | Gets the root object of the XAML file. | `RootObject` |
| `IXamlNameResolver` | interface | Finds objects by name, including names declared later. | `Resolve`, `GetFixupToken`, `OnNameScopeInitializationComplete` |
| `IXamlNameProvider` | interface | Gets the name of an object. | `GetName` |
| `IXamlNamespaceResolver` | interface | Turns a prefix into a namespace. | `GetNamespace`, `GetNamespacePrefixes` |
| `INamespacePrefixLookup` | interface | Turns a namespace into a prefix. | `LookupPrefix` |
| `IXamlSchemaContextProvider` | interface | Gets the schema context in use. | `SchemaContext` |
| `IDestinationTypeProvider` | interface | Gets the type that the value must become. | `GetDestinationType` |
| `IAmbientProvider` | interface | Reads values from objects higher up that are marked ambient. | `GetFirstAmbientValue`, `GetAllAmbientValues` |
| `AmbientPropertyValue` | class | One ambient value and the property it came from. | `Value`, `RetrievedProperty` |
| `IXamlObjectWriterFactory` | interface | Creates a writer to build deferred content later. | `GetXamlObjectWriter`, `GetParentSettings` |
| `XamlDeferringLoader` | class | Keeps XAML to build later, as templates do. | `Load`, `Save` |

<details>
<summary><code>IXamlNameResolver</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsFixupTokenAvailable` | property | `bool (get only)` | `true` when you can ask for a token for a name declared later. |
| `OnNameScopeInitializationComplete` | event | `EventHandler` | Raised when all names in the scope are known. |
| `GetAllNamesAndValuesInScope` | method | `() → IEnumerable<KeyValuePair<string, object>>` | Returns every visible name with its object. |
| `GetFixupToken` | method | `(IEnumerable<string> names) → object`<br>`(IEnumerable<string> names, bool canAssignDirectly) → object` | Returns a token to come back to once the names exist. |
| `Resolve` | method | `(string name) → object`<br>`(string name, out bool isFullyInitialized) → object` | Returns the object with a name. The second form says whether it is fully set up. |

</details>

## Line numbers and indexing

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IXamlLineInfo` | interface | A reader that knows line numbers. | `HasLineInfo`, `LineNumber`, `LinePosition` |
| `IXamlLineInfoConsumer` | interface | A writer that wants line numbers. | `ShouldProvideLineInfo`, `SetLineInfo` |
| `IXamlIndexingReader` | interface | A reader you can move to any node. | `Count`, `CurrentIndex` |
| `XamlObjectEventArgs` | class | Data for the object writer hooks. | `Instance`, `ElementLineNumber`, `SourceBamlUri` |

<details>
<summary><code>XamlObjectEventArgs</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ElementLineNumber` | property | `int (get only)` | The line of the element. |
| `ElementLinePosition` | property | `int (get only)` | The position within that line. |
| `Instance` | property | `object (get only)` | The object concerned. |
| `SourceBamlUri` | property | `Uri (get only)` | The address of the compiled XAML. |

</details>

## Attached property storage

These types store attached property values for objects that are not dependency objects.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AttachableMemberIdentifier` | class | Names an attached member. | `DeclaringType`, `MemberName` |
| `AttachablePropertyServices` | class | Reads and writes attached values on any object. | `SetProperty`, `TryGetProperty`, `RemoveProperty` |
| `IAttachedPropertyStore` | interface | An object that stores its own attached values. | `PropertyCount`, `SetProperty`, `TryGetProperty` |

<details>
<summary><code>AttachablePropertyServices</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CopyPropertiesTo` | static method | `(object instance, KeyValuePair<AttachableMemberIdentifier, object>[] array, int index) → void` | Copies the attached values of an object into an array, starting at an index. |
| `GetAttachedPropertyCount` | static method | `(object instance) → int` | Returns how many attached values an object has. |
| `RemoveProperty` | static method | `(object instance, AttachableMemberIdentifier name) → bool` | Removes one attached value. Returns `false` when it was not set. |
| `SetProperty` | static method | `(object instance, AttachableMemberIdentifier name, object value) → void` | Stores one attached value. |
| `TryGetProperty` | static method | `(object instance, AttachableMemberIdentifier name, out object value) → bool`<br>`<T>(object instance, AttachableMemberIdentifier name, out T value) → bool` | Reads one attached value. Returns `false` when it was not set. |

</details>

<details>
<summary><code>IAttachedPropertyStore</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PropertyCount` | property | `int (get only)` | How many values the object stores. |
| `CopyPropertiesTo` | method | `(KeyValuePair<AttachableMemberIdentifier, object>[] array, int index) → void` | Copies the stored values into an array. |
| `RemoveProperty` | method | `(AttachableMemberIdentifier attachableMemberIdentifier) → bool` | Removes one stored value. |
| `SetProperty` | method | `(AttachableMemberIdentifier attachableMemberIdentifier, object value) → void` | Stores one value. |
| `TryGetProperty` | method | `(AttachableMemberIdentifier attachableMemberIdentifier, out object value) → bool` | Reads one value. |

</details>

## Markup extensions (`System.Windows.Markup`)

You write a markup extension by deriving from `MarkupExtension` and overriding `ProvideValue`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `MarkupExtension` | class | Base class for your own extensions. | `ProvideValue` |
| `NullExtension` | class | Gives `null`. It is `x:Null`. | |
| `StaticExtension` | class | Gives the value of a static member. It is `x:Static`. | `Member`, `MemberType` |
| `TypeExtension` | class | Gives a `Type`. It is `x:Type`. | `TypeName`, `Type` |
| `ArrayExtension` | class | Builds an array. It is `x:Array`. | `Type`, `Items` |
| `Reference` | class | Gives the object with a given name. It is `x:Reference`. | `Name` |
| `MarkupExtensionReturnTypeAttribute` | class | Says what type your extension returns. | `ReturnType` |
| `MarkupExtensionBracketCharactersAttribute` | class | Lets an extension argument contain brackets. | `OpeningBracket`, `ClosingBracket` |
| `ConstructorArgumentAttribute` | class | Links a property to a constructor argument so XAML can be written back. | `ArgumentName` |
| `AcceptedMarkupExtensionExpressionTypeAttribute` | class | Obsolete. The parser does not use it. | |

<details>
<summary><code>ArrayExtension</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Items` | property | `IList (get only)` | The items of the array, in order. |
| `Type` | property | `Type` | The element type. `null`, the default, means no type yet. |
| `AddChild` | method | `(object value) → void` | Adds a value to `Items`. `null` is allowed. |
| `AddText` | method | `(string text) → void` | Adds text to `Items` without trimming it. |

</details>

<details>
<summary><code>MarkupExtensionReturnTypeAttribute</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ExpressionType` | property | `Type (get only)` | The expression type given to the two-argument constructor. |
| `ReturnType` | property | `Type (get only)` | The type the extension returns. |

</details>

> [!TIP]
> **The portable compiler accepts fewer extensions.** Its list of built-in extensions is narrower than this one. See [XAML](../fundamentals/xaml.md).

## Attributes that shape XAML (`System.Windows.Markup`)

Put these on your own classes to tell XAML how to treat them.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ContentPropertyAttribute` | class | Names the property that receives the child content. | `Name` |
| `ContentWrapperAttribute` | class | Names a class that wraps content before it is added to a collection. | `ContentWrapper` |
| `DictionaryKeyPropertyAttribute` | class | Names the property used as the dictionary key. | `Name` |
| `RuntimeNamePropertyAttribute` | class | Names the property that `x:Name` sets. | `Name` |
| `NameScopePropertyAttribute` | class | Names the property that provides a table of names. | `Name`, `Type` |
| `XmlLangPropertyAttribute` | class | Names the property that receives `xml:lang`. | `Name` |
| `UidPropertyAttribute` | class | Names the property that receives `x:Uid`, used for localization. | `Name` |
| `AmbientAttribute` | class | Lets child objects read this value while loading. | |
| `DependsOnAttribute` | class | Says to set another property first. | `Name` |
| `UsableDuringInitializationAttribute` | class | Says the object can be used before it is fully set up. | `Usable` |
| `TrimSurroundingWhitespaceAttribute` | class | Removes spaces around this element's text. | |
| `WhitespaceSignificantCollectionAttribute` | class | Says spaces inside this collection matter. | |
| `XamlDeferLoadAttribute` | class | Says to build this value later. | `LoaderType`, `ContentType` |
| `XamlSetMarkupExtensionAttribute` | class | Names a method that handles extensions assigned to members. | `XamlSetMarkupExtensionHandler` |
| `XamlSetTypeConverterAttribute` | class | Names a method that handles type converters for members. | `XamlSetTypeConverterHandler` |

<details>
<summary><code>XamlDeferLoadAttribute</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ContentType` | property | `Type (get only)` | The type of the built content. |
| `ContentTypeName` | property | `string (get only)` | The content type as text. |
| `LoaderType` | property | `Type (get only)` | The class that builds the content later. |
| `LoaderTypeName` | property | `string (get only)` | The loader type as text. |

</details>

## Attributes for XML namespaces (`System.Windows.Markup`)

Put these on an assembly to give your classes a short name in XAML.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XmlnsDefinitionAttribute` | class | Maps an XML namespace to a C# namespace. | `XmlNamespace`, `ClrNamespace`, `AssemblyName` |
| `XmlnsPrefixAttribute` | class | Suggests the prefix for an XML namespace. | `Prefix`, `XmlNamespace` |
| `XmlnsCompatibleWithAttribute` | class | Says a new XML namespace replaces an old one. | `OldNamespace`, `NewNamespace` |
| `RootNamespaceAttribute` | class | Names the root C# namespace of the assembly. | `Namespace` |

## Value serializers and other helpers (`System.Windows.Markup`)

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ValueSerializer` | class | Base class that turns a value into text and back. | `ConvertToString`, `ConvertFromString`, `GetSerializerFor` |
| `IValueSerializerContext` | interface | What a value serializer can ask while running. | `GetValueSerializerFor` |
| `DateTimeValueSerializer` | class | Writes and reads `DateTime` values. | `ConvertToString`, `ConvertFromString` |
| `NameReferenceConverter` | class | Converts a name into the object with that name. | `ConvertFrom`, `ConvertTo` |
| `IUriContext` | interface | An object that needs to know the address of its XAML. | `BaseUri` |
| `IProvideValueTarget` | interface | Tells an extension which object and property it fills. | `TargetObject`, `TargetProperty` |
| `IXamlTypeResolver` | interface | Turns a type name into a `Type`. | `Resolve` |
| `IQueryAmbient` | interface | Says whether an ambient property is available now. | `IsAmbientPropertyAvailable` |
| `INameScope` | interface | A table that finds objects by name. | `RegisterName`, `FindName`, `UnregisterName` |
| `INameScopeDictionary` | interface | A name table that also works as a dictionary. | |
| `IComponentConnector` | interface | Compiled XAML uses it to connect names and events. | `Connect`, `InitializeComponent` |
| `XData` | class | Holds a block of raw XML inside XAML. | `Text`, `XmlReader` |
| `MemberDefinition` | class | Base class for a member declared in XAML. | `Name` |
| `PropertyDefinition` | class | Declares a property in XAML. | `Name`, `Type`, `Modifier`, `Attributes` |
| `XamlSetValueEventArgs` | class | Data when a value is about to be set. | `Member`, `Value`, `Handled`, `CallBase` |
| `XamlSetMarkupExtensionEventArgs` | class | The same data for a markup extension. | `MarkupExtension`, `ServiceProvider` |
| `XamlSetTypeConverterEventArgs` | class | The same data for a type converter. | `TypeConverter`, `CultureInfo` |

<details>
<summary><code>ValueSerializer</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CanConvertFromString` | method | `(string value, IValueSerializerContext context) → bool` | `true` when this serializer can read the text. The base returns `false`. |
| `CanConvertToString` | method | `(object value, IValueSerializerContext context) → bool` | `true` when this serializer can write the value. The base returns `false`. |
| `ConvertFromString` | method | `(string value, IValueSerializerContext context) → object` | Turns text into a value. The base throws `NotSupportedException`. |
| `ConvertToString` | method | `(object value, IValueSerializerContext context) → string` | Turns a value into text. The base throws `NotSupportedException`. |
| `GetConvertFromException` | protected method | `(object value) → Exception` | Builds the exception to throw when text cannot be read. |
| `GetConvertToException` | protected method | `(object value, Type destinationType) → Exception` | Builds the exception to throw when a value cannot be written. |
| `TypeReferences` | method | `(object value, IValueSerializerContext context) → IEnumerable<Type>` | Lists the types the text refers to. |
| `GetSerializerFor` | static method | `(PropertyDescriptor descriptor) → ValueSerializer`<br>`(Type type) → ValueSerializer`<br>`(PropertyDescriptor descriptor, IValueSerializerContext context) → ValueSerializer`<br>`(Type type, IValueSerializerContext context) → ValueSerializer` | Finds the serializer for a type or a property. Returns `null` when there is none. |

</details>

## Registration for trimming and Native AOT (`RPF`)

XAML finds types by name, so [trimming](../platform/native-aot-and-trimming.md) can remove them. These classes keep them. Each class has a `Register` method, listed below only when it differs. Most have a switch that turns reflection off.

> [!NOTE]
> **Register types before XAML needs them.** Do this for every exact type if you turn a fallback switch off.

| Type | Kind | What it keeps | Main members |
| --- | --- | --- | --- |
| `XamlSchemaTypeRegistry` | class | Types that XAML may look up. | `Register`, `RegisterNamespace`, `RegisterXmlnsAttributes` |
| `XamlSchemaTypeRegistration<T>` | class | A constructed generic or array type. | `Register` |
| `XamlSchemaMemberRegistry` | class | Member details of a type. | `Register`, `RegisterHandlerType`, `RegisterMemberless` |
| `XamlCollectionSchemaRegistry` | class | Collection types and their interfaces. | `Register` |
| `XamlCollectionMethodRegistry` | class | The add methods of collections. | `Register` |
| `XamlDictionaryEntryRegistry` | class | The `Key` and `Value` of dictionary entries. | `Register` |
| `XamlDependencyPropertyFieldRegistry` | class | Dependency property fields that writing needs. | `Register` |
| `XamlShouldSerializeRegistry` | class | Methods that decide whether a value is saved. | `Register` |
| `XamlStaticMemberRegistry` | class | Public static members that `x:Static` reads. | `Register` |
| `XamlPrivateAccessTypeRegistry` | class | Types that may be given private access. | `Register` |
| `XamlAttributeTypeNameRegistry` | class | Type names written inside attributes. | `Register` |
| `XamlValueConverterRegistry` | class | The constructors of converters. | `Register` |
| `XamlValueSerializerRegistry` | class | Value serializers and value types. | `RegisterSerializerType`, `RegisterValueType`, `RegisterValueTypeAttributeReader` |
| `XamlValueSerializerRegistration<T>` | class | The converter of one value type. | `RegisterConverter` |
| `XamlValueSerializerReaderOnlyAttribute` | class | Says an assembly supplies its own attribute reader. | `ValueType` |
| `XamlArrayRegistry` | class | Reports the array fallback setting. | `DynamicCodeFallbackEnabled` |
| `XamlArrayRegistration<T>` | class | An array element type for `x:Array`. | `Register` |

<details>
<summary>Exceptions from registration methods</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Register` | static method | On `XamlSchemaTypeRegistry` | Throws `ArgumentException` for a type with open generic arguments. |
| `RegisterNamespace` | static method | On `XamlSchemaTypeRegistry` | Throws `ArgumentException` for a type outside the namespace or a repeated name, and `InvalidOperationException` for a different second list. |
| `RegisterXmlnsAttributes` | static method | On `XamlSchemaTypeRegistry` | Throws `ArgumentException` for any attribute other than the three XML namespace attributes. |
| `Register` | static method | On `XamlPrivateAccessTypeRegistry` | Throws `ArgumentException` for a type with no full name, and `InvalidOperationException` when the name is already taken. |
| `Register` | static method | On `XamlAttributeTypeNameRegistry` | Throws `InvalidOperationException` when the name is already registered for a different type. |

</details>

### Fallback switches

Each property below is `static bool`, get only. It is `true` when reflection may be used for types you did not register. It needs the general `RPF.ReflectionFallbackEnabled` switch and, where one is listed, the class switch.

A switch that you do not set is on when the runtime can generate code, and off when it cannot. Publishing trimmed or as Native AOT turns the general switch off. RPF reads the general switch once, so set it before first use.

| Type | Members | Class switch (`AppContext`) |
| --- | --- | --- |
| `XamlSchemaTypeRegistry` | `ReflectionFallbackEnabled`, and `DynamicCodeFallbackEnabled` (`bool`, may build types with dynamic code) | `RPF.XamlSchemaDynamicCodeFallbackEnabled` for the second one |
| `XamlSchemaMemberRegistry` | `ReflectionFallbackEnabled` | `RPF.XamlSchemaMemberReflectionFallbackEnabled` |
| `XamlCollectionSchemaRegistry` | `ReflectionFallbackEnabled` | `RPF.XamlCollectionSchemaReflectionFallbackEnabled` |
| `XamlCollectionMethodRegistry` | `ReflectionFallbackEnabled` | `RPF.XamlCollectionMethodReflectionFallbackEnabled` |
| `XamlDictionaryEntryRegistry` | `ReflectionFallbackEnabled` | `RPF.XamlDictionaryEntryReflectionFallbackEnabled` |
| `XamlDependencyPropertyFieldRegistry` | `ReflectionFallbackEnabled` | `RPF.XamlDependencyPropertyFieldReflectionFallbackEnabled` |
| `XamlShouldSerializeRegistry` | `ReflectionFallbackEnabled` | `RPF.XamlShouldSerializeReflectionFallbackEnabled` |
| `XamlPrivateAccessTypeRegistry` | `ReflectionFallbackEnabled` | `RPF.XamlPrivateAccessReflectionFallbackEnabled` |
| `XamlAttributeTypeNameRegistry` | `ReflectionFallbackEnabled` | `RPF.XamlAttributeTypeNameReflectionFallbackEnabled` |
| `XamlValueConverterRegistry` | `ReflectionFallbackEnabled` | `RPF.XamlValueConverterReflectionFallbackEnabled` |
| `XamlValueSerializerRegistry` | `ReflectionFallbackEnabled`, `ConverterReflectionFallbackEnabled` (converter discovery) | `RPF.ValueSerializerReflectionFallbackEnabled` |

`XamlValueSerializerRegistry.UnregisterValueTypeAttributeReader(Type)` returns `bool`. It removes a reader added with `RegisterValueTypeAttributeReader`, and a `null` type throws `ArgumentNullException`. Each `Register` method throws `ArgumentNullException` for a `null` type.

## See also

- [XAML](../fundamentals/xaml.md)
- [WindowsBase reference](windows-base.md)
