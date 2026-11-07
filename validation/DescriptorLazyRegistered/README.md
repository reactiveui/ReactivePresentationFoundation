# Registered direct-property descriptor fixture

This TUnit fixture runs with `RPF.ReflectionFallbackEnabled` disabled. It checks that a lazy direct descriptor
uses registered-type property enumeration, forwards the provider's descriptor, and uses an explicit fallback when
the provider hides the property. Run it on a supported .NET host with:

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
