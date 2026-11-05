# Nullable runtime registration Native AOT validation

This focused TUnit fixture links the production `DefaultValueConverter` and runtime type registry. Its separate `ExternalTypes` project disables the registration generator. The consumer exposes the external parse-only and TypeConverter-only structs solely as nullable properties; no code manually registers either type. The tests verify registration of the underlying types, conversions in both directions, null values, and invalid input in registered-only mode. It also checks an external dictionary key discovered only through a nested generic declaration, including provider replacement and removal through the XAML converter bridge. Small binding sentinel and exception-classification stubs isolate these paths from the rest of PresentationFramework.

```sh
dotnet publish validation/NullableRegistrationAot/Consumer/Consumer.csproj -c Release -r linux-x64 --self-contained true
./validation/NullableRegistrationAot/Consumer/bin/Release/net10.0/linux-x64/publish/Consumer
dotnet run --project validation/NullableRegistrationAot/Consumer/Consumer.csproj -c Release -p:PublishAot=false -p:IsAotCompatible=false -p:DefineConstants=RPF_REGISTERED_TYPES_ONLY
```

`ILLinkTreatWarningsAsErrors` and `IlcTreatWarningsAsErrors` make the publish strict. The fixture tests this bounded path, not Native AOT compatibility of the full framework.

The strict Linux Native AOT publish and executable passed all four tests in WSL. The Windows registered-only managed run also passed all four tests. Windows Native AOT and macOS execution were not verified.
