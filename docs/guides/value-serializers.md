# Value serializers

RPF supplies the WPF `System.Windows.Markup.ValueSerializer` base class and `IValueSerializerContext` in `System.Xaml`. Existing subclasses can override the five virtual conversion and type-reference methods. The protected error helpers, four discovery overloads, parameter names, and nullable-oblivious reference contracts follow the pinned WPF public declarations.

Use a serializer when a CLR value needs stable serialization text. `[ValueSerializer(typeof(MySerializer))]` selects a public parameterless serializer constructor. An assembly-qualified string attribute is also supported. Each attributed lookup creates a new serializer; RPF does not globally cache a serializer, context, or plugin type.

Run the C# examples from the repository root:

```sh
dotnet run --project validation/ValueSerializerExamples/Direct
dotnet run --project validation/ValueSerializerExamples/Context
```

The first example roundtrips a distance using invariant text. The second supplies application-owned services and a serializer through a real property/type context. Both example sources also compile against the genuine WPF reference API.

## Discovery

Discovery checks the supplied context first, including when `type` or `descriptor` is null. A non-null serializer result is returned unchanged; a null result falls back to the ordinary validated lookup. Null identities throw only when fallback runs. Each matching context callback runs once, and its original exception propagates unchanged. See [context selection](value-serializer-context-authority.md) for the executable contract and validation scope.

For a property, selection is: property serializer attribute, value-type serializer attribute, property converter declaration, then value-type conversion support. A deliberately null serializer attribute suppresses fallback. A nonempty unresolved serializer name throws a loader error. Invalid serializer classes throw `ArgumentException`; an exception from a user serializer constructor escapes with its original identity.

A declared `TypeConverterAttribute` qualifies only when its converter reports both string conversion directions. Discovery performs capability checks without converting a value. The adapter forwards the actual context and uses invariant culture for conversion. RPF uses current `TypeDescriptor` metadata on each discovery, so provider changes and provider exceptions remain observable. There is no RPF lock around application callbacks.

## Explicit cleanroom policies

Some public documentation does not determine every factory edge case, and native Windows observations are not yet available for these cases:

- Intrinsic BCL converters without an actual declared `TypeConverterAttribute` (including `int`, `bool`, and `double`) do not qualify automatically. Their factory result is null under this initial policy.
- The string serializer preserves string identity and null. It accepts null/string output values and rejects other objects without calling `ToString`.
- Unsupported base `ConvertFromString`/`ConvertToString` calls throw `NotSupportedException`. The protected exception helpers also return `NotSupportedException`, with the actual serializer subclass and source/destination type names. A null destination throws `ArgumentNullException` before formatting. Generic and nested names use `Type.FullName`; errors from a destination's public `FullName` override propagate unchanged.

These policies are covered by paired source/binary fixtures and are identified as native-unverified in the validation records. They are not a claim of complete WPF factory behavior. DateTime now has its public named serializer and factory special case; see [Date and time serialization](date-time-serialization.md) for precision, kind and lexical policies. Additional named WPF serializers, schema services, XAML readers/writers, and automatic loader integration remain separate parity work.

Serializer instances belong to their callers. Custom serializers, converters, contexts, and providers retain their own synchronization obligations. The built-in stateless string serializer can be shared; custom attributed serializers are constructed afresh. A caller holding a serializer can intentionally keep its application plugin loaded.

Collectible plugin unloading is not verified as compatible. On the tested .NET runtime, a BCL-only control using `TypeDescriptor.GetAttributes` or `TypeDescriptor.GetConverter` observes collectible application types still alive after twelve forced GC cycles on a live idle thread; `TypeDescriptor.Refresh` produces the same observation. RPF preserves provider-based discovery rather than bypassing it with reflection. Released RPF serializer/adapter instances are tested separately from this BCL type retention.

Registered-only writer lookup has an unresolved late-registration failure. On Windows and Fedora 45 with .NET 11.0.0, the explicit `WriterReadsFrameworkElementAfterEarlierMetadataLookup` TUnit case fails when ordinary `TypeDescriptor` property discovery happens before RPF registers `TextBlock`: the subsequent registered converter lookup throws `InvalidOperationException`. A separate BCL-only managed control with ordinary classes showed the same order dependence: registering before property discovery allowed registered lookup, while discovering properties first left the type unregistered after `TypeDescriptor.RegisterType<T>()`. The [.NET 11 reflection provider](https://github.com/dotnet/runtime/blob/v11.0.0/src/libraries/System.ComponentModel.TypeConverter/src/System/ComponentModel/ReflectTypeDescriptionProvider.cs) returns from registration when its type-data cache already contains the type, consistent with the observation. This does not establish Native AOT behavior or a workaround; replacing the current provider or converter path must also preserve custom providers, registration callbacks and instance-specific metadata.

See the [validation record](../validation/value-serializer-foundation/README.md) for public-reference provenance, executable checks, allocation observations, and remaining work.
