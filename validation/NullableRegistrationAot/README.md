# Nullable runtime registration Native AOT validation

This focused TUnit fixture links the production `DefaultValueConverter` and runtime type registry. Its separate `ExternalTypes` project disables the registration generator. The consumer exposes the external parse-only and TypeConverter-only structs solely as nullable properties; no code manually registers either type. The tests verify registration of the underlying types, conversions in both directions, null values, and invalid input in registered-only mode. It also checks an external dictionary key discovered only through a nested generic declaration, including provider replacement and removal through the XAML converter bridge. Small binding sentinel and exception-classification stubs isolate these paths from the rest of PresentationFramework.

```sh
dotnet publish validation/NullableRegistrationAot/Consumer/Consumer.csproj -c Release -r linux-x64 --self-contained true
./validation/NullableRegistrationAot/Consumer/bin/Release/net10.0/linux-x64/publish/Consumer
dotnet run --project validation/NullableRegistrationAot/Consumer/Consumer.csproj -c Release -p:PublishAot=false -p:IsAotCompatible=false -p:DefineConstants=RPF_REGISTERED_TYPES_ONLY
```

`ILLinkTreatWarningsAsErrors` and `IlcTreatWarningsAsErrors` make the publish strict. The fixture tests this bounded path, not Native AOT compatibility of the full framework.

The strict Linux Native AOT publish and executable passed all four original tests in WSL. The Windows registered-only managed run also passed those four tests. Windows Native AOT and macOS execution were not verified.

## Direct binding source metadata

The consumer fixture assigns directly constructed external collections to minimal `Binding.Source`, `FrameworkElement.DataContext`, and `FrameworkContentElement.DataContext` contracts, and also assigns arrays and a `List<dynamic>`. It checks lazy initialization of an owner and parsing-type registration when their generic arguments are `dynamic`. With generated registrations enabled and reflection fallback disabled, it checks that CLR property metadata for the runtime types is available. These focused tests passed in Windows registered-only managed execution and Linux Native AOT under WSL. They do not execute the full RPF binding engine.

The fixture also links the production selection and display member-path reader. It checks registered nested CLR properties, mixed dictionary paths, missing values and the error for an unregistered CLR owner; it does not establish complete WPF property-path parity.

The consumer also calls a named binding method on directly constructed and local-initialized minimal targets and verifies that the generator registers their constructed types' public-property metadata. A local may later be reassigned, so its initializer does not guarantee the call's runtime type. The focused Linux Native AOT tests exercise metadata registration, not the full RPF binding engine; other target values still need discovery or explicit registration.
