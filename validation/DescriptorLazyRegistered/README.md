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
