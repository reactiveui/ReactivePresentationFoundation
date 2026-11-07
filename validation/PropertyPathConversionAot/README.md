# Property-path value conversion Native AOT validation

This TUnit fixture links the production property-path value conversion code and runtime registry. It checks invariant parsing, current-culture formatting, context-dependent conversion errors, missing registrations, and custom TypeDescriptor provider addition and removal. It also checks the registered converter used for grouping indexer arguments, including invariant culture and provider replacement. The generator is disabled to isolate this path from the remaining full-framework AOT regression. Public `PropertyPathConverter` and property-group indexer integration are tested separately in `tests/RPF.Presentation.Tests`.

The fixture also links the XAML dictionary-key converter lookup. It checks registered schema delegation, current providers after addition and removal, missing registration, and a standalone explicitly registered type. Managed writer tests separately cover the WPF schema in normal and registered-only modes. The generator discovers eligible keys in reachable generic dictionary declarations and custom enumerable dictionary shapes; dynamically supplied or otherwise undiscovered keys may still require explicit `RuntimeTypeRegistration<T>.RegisterConverter()`. The full Native AOT writer remains incomplete. Standalone System.Xaml schemas without the WPF bridge depend on the application's `TypeDescriptor` registrations and provider forwarding.

The fixture also exercises the registered CLR property-path lookup helper, including inherited static properties, hidden instance and static properties, and missing registrations. It links the indexed-property lookup and WPF placeholder and checks single and overloaded indexers in Native AOT. It does not link the complete property-path converter or its dependency-property registry.

It also checks the dependency-property descriptor's exact CLR-wrapper lookup with inherited and hidden properties,
type-sensitive matches, and a missing registration followed by a successful retry. The focused lookup tests pass in
Linux Native AOT; they do not exercise the complete dependency-property descriptor pipeline.

The fixture also checks registered declared public static method lookup, including inherited-method exclusion,
overloads, a known-empty method set and retry after missing registration. It does not include the component-model
provider projection or the complete attached-property descriptor.

The fixture additionally tests the assembly-scoped registered type-name index and presentation-namespace resolver, including mapping order, extension suffixes, private nested types, late registrations and same-module literal lookup of obsolete and protected types. Generated framework and application names and the complete property-path converter are exercised by separate managed tests; this fixture does not prove the complete converter is Native AOT compatible.

The fixture links the binding null-value helper and verifies built-in SQL null values plus registered custom INullable static fields and properties. It does not establish Native AOT support for the complete binding transfer pipeline.

Global CLR namespace mapping coverage runs here in its own process. WPF 10.0.13 property-path name resolution accepts that mapping, while legacy `XamlTypeMapper` rejects an empty CLR namespace during assembly scanning. Keeping its assembly attribute out of the shared presentation tests preserves both contracts.

The fixture additionally checks binding indexer candidate selection and invocation using registered metadata, including overloads, typed and converted arguments, arrays, custom list indexers, and missing registrations. Managed binding integration is tested separately; this fixture does not establish Native AOT support for the full binding observer.

```sh
dotnet publish validation/PropertyPathConversionAot/PropertyPathConversionAot.csproj -c Release -r linux-x64 --self-contained true
./validation/PropertyPathConversionAot/bin/Release/net10.0/linux-x64/publish/PropertyPathConversionAot
dotnet run --project validation/PropertyPathConversionAot/PropertyPathConversionAot.csproj -c Release -p:PublishAot=false -p:IsAotCompatible=false
dotnet run --project validation/PropertyPathConversionAot/PropertyPathConversionAot.csproj -c Release -p:PublishAot=false -p:IsAotCompatible=false -p:DefineConstants=RPF_REGISTERED_TYPES_ONLY
```

The focused `linux-x64` Native AOT executable and public converter integration tests passed on Fedora 45 WSL. The registered-types managed fixture and integration tests passed on Windows, and the `net10.0-macos` platform target cross-compiled. Native macOS execution was not verified; Windows Native AOT could not be published because the C++ platform linker was unavailable. This fixture tests grouping index conversion, not the reflection-based grouping path resolver; it does not establish that the full property-path parser or folder-dialog application can publish under Native AOT.
