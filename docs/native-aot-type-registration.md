# Runtime type registration

`RPF.WindowsBase.Canonical` includes an incremental C# generator that registers discoverable dependency-object
types, static dependency-property and routed-event owners, enum conversion targets, attributed TypeConverter targets,
and application types exposing public static `Parse` methods. Registration preserves metadata and installs lazy CLR
initialization callbacks; it does not execute owner static constructors at module startup.

These public `RPF` APIs are additive extensions to the WPF surface:

```csharp
RPF.RuntimeTypeRegistry.RegisterInitializer(typeof(MyAttachedOwner));
RPF.RuntimeTypeRegistration<MyValue>.RegisterConverter();
RPF.RuntimeEnumRegistration<MyEnum>.Register();
RPF.XamlStaticMemberRegistry.Register(typeof(MyStaticOwner));
RPF.XamlArrayRegistration<MyElement>.Register();
```

`RPF.XamlArrayRegistry.DynamicCodeFallbackEnabled` exposes the array fallback switch for generated and application code.

The first registration preserves nonpublic constructors and later calls the CLR class-constructor helper at the
existing dependency-property or routed-event lookup point. The CLR retains its normal concurrency, reentrancy and
cached initialization-failure behavior. An overload accepting `(Type, Action)` supports custom initialization bridges;
the caller must preserve the referenced constructor, normally by using `RunClassConstructor(typeof(MyOwner).TypeHandle)`
inside the supplied action.

The static-member registration is provided by System.Xaml and is also available to standalone System.Xaml consumers.
It preserves public fields and properties for the exact supplied type used by `StaticExtension`. Applications must
register owners before registered-only lookup; `RuntimeTypeRegistry.RegisterPropertyLookup` also registers its type
for this purpose. Enum lookup uses the runtime parser rather than consulting the registry, but its named fields must
still be preserved under trimming. The registry does not cache member values or run type initializers at registration.
Dynamically supplied types must still have their members
preserved by the application, and a type not discovered by the generator needs explicit registration.

When the RPF generator is installed, direct C# assignments of `typeof(T)` to the actual
`StaticExtension.MemberType` property generate static-member registration for the exact type. This includes object
initializers and assignments through inherited framework properties; indirect values and runtime XAML remain manual.
Unnameable, alias-only, open-generic and obsolete or experimental types receive an informational explicit-registration
diagnostic instead of an unsafe generated reference. Generated registration runs only if reflection fallback is disabled
when the assembly initializer runs; a later switch change or an earlier initializer lookup still requires explicit
registration. The repository source-project fixture covers standalone System.Xaml with the analyzer installed, but the
standalone System.Xaml NuGet package does not currently distribute that analyzer and its `RPF0011` ownership guard
rejects trimmed and Native AOT publishing. The fixture does not establish packaged standalone AOT support.

The generator also registers command owners without any assignment in code. A non-generic class of the consumer that is public or internal, with every class around it, and that declares a public static field, or a public static property with a public getter, of type `ICommand` or of a type that implements it, receives the same registration. `CommandConverter` resolves a custom owner of a command literal such as `local:MyCommands.Save` through that registration while reflection discovery is off. Partial declarations register once. Generic classes, hidden or private classes, classes without such a member and the classes of the framework assembly that declares `CommandConverter` are not registered, and a compilation that does not reference `RPF.XamlStaticMemberRegistry` generates nothing. Owners that live in a referenced assembly without the generator, or that markup names by a type the compiler cannot see, still need an explicit `RPF.XamlStaticMemberRegistry.Register(typeof(T))`.

Converter registration delegates to .NET's `TypeDescriptor.RegisterType<T>()` and preserves public Parse methods.
Native AOT converter retrieval uses `GetConverterFromRegisteredType`, rather than an independent converter cache.
Custom TypeDescriptionProvider implementations used under Native AOT must support .NET's registered-type descriptor
APIs. Ordinary applications retain the original TypeDescriptor discovery path, including dynamically added providers.
Before registered converter lookup, RPF checks the current type provider and repeats the typed registration if that
provider reports the type unregistered. This restores an underlying reflection provider exposed after an earlier custom
provider is removed when that provider can register the type. On .NET 10.0.13 and .NET 11 release candidate, the
default reflection provider does not upgrade a type whose ordinary component metadata was already inspected before
registration: it continues to report that type unregistered and registered-type lookup throws. Register before ordinary
`TypeDescriptor` inspection when using registered-only discovery. Switching modes after inspection and full XAML writer
support in that situation remain unresolved. Providers that continue to report a type unregistered can receive repeated registration calls;
provider changes concurrent with lookup are not atomic, and concurrent lookups can run registration callbacks at the
same time. A same-thread converter lookup during a provider's registration
does not recursively start another registration for that type. Provider failures still propagate and a later lookup may retry.
`RuntimeTypeRegistry.GetConverterForInstance` is an additive instance-based lookup for framework code and applications
that need instance-specific TypeDescriptor providers; it uses the corresponding registered-instance API when reflection
fallback is disabled. Its instance type must be registered in that mode. The registration check invokes the provider
selected for that instance, so a newly installed instance provider can register itself before converter or property
lookup. TypeDescriptor provider changes concurrent with the check remain non-atomic.

Property-level value serializer discovery uses `PropertyDescriptor.ConverterFromRegisteredType` when reflection
fallback is disabled. A custom descriptor that supplies a converter must override that registered-type property to
participate in this path; the ordinary reflection-enabled path continues to use `PropertyDescriptor.Converter`.

Dependency-property reset and serialization conventions use `RegisterSpecialMethodInput` for the exact component
or owner type and `RegisterSpecialMethodLookup` for the current provider's exact reflection type when RPF reflection
fallback is disabled. The generator registers discoverable dependency-object types and property identity owners;
applications must register additional provider projections. A fresh projection object must be registered before it is
returned. `RegisterNoSpecialMethods` records a known absence without preserving methods; full method registration takes
precedence. The method registration preserves public and nonpublic methods, which may retain additional code. Ordinary
reflection-enabled lookup continues to use the current provider directly.

Attached accessor discovery uses `RegisterReflectionTypeInput` for the exact dependency-property owner and, when
resolving a setter, its value type. The current provider is queried on every lookup; projected owner types still need
public-method registration. Converter registration includes the input, and the generator handles discoverable owner
types and directly named property types. Applications must register types supplied indirectly or at runtime and must
not assume generated module initializers run before their own initializers. Converter registration records the input
before invoking the provider, so a reentrant provider can resolve it even if registration later fails and is retried.

For attached `AttributeProviderAttribute` expansion with reflection fallback disabled, register each exact `TypeName`
with `RegisterAttributeProviderType(name, type)`, using the type WPF's `Type.GetType` call would resolve. Register a
known unresolved name with `RegisterMissingAttributeProviderType(name)`. Unregistered names fail explicitly rather
than being treated as missing. Registrations retain the type and public member metadata; mappings must be supplied
for runtime or external names and do not parse or load assemblies. Later replacements do not change attributes already
cached by a descriptor. The normal reflection-enabled path retains WPF's runtime name resolution.

Serializer attribute discovery and construction have a separate, opt-in registered-only mode. Set the runtime
feature switch `RPF.ValueSerializerReflectionFallbackEnabled` to `false` (and mark it `Trim="true"` in
`RuntimeHostConfigurationOption` for Native AOT). Before a lookup, register the exact value type with
`RPF.XamlValueSerializerRegistry.RegisterValueType(typeof(MyValue))` and each serializer selected from an attribute
or current provider with `RPF.XamlValueSerializerRegistry.RegisterSerializerType(typeof(MySerializer))`. A property
with its own serializer attribute needs the serializer registration but does not query its value type. The value-type
registration preserves all metadata required by `TypeDescriptor.GetAttributes`, which can increase application size;
registration does not create serializer instances. Discovery reads ordinary current provider attributes on each lookup,
including changes made after registration. Providers that expose different attributes only through their registered
descriptor are not queried by this path. Missing registrations throw `InvalidOperationException`; dynamic types and
providers must be registered by the application.

When the RPF generator is installed, it discovers genuine source `ValueSerializerAttribute` declarations. It registers
the exact attributed type and serializers named directly with `typeof(T)` or a resolvable assembly-qualified string
on a type, property or method. The supported string form starts with `Namespace.Type, AssemblyName`, including nested types
with `+`, and can specify version, culture and public-key token. Every supplied identity component must match the consumer
or a uniquely referenced assembly. Generic, escaped, forwarded, unresolved, ambiguous and otherwise unsupported names
require manual registration. Direct C# calls
to the actual `ValueSerializer.GetSerializerFor` type overloads with `typeof(T)` also register the exact value type and,
for named types, type-valued and supported string-valued serializer attributes found on their static class and public-interface hierarchy, including referenced assemblies.
These are preservation hints; the current provider still selects the serializer. Duplicate types are registered once per
assembly. Inaccessible, open, alias-only, obsolete or experimental types receive an explicit-registration diagnostic.
Other string-named serializers, serializers introduced by providers, and values supplied through indirect calls or runtime XAML
may need manual registration. For a direct type call whose class or interface hierarchy declares a nonempty
`TypeConverterAttribute` on a class or public interface, the generator also registers the exact converter target under the separate converter reflection
switch. It uses `RuntimeTypeRegistration<T>.RegisterConverter()` when WindowsBase is present and otherwise uses the
standalone `XamlValueSerializerRegistration<T>.RegisterConverter()` API. The standalone API retains a typed callback and
rechecks the current type provider at each registered-only serializer converter lookup; failed callbacks may be retried,
same-thread reentry is guarded, and provider changes concurrent with lookup are not atomic. If WindowsBase also owns the
type, its lifecycle hook handles the lookup instead of a second standalone callback. WindowsBase's initial typed
registration shares the reentry guard, and failed initial registration can be retried. Property descriptor converter
overrides and schema-supplied converters retain their existing paths. Types whose converter metadata is supplied only at
runtime need an explicit typed registration. A string-named converter may also need its constructor preserved explicitly.

Enum value and converter registrations generated for serializer discovery run only when dynamic code is supported. The
generator reports informational `RPFAOT003` for such value types: .NET 10 enum registration and preserved enum metadata
can produce `IL3050` in a strict Native AOT publish. Registered-only enum serializer discovery remains unsupported under
Native AOT; no suppression is used. The generated initializer runs only
when the serializer-specific switch is already false; earlier initializers and later switch changes need explicit
registration. These registrations can retain additional metadata in a trimmed application.

The serializer fallback is on only while both `RPF.ValueSerializerReflectionFallbackEnabled` and the general `RPF.ReflectionFallbackEnabled` are on (see "Fallback switches and the feature guard"). The build targets turn the general switch off for every trimmed publish, so a trimmed application no longer keeps the serializer discovery unless it also sets the general switch to `true`; a Native AOT publish turns both off (see "Native AOT defaults of the fallback switches"). RPF's source and canonical WindowsBase package build targets
provide the Native AOT default as a trim-time switch when no value was supplied. Set the
switch at publish time to opt in; a trim-time switch may be compiled as a constant. Consumers installing the analyzer
without those targets should explicitly configure the switch with `Trim="true"` to avoid retaining both paths. A
standalone source-project fixture verifies selected type,
string, property and provider cases, including selected generated registrations, under strict Linux Native AOT; it does
not establish support for arbitrary runtime XAML, full applications or the guarded standalone System.Xaml NuGet package.

`ArrayExtension` also offers an opt-in typed-array path. Set `RPF.XamlArrayDynamicCodeFallbackEnabled` to `false` and
register each exact element type with `RPF.XamlArrayRegistration<MyElement>.Register()` before the extension creates an
array. For Native AOT, configure the switch at publish time:

```xml
<RuntimeHostConfigurationOption Include="RPF.XamlArrayDynamicCodeFallbackEnabled" Value="false" Trim="true" />
```

Registered allocation creates a fresh `MyElement[]` and copies items using `ArrayList.CopyTo`. Missing registrations
throw `InvalidOperationException`. The registry uses weak identity keys; collectible type unloading has not been
verified. The switch defaults to `true`, leaving ordinary `ArrayList.ToArray(Type)` behavior unchanged, including its
custom type callbacks. With that fallback retained, strict Native AOT publishing can still report `IL3050`.

When installed, the generator discovers direct C# `typeof(T)` assignments to the genuine `ArrayExtension.Type`
property and direct type or newly constructed array arguments to the genuine constructors, including base-constructor
initializers. It registers the exact element type once per assembly; an array supplied through a variable or cast can
have a different runtime element type and is not inferred. The generated module initializer registers types only when
the array fallback switch is already false. Earlier initializers, later switch changes, indirect types, custom `Type`
wrappers and runtime XAML need explicit registration. A referenced assembly's generated initializer runs only when its
module is initialized. Inaccessible or ambiguous type names receive `RPFAOT001`; `RPFAOT004` identifies types that
cannot be generic registration arguments, such as pointers, ref-like types and open generic definitions. Some such types
are not valid array elements even on the ordinary path. Focused source-project fixtures cover selected manual and generated
registrations under strict Linux Native AOT; they do not establish full application, arbitrary runtime XAML or packaged
standalone System.Xaml Native AOT support.

The XAML writer's type-attribute lookup has a separate opt-in registered path. Its default remains ordinary
`TypeDescriptor.GetAttributes`, even when `RPF.ReflectionFallbackEnabled` is false. Set
`RPF.XamlWriterAttributeReflectionFallbackEnabled` to `false` at publish time with `Trim="true"` to use current
registered type providers instead; register each type whose attributes the writer inspects with
`RPF.RuntimeTypeRegistration<T>.RegisterConverter()` or `TypeDescriptor.RegisterType<T>()`. A provider installed after
registration can override attributes and be removed. On the tested runtime, a provider installed before registration
can leave existing metadata unregistered, and the registered-only lookup then throws even after registration. The
ordinary default lookup still observes that provider. The [focused fixture](../validation/XamlWriterAttributesAot/README.md)
checks this limitation; it does not establish full writer or application Native AOT support.

The generator cannot name private nested types, file-local types, or open generic types from assembly-level code.
Informational diagnostic `RPFAOT001` identifies these types. Register the accessible closed form explicitly from code
that can name it before lookup. For owner initialization, types from a library compiled without the generator also need
explicit registrations; register each owner in a base hierarchy that a lookup can visit. `object`, `ValueType`, and `Enum`
need no owner registration.

Ref-like types such as `ref struct` values cannot be boxed for TypeDescriptor conversion. The generator skips their
conversion registration and reports informational diagnostic `RPFAOT002`, including when they expose a public Parse
method. Ordinary applications containing these types still compile; use an application conversion wrapper that can be
boxed when one is needed in binding or XAML conversion.

Missing Native AOT registrations throw `RPF.RuntimeTypeRegistrationException` with the required registration API.
Binding does not silently turn this setup error into an unavailable value. `RuntimeTypeRegistry.GetParsingType` exposes
the public-method preservation contract for RPF's default conversion pipeline; applications should normally use the
registration APIs rather than calling parsing metadata helpers directly.

In registered-only mode, selection and display member paths that read CLR properties require public-property metadata
for each runtime type encountered along the path. Register types not already discovered by the generator with
`RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(MyItem))`, including intermediate values. Dictionary segments
do not need CLR property registration. This preserves RPF's existing dotted CLR/dictionary lookup behavior; it does not
yet implement the complete WPF binding property-path semantics.

RPF additionally exposes `FrameworkElement.SetBinding` overloads that take a target property name and
`SetTemplateBinding` helpers; these are RPF extensions rather than WPF 10.0.13 APIs. For a named binding call on
a newly constructed receiver or a local initialized by a direct construction, the generator registers the constructed
type's public-property and public-field metadata. The local may be reassigned, so applications must register any other
runtime target types that discovery does not cover. Registered-only named-target and nonvisual dependency-property
lookup use that preserved metadata, including inherited public static fields. Full binding Native AOT support remains
unverified.

Property-path typed indexer parsing and parameter formatting also use registered converters when reflection fallback
is disabled. The indexer value type must be discovered by the generator or registered explicitly. Conversion continues
to observe TypeDescriptor providers; parsing uses invariant culture and formatting uses the current culture.

Owner-qualified property-path conversion searches registered dependency-property names before CLR properties. In
registered-only mode, every owner type in the searched base chain must have an initializer registration, including
ordinary CLR types, so an unregistered dependency-property owner is not silently mistaken for a CLR-only type. CLR
fallback additionally requires `RegisterPropertyLookup` for the resolved owner. Default-name lookup searches loaded
assemblies' presentation `XmlnsDefinition` mappings in order, with exact names before `Extension` suffixes. In
registered-only mode it uses an assembly-scoped, case-sensitive type-name registry. The generator records closed
types and delegates declared in presentation-mapped CLR namespaces, including application assemblies;
`RegisterInitializer` and `RegisterPropertyLookup` also record their types' names. An application can call
`RegisterTypeName(typeof(T))` for another type, but this records only its runtime name: owner initialization, CLR
properties and converters still need their own registrations. Generated name registrations run when an assembly
initializes in registered-only mode; changing the switch after an assembly has initialized does not replay them.
Loading an assembly without running its module initializer may leave its generated names unavailable until explicit
registration or initialization. Applications must finish the required registrations before lookup. Registered-only
lookup uses exact runtime full names rather than arbitrary reflected type-name syntax; open generic and file-local
declarations are not generated. Name-only registrations use weak assembly keys, but other owner and converter registries
may still retain assemblies. The complete XAML schema, converter and binding pipeline are not yet Native AOT verified.

Binding indexer lookup also needs `RegisterPropertyLookup` for each runtime indexer owner that the generator does not
discover, and converter registration for argument types requiring conversion from text. RPF registers metadata for its
own default collection-view implementations when probing them. Dynamically supplied types still need explicit
registration. A focused Native AOT fixture covers the lookup and invocation helper; it does not establish full
Native AOT support for the binding engine.

For packaged consumers, the generator is installed as an analyzer and a transitive build target disables reflection
fallback during trimming or Native AOT publication. Repository projects use the same generator through a project
reference. Source compilation for an actual trimmed or Native AOT publish selects `RPF_REGISTERED_TYPES_ONLY`; ordinary
untrimmed builds preserve reflection fallback. Prebuilt normal libraries use the `RPF.ReflectionFallbackEnabled`
linker feature switch to remove their reflection fallback at publication.

One source-analysis configuration remains limited: an ordinary untrimmed source build that explicitly enables
`EnableTrimAnalyzer=true` or `IsAotCompatible=true`, without `PublishTrimmed` or `PublishAot`, reports `IL4000` on the
custom reflection feature-guard definition. The ordinary JIT property intentionally permits reflection; the trim
analyzer cannot prove that this custom feature switch will be disabled later at publication. This diagnostic is not
suppressed. Actual trimmed/AOT source publication compiles the registered-only definition, and packaged consumers use
the linker feature switch. The registration slice does not claim every source-analysis configuration is warning-free.

The focused `validation/RuntimeTypeRegistration` executable links the production registry sources and exercises the
generated registrations with reflection disabled. Its minimal owner identity contracts isolate generation and runtime
registration; they do not establish full dependency-property or XAML Native AOT parity.
They also do not execute the complete BindingExpression conversion pipeline under Native AOT. Windows/Linux native
tests verify converter discovery and preserved Parse metadata directly; separate ordinary JIT tests verify dynamic
TypeDescriptor compatibility. Full document/XAML AOT validation remains separate and must not be inferred from these tests.

## Enums

An enum needs no converter registration of its own: for an enum, the .NET type descriptor already supplies the
`EnumConverter`, its standard values and its attributes (including `[Flags]`) without `TypeDescriptor.RegisterType<T>()`,
and the generated registration of an enum used to reach `Enum.GetValues(Type)` through that call, which a Native AOT
publish reports as `IL3050` (450 findings in the themed controls publish). `RPF.RuntimeEnumRegistration<TEnum>` (an
additive RPF API) registers an enum without that call. `Register(Func<TEnum[]> createValues)` stores a typed table of the
values, read lazily and returning a new array on each read, and `Register()` takes the table from `Enum.GetValues<TEnum>()`.
The generator writes the first form for every enum it registers, with the members in the order of `Enum.GetValues`
(sorted by the underlying value, signed for a signed underlying type), so no startup code walks the values of an enum. An
enum with members of equal value, whose order the runtime decides, is registered with `Register()`. A WindowsBase that
predates `RuntimeEnumRegistration<TEnum>` keeps the old registration.

A registered enum keeps the behavior it had under `RuntimeTypeRegistration<TEnum>.RegisterConverter()`: the converter is the
`EnumConverter`, there is no `Parse` method to find, the declared public static methods are empty, and a property lookup
finds the public properties and fields of the enum type. `DataGridComboBoxColumn.ItemsSource` of an enum column reads the
registered table first, so a registered enum no longer needs a `DataGridEnumValuesRegistry` factory; an enum without a table
still goes through that registry.

## Reflection types and annotated types

The generator never registers `System.Type`, the other reflection types of the base class library (types derived from
`MemberInfo`, `Assembly`, `Module` and `ParameterInfo`), or a value type whose public constructors or methods carry
`DynamicallyAccessedMembers` annotations (such as `DependencyProperty`) through a registry method that keeps all members of
the type, because that would keep every annotated member and the Native AOT analyzer reports each of them. A value
type of this kind is registered with `XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(typeof(T), reader)`. The
reader returns `AttributeCollection.Empty`, or, when the type or a base class declares `TypeConverterAttribute` or
`ValueSerializerAttribute` with a string or type argument, a collection holding exactly those attributes, so the
registered-only serializer lookup finds the same answer as the descriptor path. A schema owner of this kind is
recorded with `XamlSchemaMemberRegistry.RegisterMemberless(typeof(T))`: registered-only schema discovery then reports no
constructors, properties, events or methods for the type. An earlier or later `Register(typeof(T))` for the same type takes
precedence. A paired registry without these methods keeps the earlier registration.

The generator also leaves out the typed converter registration `RuntimeTypeRegistration<T>.RegisterConverter()` for a type
whose public constructors or methods carry `DynamicallyAccessedMembers` annotations, such as `DependencyProperty`: the typed
registration keeps all public methods, and the analyzer reports each annotated method as reached by reflection (`IL2111`).
The generator reports the informational diagnostic `RPFAOT001` for such a type; an application that needs registered-only
conversion of it registers it explicitly.

## Lookups by name and JSON data in the framework

These framework paths used reflection that the trim and Native AOT analyzers reported. They now follow
`RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled`: the ordinary behavior is unchanged while it is `true`, and with it
`false` they use registered metadata instead.

- Type names in compiled and loose markup (`XamlTypeMapper`, the BAML reader tables and the BAML localizer) are found
  through `RuntimeTypeRegistry.TryGetRegisteredType`; a type whose name was not registered with `RegisterTypeName` (the
  generator does this for the types it discovers) is reported as missing. `XamlTypeMapper.SetAssemblyPath` loads a file
  only while the fallback is enabled; with it off the assembly is taken from the loaded assemblies or by name.
- `PropertyGroupDescription` indexer paths use the registered indexer candidates; the item type needs
  `RegisterPropertyLookup`, otherwise the group name is unset.
- The BAML localizer finds a property's type from the dependency property name registry first and from registered CLR
  property metadata second.
- `EventSetterHandlerConverter` binds a handler name to a method of the document root with reflection, so with the
  fallback off it throws `NotSupportedException`. Behavior change: none while the fallback is on.
- A plug-in serializer (`SerializerDescriptor`) is loaded by assembly path and type name only while the fallback is on;
  with it off the factory is unavailable (`null`).
- `ShaderEffectTypeRegistry` clones unregistered effect types with reflection only while both
  `RuntimeTypeRegistry.ReflectionFallbackEnabled` and `ShaderEffectTypeRegistry.ReflectionFallbackEnabled` are `true`;
  with the global switch off, register each effect type.
- The floating header of a column reorder is created with `Activator` only while the fallback is on. With it off, register each
  `GridViewColumnHeader` subclass with `RPF.GridViewColumnHeaderTypeRegistry.Register(typeof(MyHeader))`; an unregistered
  type gets a plain `GridViewColumnHeader` with the default style key of the dragged header.
- The BAML localizer finds the assemblies, the XML namespace definitions and the content properties of the types of a stream
  through the registered assemblies (`XamlSchemaTypeRegistry.RegisterXmlnsAttributes`), `RegisterTypeName` and the registered
  XAML schema, and does not call `Assembly.Load` while the fallback is off.
- `ObjectDataProvider.ObjectType` carries `DynamicallyAccessedMembers` for the public and non-public constructors and the
  public methods of the type assigned to it, so a trimmed application keeps what construction and the method call need.

`DataObject.SetDataAsJson`, `DataObject.TryGetData` and the clipboard JSON paths take their `System.Text.Json` metadata
from the additive `RPF.DataObjectJsonResolverRegistry`. Register the application's source-generated context once:

```csharp
RPF.DataObjectJsonResolverRegistry.Register(MyJsonContext.Default);
```

Registered resolvers are consulted first. A type that none of them knows uses the default options of the JSON serializer
when `JsonSerializer.IsReflectionEnabledByDefault` is `true`, as before; with it `false` (the Native AOT default) the call
throws `NotSupportedException` and names the registry. The context must cover every stored type, including primitive
types and collections that are stored directly.

## Reflection switches in WindowsBase and System.Xaml

These members read `RPF.ReflectionFallbackEnabled` (`RuntimeTypeRegistry.ReflectionFallbackEnabled`, or its System.Xaml
copy `XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled`), which the build assets turn off for trimmed and
Native AOT publishes. Nothing changes while it is on.

- `DependencyPropertyDescriptor.Converter` reads the converter of the registered property type
  (`PropertyDescriptor.ConverterFromRegisteredType`), `GetChildProperties` lists the registered properties of the value
  (or of the property type when no value is given) and applies the attribute filter as TypeDescriptor does,
  and `GetEditor` returns `null`, since editors are design-time types created by name. Register the types with
  `TypeDescriptor.RegisterType<T>()`.
- `DependencyPropertyDescriptor.FromName` carries `DynamicallyAccessedMembers` (public properties and methods) on its owner
  type, so a trimmed application keeps the CLR accessors it looks up.
- `AttachedPropertyBrowsableWhenAttributePresentAttribute` reads the attributes of the target from the registered type
  description; its attribute type is annotated for public fields and the parameterless constructor.
- The XAML `EventConverter` binds a handler name with reflection and throws `NotSupportedException` with the switch off.
- `XamlValueConverter<T>` creates converters through `XamlValueConverterRegistry` when the general switch is off, even if
  `RPF.XamlValueConverterReflectionFallbackEnabled` is left at its default. `XamlValueConverterRegistry.ReflectionFallbackEnabled`
  now reports `false` in that case, so the generated registrations are emitted for a published application. The converters
  that the XAML schema selects itself (the primitive, `TimeSpan`, `Guid`, `CultureInfo`, `Uri`, `DateTime`, `Type` and event
  converters, and the string value serializer) are built by a fixed table of static factories and need no registration;
  any other converter type must be registered.
- Package digital signatures (`PackageDigitalSignatureManager.Sign`, reading a stored signature and verifying it) use managed XML
  signature code and work with the switch off and without dynamic code. Only an XML signature or digest algorithm that an
  application registered through `CryptoConfig` needs the switch; any other algorithm RPF does not implement throws
  `NotSupportedException` (see [package digital signatures](package-digital-signatures.md)).

`XamlSchemaContext` namespace enumeration and type lookup, and `XamlWriterAttributeRegistry`, follow the general switch too.
With it off, the schema reads the XML namespace declarations and CLR namespace manifests that assemblies register (the
generator emits them for every assembly that declares `XmlnsDefinition`, `XmlnsPrefix` or `XmlnsCompatibleWith`) and reports a
namespace that nothing registered with a `XamlSchemaException` that names it; the XAML writer reads the registered type
description. `RPF.XamlSchemaReflectionFallbackEnabled` is no longer read. See
[registered XAML namespaces](xaml-namespace-manifests.md).

## Fallback switches and the feature guard

The general switch has one feature guard, `XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled`; the guards in
`RuntimeTypeRegistry`, `XamlSchemaTypeRegistry`, `XamlStaticMemberRegistry`, `XamlObjectWriter` and `XamlRegisteredConverter`
delegate to it, so a single feature switch guards each trimmed path. The analyzer accepts no other expression as the body of a
feature guard than another feature guard, so this property is the only member of the framework that carries `FeatureGuard` and
the one `IL4000` suppression of the framework says why.

The registry switches (`RPF.<Registry>ReflectionFallbackEnabled`) are plain feature switches, not guards. A registry property
`ReflectionFallbackEnabled` is the conjunction of the general switch and the registry switch, and each guarded call asks for
both (`ConverterReflectionFallbackEnabled && FallbackSwitchEnabled`), which the analyzer accepts as a check of the guard. The
registry switch alone is the internal `FallbackSwitchEnabled`, which carries the `FeatureSwitchDefinition`. Two consequences:
turning the general switch off turns every registry fallback off, and a registry switch cannot turn a fallback on while the
general switch is off. The generated registrations read the public property, so they are written exactly when the registry is
registered-only. An application that was trimmed without Native AOT and relied on a registry fallback with the general switch
off must now register its types, as for Native AOT.

The general switch is read once. `ConverterReflectionFallbackEnabled` asks `AppContext.TryGetSwitch` for `RPF.ReflectionFallbackEnabled` on its
first call and keeps the value in a static field, so a registry gate reads only its own switch from the runtime, as it did
before the general switch joined it. A change of the general switch made with `AppContext.SetSwitch` after the first gate
was read is not seen by the process; set it in the runtime configuration or before the framework is first used. The registry
switches are not cached and are read on every gate. RPF's tests change the general switch through
`ReflectionFallbackCacheIsolation.SetSwitch`, which calls the internal `XamlValueSerializerRegistry.ResetReflectionFallbackCache`
after each change. Under trimming and Native AOT the trimmer replaces the property with the constant of the publish-time
switch, so the cache does not exist there.

## Native AOT defaults of the fallback switches

Each registry has its own opt-in reflection fallback switch (`RPF.<Registry>ReflectionFallbackEnabled`, for example
`RPF.XamlSchemaMemberReflectionFallbackEnabled`). When the switch is not set, the fallback is on for an ordinary .NET
application and off where dynamic code is not supported (`RuntimeFeature.IsDynamicCodeSupported` is false, as under
Native AOT); an explicit value always wins. The registries are `XamlSchemaMember`, `XamlCollectionSchema`,
`XamlCollectionMethod`, `XamlDependencyPropertyField`, `XamlPrivateAccess`, `XamlDictionaryEntry`, `XamlAttributeTypeName`,
`XamlShouldSerialize`, `XamlWriterAttribute`, `ValueSerializer`, `CollectionView` and `ShaderEffect`
(`XamlValueConverter` already follows the general switch and is set to `false` by the same item group).

The runtime default alone does not remove the guarded reflection from a Native AOT executable; the compiler removes it only
when the switch is substituted at publish time. The build assets (`build/RPF.RuntimeRegistration.targets`, shipped as the
WindowsBase canonical `buildTransitive` targets, and `Directory.Build.targets` of this repository) therefore add a
`RuntimeHostConfigurationOption` with `Value="false"` and `Trim="true"` for each of these switches when `PublishAot` is
true and the application did not set it. A trimmed publish that is not Native AOT turns the general switch off, which
turns every registry fallback off (see above). Each guarded call is a check of the general feature guard, so the analyzer and the
ILCompiler see the guarded call as removed; the single `IL4000` suppression of
`XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled` is the only one of the framework for feature guards.

With a fallback off, the registry serves what the application and the generator registered and reports an unregistered
request as the registry documents (a `NotSupportedException` naming the registry, or a null result).

Verified on Linux. Not verified on Windows or macOS.
