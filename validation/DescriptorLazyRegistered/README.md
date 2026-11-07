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

The fixture uses managed execution with .NET's separate `System.ComponentModel.TypeDescriptor.RequireRegisteredTypes`
switch left disabled. On the tested .NET 10 host, enabling that switch caused `DependencyObject` provider initialization
to fail before the fixture could register the type. This fixture does not establish end-to-end Native AOT support.
Its registered-only tests passed on Windows and Fedora Linux using managed execution; native macOS remains unverified.
