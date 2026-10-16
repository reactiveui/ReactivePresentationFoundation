# NameReferenceConverter

`System.Windows.Markup.NameReferenceConverter` converts between XAML names and objects through services on an `ITypeDescriptorContext`. It is a service-driven `TypeConverter`: conversion depends on the services supplied by the caller, and the converter does not inspect or traverse a XAML object graph.

## Conversion behavior

`CanConvertFrom` returns `true` for `string`, regardless of context, and delegates every other source type to `TypeConverter`. The converter therefore advertises strings as inputs; it does not promise that each string can be resolved immediately.

`CanConvertTo` returns `true` only when the context yields an `IXamlNameProvider` and the requested destination type is exactly `string`. It queries that service even when the requested destination is another type. A missing or wrong-typed service returns `false`; an exception thrown by `GetService` propagates.

`ConvertFrom` first requires a non-null context, then obtains `IXamlNameResolver`. A missing or wrong-typed resolver produces `InvalidOperationException`. The input must be a non-empty string; null, non-string, and empty values produce `InvalidOperationException` with “Reference must have a Name to resolve.” Whitespace is passed through unchanged. For a valid name, the converter calls `Resolve(name)`; a non-null result is returned directly. A null result triggers `GetFixupToken([name], canAssignDirectly: true)`, whose result (including null) is returned. Resolver and service exceptions propagate. The converter does not check fixup availability or initialization state.

`ConvertTo` also requires a non-null context and an `IXamlNameProvider`; absent or wrong-typed providers produce `InvalidOperationException`. Once a provider is available, it calls `GetName(value)` and returns that value, including null or an empty string. It does this for any destination type and does not validate the value or destination itself. Provider and service exceptions propagate.

Both conversion methods retrieve only their named service. They do not access `Container`, `Instance`, `PropertyDescriptor`, change notifications, or other context members. `ConvertFrom` ignores culture, and `ConvertTo` passes the supplied value to the provider without formatting or calling `ToString`.

## TypeDescriptor use

The converter can be selected through `[TypeConverter(typeof(NameReferenceConverter))]`. In that case `TypeDescriptor.GetConverter` returns this converter, and forward and reverse conversions still use the context services described above. The attribute selects a converter; it does not create a name scope or supply either service.

## Scope

These contracts describe the converter service protocol. They do not define XAML parsing, name-scope construction, object-graph loading, fixup-token execution, or the behavior of a complete markup loader. Callers provide the context and own those surrounding operations.

See the [parity record](../validation/NameReferenceConverterParity/README.md) for the bounded oracle evidence and reproduction fixture.
