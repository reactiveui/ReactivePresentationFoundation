# XAML type names and markup definitions

`XamlTypeName` is a mutable description of a XAML namespace, a type name, and optional recursively nested type arguments. `XamlTypeTypeConverter` connects that description to a schema context and namespace services. `MemberDefinition` and `PropertyDefinition` describe markup declarations; the latter exposes a mutable property name, type, modifier, and attribute collection.

## Creating and formatting names

The default constructor leaves `Name` and `Namespace` null. The two- and three-argument constructors assign those values and copy any supplied type arguments into the object's mutable `TypeArguments` list. Reading `TypeArguments` creates the list on demand. Constructing from a `XamlType` takes its first XAML namespace and recursively copies its type arguments. A null type is rejected.

`ToString()` writes the namespace in braces, such as `{urn:example}Widget`. `ToString(prefixLookup)` uses a prefix returned by `INamespacePrefixLookup`, omitting the prefix and colon when the lookup returns the empty prefix. Type arguments are comma-separated inside parentheses; array suffixes stay after the argument list. For example, a name with `Name = "G[,]"` and one argument formats as `{urn:example}G({urn:types}T)[,]`. The static `ToString` formats a comma-separated list and requires both a list and a prefix lookup. Formatting fails when the namespace is null, the name is null or empty, or a requested namespace prefix cannot be produced.

## Parsing names

`Parse` reads one name. `ParseList` reads one or more comma-separated names. Their `TryParse` counterparts return `false` for malformed input; null text or resolver arguments still raise `ArgumentNullException`. Prefixes are resolved through `IXamlNamespaceResolver`; an unbound prefix makes parsing fail. An unprefixed name uses the resolver's empty prefix. Generic arguments parse recursively, and array ranks such as `[]`, `[,]`, and `[,,]` are retained in `Name`.

The grammar skips the five whitespace characters space, tab, carriage return, line feed, and form feed around identifiers and punctuation. It does not treat every Unicode whitespace character as grammar whitespace. A leading identifier character must be `_` or a Unicode letter. Later identifier characters may also be digits, period, and Unicode combining marks. The whitespace-free single-name fast path has a historical allowance for `+` in nested CLR names: `Parse("x:A+B", resolver)` succeeds when `x` resolves. `ParseList("x:A+B", resolver)` uses the recursive list grammar and rejects `+`. Do not infer general nested-type or full XAML document parsing from this compatibility case; these methods parse type-name strings only.

Empty input, trailing list separators, malformed parentheses or array ranks, and extra unconsumed characters fail. `Parse` and `ParseList` report `FormatException`; `TryParse` and `TryParseList` return false for these parse failures. Resolver exceptions are observable and propagate rather than becoming a parse result.

## Type conversion and schema resolution

`CanConvertFrom` and `CanConvertTo` report support for `string`. Converting from a string needs an `ITypeDescriptorContext` that supplies both `IXamlNamespaceResolver` and `IXamlSchemaContextProvider`. The converter parses the text, asks the schema context for a known type, and recursively creates `XamlType` descriptors when a name or nested argument is unknown. A known descriptor is returned as-is. Missing services fall through to the base `TypeConverter` behavior, which raises `NotSupportedException` for a string conversion.

Converting a `XamlType` to a string requires a context that supplies `INamespacePrefixLookup`; it first constructs a `XamlTypeName` and formats it with that lookup. When the needed context service is absent, conversion follows the base converter behavior. Other destination types also follow the base implementation.

## Markup definitions

`MemberDefinition` is abstract and declares the abstract read/write `Name` property. Its protected constructor is available to derived declarations. `PropertyDefinition` implements `Name` and adds read/write `Type` and `Modifier` properties plus a lazily created mutable `Attributes` list. All begin null except `Attributes`, which becomes an empty list on first access. The attributes list is retained between accesses and accepts normal `Attribute` values. `Type` carries `XamlTypeTypeConverter`; `Modifier` carries `[DefaultValue(null)]`.

## Evidence and limits

Behavioral observations are frozen in [`genuine-observations.json`](../validation/XamlNamesDefinitionsParity/records/v4/genuine-observations.json), with the caller source and compressed canonical caller recorded beside it under `validation/XamlNamesDefinitionsParity/records/v4/`. The observations come from the genuine `System.Xaml` reference assembly in Windows Desktop reference pack 10.0.13; the source guidance is WPF tag v10.0.0 under MIT. These are separate from the actual framework runtime version 10.0.12. The canonical caller was built using SDK 11.0.100-rc.2.26504.105.

The parity inventory covers 40 declared metadata rows across these four types; it is not the whole schema assembly. The full actor inventory covers 21 selected public/protected types and 490 metadata rows, with no source-declared owner exemption. The accepted actual run exercised seven frozen caller pairs and 6,296 observation rows, including the unchanged 435-row names-and-definitions fixture. Its unfiltered 28-file coverage report passed the 98% threshold: 1,995/1,999 lines and 1,856/1,871 branches. The focused test exited 0 with no failures, generated-call coverage passed 4/4, and runner restoration passed. The earlier v57 run did fail on 28 rows owned by other areas; the later v69 review supersedes that outcome. See the [validation README](../validation/XamlNamesDefinitionsParity/README.md) for the evidence and scope.
