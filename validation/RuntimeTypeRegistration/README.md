# Runtime type registration validation

This TUnit executable links the production WindowsBase registration sources and runs with reflection fallback disabled.
It isolates registration generation with minimal dependency-owner identity contracts; it does not claim full WPF API parity.
It verifies lazy generated owner initialization, static attached owners, CLR concurrency and cached failures, custom
TypeDescriptor converters, public Parse preservation, and explicit registration after a clear missing-registration error.
Provider lifecycle tests also cover a type provider installed before registration and later removed, plus a temporary
instance-specific provider. The registered-only converter path re-registers the type when the exposed provider reports
it unregistered; a provider can receive repeated registration calls while it continues to report the type unregistered.
It also checks registration and retry for a provider installed on one instance, including converter and property lookup.
The suite also checks same-thread converter lookup from a registration callback and retry after a registration failure.
It checks registered property-descriptor converter selection through the linked XAML helper. That focused check does
not execute the complete value serializer metadata and construction pipeline under Native AOT.

The generator also registers public methods on nameable types declaring dependency-property identity fields. A focused
test checks that the method metadata is available before the owner's static constructor runs and remains callable. The
JIT fixture tests switching to registered-only lookup after module initialization. Provider-projected reflection types,
owners not discoverable from fields or direct registration calls, inaccessible or open types, and types needed before generated module initialization
still require explicit registration. These linked fixtures do not exercise the full attached-descriptor pipeline.

The managed JIT fixture also characterizes the default .NET component-model provider's registration order. On Fedora 45,
its four tests pass under .NET 10.0.13 and .NET 11.0.0-rc.3.26522.148. A fresh type registers successfully; after ordinary
`TypeDescriptor.GetProperties` has inspected a different type, `TypeDescriptor.RegisterType<T>()` leaves it unregistered
and registered-property lookup throws. This matches the early return for an existing metadata entry in the [.NET 10
provider](https://github.com/dotnet/runtime/blob/v10.0.13/src/libraries/System.ComponentModel.TypeConverter/src/System/ComponentModel/ReflectTypeDescriptionProvider.cs)
and [.NET 11 provider](https://github.com/dotnet/runtime/blob/v11.0.0/src/libraries/System.ComponentModel.TypeConverter/src/System/ComponentModel/ReflectTypeDescriptionProvider.cs).
The characterization does not resolve the RPF writer's late-registration failure, verify Windows, or establish Native AOT support.

The focused `ReflectionTypeInputTests` check exact input identity, current provider projections and registration retry,
including a provider that reenters during converter registration. The complete fixture passed 27 tests on Windows
managed and under strict Fedora Linux Native AOT with the generator enabled. This is an isolated registry check and
does not establish complete descriptor or dialog Native AOT support.

`ReflectionTypeAttributeTests` also exercises direct and inherited attributes on current provider projections using
the same reflection operation as the attached descriptor. The complete strict Linux Native AOT fixture passed 28 tests;
the complete attached-descriptor attribute pipeline is not part of this fixture.

```powershell
dotnet run --project validation/RuntimeTypeRegistration -c Release
dotnet publish validation/RuntimeTypeRegistration -c Release -r win-x64
./validation/RuntimeTypeRegistration/bin/Release/net10.0/win-x64/publish/RuntimeTypeRegistration.exe
dotnet run --project validation/RuntimeTypeRegistration/Jit -c Release
```

Use the equivalent `linux-x64` or `osx-arm64` runtime identifier on those hosts. Native AOT builds treat trimming and
AOT compiler warnings as errors. No trimming/AOT warning suppressions are used.

Windows and Linux verification: seven tests passed in each published win-x64 and linux-x64 Native AOT executable. The separate ordinary JIT
project passed two tests on Windows and Linux, proving that an unregistered private owner still initializes and a
dynamically installed TypeDescriptor converter remains visible. Generator-driver regressions live in
`validation/RuntimeRegistrationGeneratorTests`.

Linux verification used the Fedora WSL toolchain at `/opt/rpf/dotnet`, with isolated artifacts under
`/home/rpf/validation/runtime-registration-native`. `MinVerSkip=true`, `EnableSourceControlManagerQueries=false`, and
`EnableSourceLink=false` avoided scanning the Windows-mounted repository for build metadata; all analyzers remained enabled.
macOS was not available for this validation.

For the provider-restoration change, the registered-only suite passed 10 tests on Windows and 10 in a strict
linux-x64 Native AOT executable on Fedora. The ordinary Windows JIT suite passed two tests. A Windows Native AOT
publish could not find a platform linker; the macOS target cross-compiled, but native macOS execution was not tested.
The subsequent reentry and failure-retry change passed 12 registered-only tests on Windows and 12 tests in a strict
Linux Native AOT executable on Fedora.
