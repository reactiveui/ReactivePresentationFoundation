# Property-path value conversion Native AOT validation

This TUnit fixture links the production property-path value conversion code and runtime registry. It checks invariant parsing, current-culture formatting, context-dependent conversion errors, missing registrations, and custom TypeDescriptor provider addition and removal. The generator is disabled to isolate this path from the remaining full-framework AOT regression. Public `PropertyPathConverter` integration is tested separately in `tests/RPF.Presentation.Tests`.

```sh
dotnet publish validation/PropertyPathConversionAot/PropertyPathConversionAot.csproj -c Release -r linux-x64 --self-contained true
./validation/PropertyPathConversionAot/bin/Release/net10.0/linux-x64/publish/PropertyPathConversionAot
dotnet run --project validation/PropertyPathConversionAot/PropertyPathConversionAot.csproj -c Release -p:PublishAot=false -p:IsAotCompatible=false
dotnet run --project validation/PropertyPathConversionAot/PropertyPathConversionAot.csproj -c Release -p:PublishAot=false -p:IsAotCompatible=false -p:DefineConstants=RPF_REGISTERED_TYPES_ONLY
```

The focused `linux-x64` Native AOT executable and the public converter integration test passed on Fedora 45 WSL. Both managed modes and the integration test passed on Windows, and the `net10.0-macos` platform target cross-compiled. Native macOS execution was not verified; Windows Native AOT could not be published because the C++ platform linker was unavailable. This fixture does not establish that the full property-path parser or folder-dialog application can publish under Native AOT.
