# XAML members and directives

`System.Xaml.XamlMember` describes a member that a XAML schema context can expose. It combines a name and declaring type with reflected CLR metadata, access and type information, converters, serializers, dependencies, and an invoker. `XamlDirective` is the namespace-based form used for directives such as language-level XAML members. These descriptors provide schema metadata; they do not parse markup or load an object graph by themselves.

## Creating members

The public constructors accept one of these shapes:

| Constructor shape | Result |
| --- | --- |
| `(string name, XamlType declaringType, bool isAttachable)` | A name-based member. This overload does not supply CLR metadata, so its unknown state is determined by the lookup contract. |
| `(PropertyInfo propertyInfo, XamlSchemaContext schemaContext[, XamlMemberInvoker invoker])` | A member backed by a CLR property. |
| `(EventInfo eventInfo, XamlSchemaContext schemaContext[, XamlMemberInvoker invoker])` | A member backed by a CLR event. |
| `(string name, MethodInfo getter, MethodInfo setter, XamlSchemaContext schemaContext[, XamlMemberInvoker invoker])` | An attachable property backed by static accessor methods. At least one accessor is required. A getter must have one parameter and a non-void return type; a setter must have two parameters. |
| `(string name, MethodInfo adder, XamlSchemaContext schemaContext[, XamlMemberInvoker invoker])` | An attachable event backed by an adder with two parameters. |

The property and event forms require non-null reflection metadata and schema context. The attached-property form also requires a non-null name and valid accessor shape; the attached-event form requires a non-null adder, context, and name. Null constructor arguments and invalid accessor signatures throw argument exceptions. The exact parameter names, exception types, and edge cases are retained in the fixture's [canonical observations](../validation/XamlMemberParity/records/genuine-attempt15.json).

Names are retained as supplied. `IsNameValid` checks a restricted identifier grammar: a non-empty name starts with a letter or underscore; later characters may also be digits or combining marks. The check does not rewrite or normalize the name.

## Looking up member information

The public properties expose the descriptor's state. For a reflected property, event, or attached accessor, lookup derives the value type, target type, getter/setter, event status, read/write capabilities, invoker, and attribute-based metadata from the CLR declaration and its `XamlSchemaContext`. Attached members derive their target from the first accessor parameter. For an unresolved type or member, fallback values include `XamlLanguage.Object`, `UnknownInvoker`, null converters/loaders, and empty dependency lists as appropriate.

CLR declarations are inspected through `CustomAttributeData` for the supported metadata attributes. This reads constructor arguments without instantiating those attributes. The first declared converter, serializer, loader, or serialization-visibility attribute supplies the corresponding value; dependency and bracket attributes are collected. A subclass may override `LookupCustomAttributeProvider` to supply another `ICustomAttributeProvider`; for such providers the implementation uses the provider's attribute APIs. CLR override declarations do not inherit these member attributes from a base declaration in this lookup path.

The protected `Lookup…` methods are the extension points for custom descriptors. A successful lookup is cached, including successful null results. If a lookup throws, no result is published and a later access can retry it. Cached values are published atomically so concurrent readers see a complete value. `XamlDirective` seals its lookup behavior for directive-specific state.

`UnderlyingMember`, `Getter`, and `Setter` expose the reflected declaration and accessors when present. `Invoker` delegates value access to the member invoker. These APIs describe access metadata; they do not promise that a particular object instance can be read or written successfully.

## Directives

The simple `XamlDirective(string xamlNamespace, string name)` constructor creates a directive for one namespace, with `XamlLanguage.Object` as its type and `AllowedMemberLocations.Any`. The general public constructor accepts an ordered namespace sequence, name, type, converter, and allowed locations. The namespace sequence is copied and exposed as a read-only list; null namespace entries are rejected. `GetXamlNamespaces` returns that sequence, `PreferredXamlNamespace` is its first item or null, and `ToString` formats the first namespace and name when available.

Directives identify themselves through `IsDirective`, provide a directive invoker, and do not have an underlying CLR member, getter, or setter. Their ambient, event, and read/write lookup flags are fixed by `XamlDirective`. Equality compares directive name and namespace sequence; ordinary member equality compares name, kind, declaring type, and unknown state. A directive's type and converter are the values supplied at construction.

## Limits and evidence

The behavior described here is the descriptor contract. It does not define a XAML reader/writer, schema discovery beyond these members, name resolution, object creation, or a complete markup-loading pipeline.

The public/protected metadata comparison uses WindowsDesktop reference pack **10.0.13**. The retained genuine-runtime observations use WindowsDesktop runtime **10.0.12**; the shared actor was composed with SDK **11.0.100-rc.2**. These are distinct version identities. Nullability annotations in the source are oblivious for these declarations (`#nullable disable`), and should not be inferred from a newer SDK's nullable defaults.

See the [parity record](../validation/XamlMemberParity/README.md) for the frozen 183-case caller, archive hashes, provenance, reproduction notes, and current evidence status. The repaired shared cohort passed its genuine observations, metadata comparison, and coverage gate; the earlier failed attempt remains archived as historical evidence.
