# BAML localization and the BAML record writer

`System.Windows.Markup.Localizer.BamlLocalizer` extracts the localizable resources of a BAML stream and, with `UpdateBaml`, writes the stream again with localized resources applied. WPF ships this as the engine behind the `LocBaml` tool. In RPF it is a library feature: it reads and writes the same BAML 0.96 format that the compiler and `BamlComponentLoader` use, so a BAML that `UpdateBaml` wrote loads through `BamlComponentLoader` and shows the translated strings. The portable loader reads `x:Uid` records everywhere: in deferred content as before and, now, on the elements of the main document, where it sets `Uid` on an element whose type has the property and ignores the directive otherwise (a record with another definition attribute identifier is still rejected). A localized BAML that keeps its `x:Uid` records, as WPF writes it, loads as it is.

## What exists

| Part | Where | Purpose |
| --- | --- | --- |
| Record reader and writer | `src/RPF.PresentationFramework/Baml2006/Records` (internal, namespace `RPF.Baml`) | Reads and writes every BAML record without interpreting identifiers, and gives back the bytes that it read. |
| Map table | `BamlMapTable` | Resolves assembly, type, attribute and string identifiers (including the known type and property identifiers) to names, and allocates identifiers for names that the stream does not define. |
| Localization tree | `src/RPF.PresentationFramework/Markup/Localizer/Globalization` (internal, namespace `MS.Internal.Globalization`) | Ports of `BamlResourceDeserializer`, `BamlTreeNode`, `BamlTreeMap`, `BamlTreeUpdater`, `BamlResourceSerializer`, `LocalizableResourceBuilder` and `LocalizationComments`. |
| Public API | `BamlLocalizer`, `BamlLocalizationDictionary`, `BamlLocalizableResource`, `BamlLocalizableResourceKey` | Unchanged signatures. |

The record layer lives in `RPF.PresentationFramework` and not in `RPF.Baml` because `RPF.Baml` references the framework, and the localizer is part of the framework. The tests in `tests/RPF.Baml.Tests` reach it through `InternalsVisibleTo`.

## The record reader and writer

`BamlRecordParser` reads the version header (signature `MSBAML`, three version pairs, all `0.96`) and every record of the stream into a `BamlRecord`: numeric fields, string fields, the list of identifiers of an `XmlnsProperty`, and the bytes that follow the declared fields (the payload of a `PropertyCustom`). `BamlRecordLayout` holds the layout of each supported record type: document start and end, elements, static resources, key elements, constructor parameters, properties of every kind, complex property starts and ends, text records, literal content, definition attributes, presentation options, routed events, namespace declarations, processing instruction mappings, the assembly, type, serializer type, attribute and string tables, connection ids, content properties, deferrable content, static resource ids and line records. A record type that WPF does not read (`ClrEvent`, `XmlAttribute`, `ProcessingInstruction`, `Comment`, `DefTag`, `EndAttributes`) is rejected with `InvalidDataException`, and so is an unsupported version or a record whose size field is wrong.

`BamlRecordWriter` writes the header and the records. A variable sized record has a 7-bit encoded size that counts the size field itself, computed as WPF computes it, so a stream that the Microsoft compiler wrote is reproduced byte for byte. The compiled fixtures of the test suite (the SDK compiled BAML of the loader tests, the genuine fixture resources and the loose fixture files) are read and written again in the tests and compared byte for byte.

Deferred dictionary content stores stream offsets: the content size of a `DeferableContentStart` and the value position of each dictionary key. The reader resolves each offset to the record it points at, and the writer recomputes the offset from the position of that record, so changing the length of a string moves the offsets with the records. An offset that does not point at a record is left as it was.

## Extraction

`BamlLocalizer` reads the stream in its constructor from the current position of the stream, like WPF, and throws `XamlParseException` for a stream that is not valid BAML. `ExtractResources` returns one resource for the content of every element that has an `x:Uid` (key `Uid`, class of the element, property `$Content`, whose content lists child elements as `#uid;` placeholders or inline in their formatting tag) and one resource for every property with a string value of such an element (key `Uid`, class that declares the property, property name; a repeated property is numbered `Uid.Property_N`). Literal content has the property `$LiteralContent`. The category, readability and modifiability follow the `LocalizabilityAttribute` rules: the resolver supplied by the caller, overridden by `Localization.Attributes` and `Localization.Comments` in the BAML or by a localization comment document, and inherited from the elements and the properties that contain the resource. Errors are reported through `ErrorNotify` with the `BamlLocalizerError` values that WPF uses. `BamlLocalizationDictionary.RootElementKey` is the key of the root element.

Properties whose value is a markup extension are not offered unless a localization comment makes them readable.

## UpdateBaml

`UpdateBaml` applies a dictionary to a copy of the tree and writes the result, so it can be called any number of times. Resources that are not modifiable, or have no content, are not applied. A property value replaces the value of the record. A translation of the content of an element is split into texts, `#uid;` placeholders and formatting tags: the child elements are placed in the order of the translation, texts are replaced, and an element that is not in the BAML is created with its `x:Uid` and its content property. Properties and elements that the dictionary names but the BAML lacks are created. `Localization.Comments` and `Localization.Attributes` are consumed and not written. Map table records are written directly after the document start, and the records of types, properties and strings that new nodes need are written in front of them. The errors `DuplicateUid`, `DuplicateElement`, `MismatchedElements`, `InvalidUid`, `IncompleteElementPlaceholder`, `UnknownFormattingTag`, `UidMissingOnChildElement`, `SubstitutionAsPlaintext` and the comment errors are reported as in WPF. A document that no resource changes is written with the same bytes, except that the map table records move to the front.

## Differences from WPF

- WPF turns every property record, including the binary ones, into a string with the reflection based serializers, and compiles the strings again. RPF carries `PropertyCustom` (enumerations, booleans, brushes, points and other binary values), `PropertyWithExtension`, `PropertyTypeReference` and `PropertyWithStaticResourceId` records through unchanged and does not offer them as resources. The records that hold strings (`Property`, `PropertyWithConverter`, `PropertyStringReference`) are offered.
- A translated property value is written as a literal string. A value that starts with a brace is written literally (WPF would parse it as a markup extension); to translate a value that starts with a brace, begin it with `{}`.
- Dictionary keys, static resources, deferred content, line records and connection ids are kept as the records that they are. A resource of a dictionary value whose element has an `x:Uid` is extracted and updated like any other element.
- The map table records of the stream move to the front of the output, so child elements can be reordered safely.

## Native AOT and trimming

The localizer is a build time tool in WPF (`LocBaml`), and no application needs it at run time. It is compatible with Native AOT and trimming except for the following uses of reflection: the full name of the assembly of a known type is found with `Assembly.GetType` on the framework assemblies, and creating a missing element loads its assembly with `Assembly.Load` and reads `ContentPropertyAttribute` from its type. A trimmed or Native AOT application that creates elements through `UpdateBaml` must keep the types that its translations name. Comment documents and translations are parsed with `XmlDocument`.

Verified on Linux. Not verified on Windows or macOS.
