# XamlType reflection and converters

`XamlType` is the schema-facing view of a CLR type used by the XAML object model. It joins reflection metadata with XAML-specific classification and construction rules. Consumers use it to answer questions such as whether a type is a collection or dictionary, which member supplies collection content, what converter or serializer applies, and whether the type can be constructed during loading.

## Reflection-backed type information

The reflection implementation exposes the underlying CLR type and its base type, name, visibility, generic and nullable status, and the XAML classification flags. Depending on the type and its attributes, it also reports an item type, dictionary key type, content property, constructor arguments, positional parameters, allowed content, and relevant members. Unknown or unresolved XAML types have different semantics from known CLR types; callers should use `IsUnknown` and `IsNameValid` rather than infer resolution from the display name.

Collection detection includes both standard CLR collection shapes and XAML collection conventions. `XamlTypeCollectionReflector` supplies the collection-oriented reflection behavior used by `XamlType`, including item-type and content discovery. Dictionary types additionally expose key information. Collection classification does not itself guarantee that every construction path succeeds: constructor availability, collection mutability, and special wrapper patterns affect whether the loader can populate an instance.

The public reflection surface also includes member lookup, attached-member lookup, invoker access, and namespace discovery. These APIs describe schema and invocation capabilities; they do not parse a XAML document or execute a complete load pipeline on their own.

## Converter and serializer lookup

`TypeConverter` lookup follows the type's XAML/reflection metadata and built-in converter rules. The implementation includes converters for CLR `Type` values, lists of types, event handlers, and round-trip date/time values, alongside built-in value conversions. Converter lookup can depend on schema context and service-provider state, so callers performing type conversion should provide the services required by the converter instead of assuming that a context-free conversion is equivalent.

Converter selection and conversion are separate operations. A reported converter identifies the conversion mechanism; parsing still depends on the supplied text, culture, target type, and services. Likewise, serializer lookup reports the serializer associated with a type but does not perform serialization by itself.

## Version and evidence notes

The frozen XamlType contract in this repository is captured against `Microsoft.WindowsDesktop.App.Ref/10.0.13`; its oracle was produced on `Microsoft.WindowsDesktop.App/10.0.12`. Those version labels describe the reference metadata and oracle runtime respectively. Keep them distinct when reproducing or comparing reflection behavior.

Focused evidence covers reflection properties, type/member classification, collection boundaries, converter behavior, and lookup ordering. The accepted combined foundation run matches all 6,296 rows, including the genuine `NullReferenceException` behavior for the protected-method-based collection lookup boundary. The implementation initializes that lookup lazily; the fixture was not changed to force the expected exception. An independent v69 review confirms the same actor and fixture package, zero test exit, and passing coverage gates. This does not establish native parser or end-to-end document-loading parity. Details and source-bound receipts are in [`validation/XamlTypeParity/README.md`](../validation/XamlTypeParity/README.md).
