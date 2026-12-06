# Input value serializer Native AOT validation

This TUnit fixture links the production key, modifier and mouse-action serializers, enums, converters and runtime registry, and references the real `System.Xaml` project. The framework registration generator is disabled for the fixture, so its tests explicitly register the three enum types. They exercise ordinary converters and late custom providers in both conversion directions, including provider removal and culture arguments. `InputSerializerIntegration` separately uses the real framework assemblies with reflection fallback disabled and checks that their generated registrations are sufficient without application registration. It also checks `ParserContext` XML whitespace conversion with default and late custom converters, including culture, invalid input and provider removal; its `RPFReflectionFallbackEnabled` build property permits the same provider test in ordinary reflection mode.

The `EnumProviderRegistrationTests` case also installs a later provider that
requires and forwards the typed registration callback before serving the `Key`
converter. It checks conversion in both directions, callback reuse, and normal
conversion after provider removal. With registered-only lookup enabled, all
three fixture tests passed on Windows and Fedora 45 using the same Windows-built
managed .NET 10 assembly. This does not establish a strict Native AOT pass.

On 6 December 2026, a fresh strict Fedora 45 publish with SDK 11.0.100 and
the .NET 10.0.15 Native AOT compiler failed with four IL3050 diagnostics from
enum registrations, including the new provider-lifecycle test, and produced no
verified executable. The retained log is
`/home/rpf/rpf-enum-provider-strict.log`. The preceding fixture had three such
diagnostics. To execute the native tests while investigating those diagnostics,
override the warning-as-error setting for that run; this does not establish a
passing strict AOT gate:

```sh
dotnet publish validation/InputSerializerAot/InputSerializerAot.csproj -c Release -r linux-x64 --self-contained true -p:IlcTreatWarningsAsErrors=false
./validation/InputSerializerAot/bin/Release/net10.0/linux-x64/publish/InputSerializerAot
dotnet run --project validation/InputSerializerAot/InputSerializerAot.csproj -c Release -p:PublishAot=false -p:IsAotCompatible=false
dotnet run --project validation/InputSerializerAot/InputSerializerAot.csproj -c Release -p:PublishAot=false -p:IsAotCompatible=false -p:DefineConstants=RPF_REGISTERED_TYPES_ONLY
dotnet run --project validation/InputSerializerIntegration/InputSerializerIntegration.csproj -c Release
```

This fixture does not establish Native AOT support for the full framework or folder-dialog application. Providers in registered-only mode must support the registered-type TypeDescriptor APIs described in [the registration guide](../../docs/native-aot-type-registration.md).

On Fedora 45 WSL, the native executable passed both tests with the three IL3050 warnings allowed. A subsequent strict folder smoke publish reported 384 analysis errors, down from 398 before the serializer and XML whitespace changes; the twelve errors attributed to the serializer lookups and two from `ParserContext.ConvertXmlSpace` were absent. The framework registration and XML whitespace provider integration tests passed on Windows and Fedora Linux, and the macOS target cross-compiled on Windows. Native macOS execution was not verified.
