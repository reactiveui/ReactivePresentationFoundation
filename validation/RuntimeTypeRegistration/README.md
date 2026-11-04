# Runtime type registration validation

This TUnit executable links the production WindowsBase registration sources and runs with reflection fallback disabled.
It isolates registration generation with minimal dependency-owner identity contracts; it does not claim full WPF API parity.
It verifies lazy generated owner initialization, static attached owners, CLR concurrency and cached failures, custom
TypeDescriptor converters, public Parse preservation, and explicit registration after a clear missing-registration error.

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
