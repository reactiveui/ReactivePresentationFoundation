# KeyInterop parity V1133

Adds the two canonical static conversions in RPF.WindowsBase and forwards KeyInterop through the actual WindowsBase facade. Conversion is a deterministic table operation with no native calls, keyboard service, layout lookup, or OS dependency.

## Sources

Pinned WPF tag v10.0.0, retained as unbuilt guidance under Guidance/:

- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Input/KeyInterop.cs
  SHA256 d98efdeef3eb935fc2e029081b6d03476f2994533793b4bbbfb3955acdb7ef15
- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/Shared/MS/Win32/NativeMethodsOther.cs
  SHA256 b55749f097b2766069e5b76e0318aebe130fa5bd67a1284fe3005da2bd6c27e8
- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/Shared/MS/Win32/NativeMethodsCLR.cs
  SHA256 852cee72b6b682749dcca83f3ac925941e49bca69f2022549b228fd63bcc9f63

The independently authored Expected.cs numeric table uses the canonical Key numeric ordering and [Win32 virtual-key specification](https://learn.microsoft.com/windows/win32/inputdev/virtual-key-codes), including OEM, IME, ABNT, browser and media ranges. It does not inspect or derive values from the candidate. Generic SHIFT/CONTROL/MENU map to left keys, while reverse conversions use left-specific virtual keys. None, LineFeed, System and DeadCharProcessed have no reverse virtual key.

## Verification commands

Run from the repository root, supplying an absolute actual candidate directory that contains the built WindowsBase facade, RPF.WindowsBase, RPF.Core and their runtime dependency closure:

```sh
dotnet build validation/KeyInteropParityV1133/Genuine/Genuine.csproj -c Release
dotnet build validation/KeyInteropParityV1133/CallerHost/CallerHost.csproj -c Release
dotnet validation/KeyInteropParityV1133/CallerHost/bin/Release/net10.0/CallerHost.dll "$CandidateDir" validation/KeyInteropParityV1133/Genuine/bin/Release/net10.0/KeyInterop.Genuine.dll
dotnet build validation/KeyInteropParityV1133/FocusedTests/FocusedTests.csproj -c Release -p:CandidateDir="$CandidateDir"
dotnet validation/KeyInteropParityV1133/FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-output-format cobertura
dotnet build validation/KeyInteropParityV1133/Metadata/Metadata.csproj -c Release
dotnet validation/KeyInteropParityV1133/Metadata/bin/Release/net10.0/Metadata.dll extract /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/WindowsBase.dll System.Windows.Input.KeyInterop > reference.raw.json
dotnet validation/KeyInteropParityV1133/Metadata/bin/Release/net10.0/Metadata.dll extract "$CandidateDir/RPF.WindowsBase.dll" System.Windows.Input.KeyInterop > candidate.raw.json
dotnet validation/KeyInteropParityV1133/Metadata/bin/Release/net10.0/Metadata.dll compare reference.raw.json candidate.raw.json
```

Genuine compiles directly against the genuine 10.0.13 WindowsBase reference assembly. CallerHost executes that caller against the supplied candidate closure, records paths/hashes/MVIDs, confirms facade forwarding, and rejects missing WPF dependencies rather than falling back. Reference assemblies are used for compilation and metadata inspection only; they are never executed.

The tests exercise all 256 virtual-key bytes, every named Key including aliases, every numeric Key from -256 through 512, and negative/large/extreme virtual-key and Key values. This covers every mapped switch arm and default path. Measure coverage for KeyInterop.cs and require at least 98% lines and branches; the recorded acceptance results are in docs/validation/key-interop-2026-10-17/README.md.

Metadata uses the existing generic V945 FullMetadata utility, retaining its complete public/protected metadata extraction, raw baseline, effective nullability comparison and leaf mutation rejection. Preserve both raw JSON outputs and compare output as evidence. This scope does not establish Windows runtime parity; the retained official implementation is not built or executed by this fixture.

