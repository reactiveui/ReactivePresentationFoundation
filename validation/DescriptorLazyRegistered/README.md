# Registered direct-property descriptor fixture

This TUnit fixture runs with `RPF.ReflectionFallbackEnabled` disabled. It checks that a lazy direct descriptor
uses registered-type property enumeration, forwards the provider's descriptor, and uses an explicit fallback when
the provider hides the property. It also checks retrying direct and foreign property classification after missing
CLR-wrapper metadata is registered, including a known-absent wrapper and custom `Type` identity. It checks that an
exposed foreign descriptor and its native component adapter resolve to the same public wrapper in registered-only
mode. Run it on a supported .NET host with:

```sh
dotnet test validation/DescriptorLazyRegistered/DescriptorLazyRegistered.csproj -c Release
```

In registered-only applications, a provider that hides a direct property must supply a compatible fallback:

```csharp
RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(
    typeof(MyComponent), "MyProperty", () => new MyPropertyDescriptor());
```

The factory must return a descriptor for that exact component type and property name. It can be called repeatedly,
concurrently, or during application callbacks; replacing the factory affects wrappers that have not yet resolved.
Existing resolved wrappers retain their descriptors. The ordinary WPF-compatible path uses
`TypeDescriptor.CreateProperty` instead.

With reflection fallback disabled, CLR-wrapper classification also requires
`RuntimeTypeRegistry.RegisterPropertyLookup(type)` for the exact target or owner `Type` being inspected. A missing
registration throws and can be supplied before retrying; a registered type with no matching wrapper is treated as
having no wrapper. Attached getter and setter discovery additionally needs
`RuntimeTypeRegistry.RegisterPublicMethodLookup(reflectionType)` for each exact reflection type returned by the
owner's current `TypeDescriptionProvider`. `RuntimeTypeRegistration<T>.RegisterConverter()` also registers `T`;
provider-projected types must be registered separately. An extended-property scan may inspect unrelated registered
dependency-property owners, so their projected reflection types need registrations too. Attribute and browsability
discovery and the full descriptor pipeline remain incomplete for Native AOT.

Attached getter and setter discovery additionally requires `RegisterReflectionTypeInput(type)` for the exact owner
and, for setter discovery, the exact property value type. Converter registration includes this input registration.
The generator registers discoverable owners and value types named directly in dependency-property registration calls;
types supplied indirectly or at runtime need explicit registration. Owner and value providers are queried on each
lookup, while the existing dependency-object reflection-type cache remains in use. Generated module initializers can
run after user module initializers, so code that resolves descriptors during module initialization may need to register
its inputs explicitly first.
The [generated accessor fixture](../DescriptorGeneratedAccessor/DescriptorGeneratedAccessor.csproj) checks a separate
registrar, fieldless owner and value type against the real descriptor in registered-only managed execution.
Attached value-type attribute lookup also uses the registered input, including for getter-only properties. The current
provider's reflection type supplies the attributes. With reflection fallback disabled, register each exact
`AttributeProviderAttribute.TypeName` using `RegisterAttributeProviderType(name, type)`, where `type` is the result
WPF's `Type.GetType` would resolve from WindowsBase. Use `RegisterMissingAttributeProviderType(name)` only for a name
known to resolve to null; an unregistered name throws and can be registered before retry. This explicit mapping is
needed for dynamic or externally supplied names; it does not implement automatic assembly loading or type-name parsing.
The type registration retains public member metadata and holds the type alive. WPF's first-member lookup order and
one-level import are retained. Replacing a mapping affects later lookups but not already cached descriptor attributes.
The [isolated Native AOT fixture](../AttributeProviderRegistryAot/README.md) checks this registry, not the complete
descriptor. Managed tests also cover a custom `TypeDelegator` projection that fails once and is retried; its trimming
and Native AOT behavior has not been verified.

Reset and serialization convention discovery also requires `RegisterSpecialMethodInput(type)` for the exact owner
or component type and `RegisterSpecialMethodLookup(reflectionType)` for the exact type returned by its current
provider. Generated registrations cover discoverable dependency-object types and dependency-property field owners;
provider projections and undiscoverable types require explicit registration. The provider is queried at each new
lookup, and successful descriptor lookups retain their existing cache behavior. A provider that returns a fresh
type object on each call must arrange to register that exact object before returning it. Method registration retains
public and nonpublic methods and can increase trimming roots. For an exact type known to have no relevant conventions,
`RegisterNoSpecialMethods(type)` records their absence without preserving every method; a full registration takes
precedence. The isolated
[Native AOT fixture](../DescriptorSpecialMethodAot/README.md) covers only the registry, not the full descriptor.

The managed fixture can also enable .NET's separate strict component-model switch at process startup:

```sh
dotnet test validation/DescriptorLazyRegistered/DescriptorLazyRegistered.csproj -c Release -p:RPFStrictTypeDescriptor=true
dotnet test validation/DescriptorLazyRegistered/DescriptorLazyRegistered.csproj -c Release -p:RPFStrictTypeDescriptor=true -p:RPFStrictProviderProbe=true -- --treenode-filter '/*/*/StrictRegistrationTests/BootstrapUsesExistingProvider'
dotnet test validation/DescriptorLazyRegistered/DescriptorLazyRegistered.csproj -c Release -p:RPFStrictTypeDescriptor=true -p:RPFDescriptorReflection=true -- --treenode-filter '/*/*/StrictAttachedTests/RegisteredInstanceIncludesAttachedProperties'
```

The second command runs in a fresh process because the attributed provider is initialized only once. In strict mode,
RPF registers `DependencyObject` through the existing parent provider before .NET refreshes the attributed provider.
Set the switch before `TypeDescriptor` is first used; .NET caches its value. A custom parent provider must forward
registration for the bootstrap to succeed. These tests do not establish end-to-end Native AOT support. The managed
tests passed on Windows and Fedora Linux; native macOS remains unverified.
The last command specifically enables reflection fallback and checks attached descriptors in strict component-model
queries. Registered-only attached-property discovery remains incomplete.
