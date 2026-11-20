# Animation converter Native AOT validation

This TUnit fixture links the production `KeyTime`, `RepeatBehavior`, and `Duration` implementations and the runtime type registry. It verifies culture-sensitive conversions, late type and instance providers, `TypeDescriptor.AddAttributes`, provider removal, and forwarding of the caller's context and culture. It also checks registered instance-property descriptors, type and instance provider replacement and removal, registered CLR property lookup, and inherited static-field metadata. The fixture disables the assembly-wide registration generator so it can exercise these bounded paths independently of the remaining full-application AOT regression.

Converter lookup in registered-only mode also accepts types registered directly with `TypeDescriptor`, and a registered instance provider can supply a converter without registering the type through RPF. Seven converter cases pass on Fedora 45 in each of the two managed modes and in a strict Native AOT executable, including direct type registration, type and instance providers, and rejection of an unregistered instance. Windows execution of this change and the full folder-dialog AOT publish remain unverified.

```sh
dotnet publish validation/AnimationConverterAot/AnimationConverterAot.csproj -c Release -r linux-x64 --self-contained true
./validation/AnimationConverterAot/bin/Release/net10.0/linux-x64/publish/AnimationConverterAot
dotnet run --project validation/AnimationConverterAot/AnimationConverterAot.csproj -c Release -p:PublishAot=false -p:IsAotCompatible=false
dotnet run --project validation/AnimationConverterAot/AnimationConverterAot.csproj -c Release -p:PublishAot=false -p:IsAotCompatible=false -p:DefineConstants=RPF_REGISTERED_TYPES_ONLY
dotnet publish validation/AnimationConverterAot/AnimationConverterAot.csproj -c Release -r linux-x64 --self-contained true -p:RPFStrictTypeDescriptor=true
./validation/AnimationConverterAot/bin/Release/net10.0/linux-x64/publish/AnimationConverterAot --treenode-filter '/*/*/PropertyDescriptorTests/RegisteredInstancePropertiesAreAvailable'
```

The strict switch run above covers the first registered instance lookup. The full provider replacement test still fails on Windows .NET 10.0.13 and Linux Native AOT .NET 10.0.14 after a type provider is removed because the framework's extended registered descriptor throws `NotImplementedException`; the relaxed registered-only fixture exercises the complete provider sequence.

The additive `RuntimeTypeRegistry.GetPropertiesForType` uses the current type provider in either discovery mode. Two focused tests for direct .NET type registration and type-provider replacement and removal pass under the strict switch on Windows and in a Fedora Linux Native AOT executable. These tests do not exercise collection-view type inference or the full framework.

The registered-only custom-type reader test exercises distinct wrapper identities, repeated reads, replacement, null results and exception propagation in a strict Fedora Linux Native AOT executable. Its metadata is explicitly preserved by the fixture; it does not establish that arbitrary custom `Type` implementations preserve metadata automatically.

The strict `linux-x64` Native AOT executable passed on Fedora 45 WSL, and both managed modes passed on Windows. The Windows Native AOT publish could not run because the C++ platform linker was unavailable. A `net10.0-macos` platform build cross-compiled on Windows; native macOS execution was not verified. This fixture does not establish Native AOT support for the full framework or folder-dialog application.
