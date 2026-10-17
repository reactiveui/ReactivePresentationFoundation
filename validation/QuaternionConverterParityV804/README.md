# QuaternionConverter V804 validation recipe

Verified on 2026-10-17: root strict product builds passed on net8.0, net9.0, net10.0 and net11.0 with zero warnings and errors; all four harness builds passed. The three focused TUnit tests passed, and whole-converter coverage passed at 10/10 lines and 12/12 branches. Full five-row declared metadata including effective nullability matched; whitespace-positive and name/flags/parameter-negative semantic controls behaved as intended. Frozen caller product Availability and Run exited 0; genuine Availability and Run exited 1 in DirectWriteForwarder because api-ms-win-crt-heap-l1-1-0.dll was unavailable. Native parity remains HOLD, with no genuine behavioral goldens. Caller and actor integrity checks passed. See docs/validation/quaternion-conversion-2026-10-17/README.md for retained evidence. Root owns builds, tests, coverage and Git. The selected change repairs invariant parsing, inherited TypeConverter fallback behavior and genuine oblivious nullability metadata. Quaternion's discovery attribute already exists and is covered. Parsing/formatting remain delegated to the existing Quaternion implementation; this task does not certify its entire grammar.

Guidance is the retained dotnet/wpf v10.0.0 generated QuaternionConverter.cs, downloaded from https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media3D/Generated/QuaternionConverter.cs . Its MIT license is retained at ../Int32CollectionConversionParityV287/Guidance/LICENSE.TXT . Canonical XML is /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.xml.

From the repository root, with the configured dotnet CLI:

```sh
dotnet build validation/QuaternionConverterParityV804/Metadata/Metadata.csproj -c Release
dotnet build validation/QuaternionConverterParityV804/GenuineCaller/GenuineCaller.csproj -c Release -p:OfficialReferenceDirectory=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
dotnet build validation/QuaternionConverterParityV804/CallerHost/CallerHost.csproj -c Release
```

Build the real product for every supported framework using the root verification procedure and stage its isolated dependency closure at artifacts/quaternion-converter-v804/actor. Freeze and hash the GenuineCaller DLL before replaying it unchanged against product and genuine runtime actors. Reference assemblies are compilation/metadata inputs, never runtime actors.

```sh
dotnet validation/QuaternionConverterParityV804/Metadata/bin/Release/net10.0/Metadata.dll /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll /tmp/quaternion-reference.xml > /tmp/quaternion-reference.json
dotnet validation/QuaternionConverterParityV804/Metadata/bin/Release/net10.0/Metadata.dll artifacts/quaternion-converter-v804/actor/PresentationCore.dll /tmp/quaternion-product.xml > /tmp/quaternion-product.json
dotnet validation/QuaternionConverterParityV804/Metadata/bin/Release/net10.0/Metadata.dll compare /tmp/quaternion-reference.json /tmp/quaternion-product.json
dotnet validation/QuaternionConverterParityV804/CallerHost/bin/Release/net10.0/CallerHost.dll artifacts/quaternion-converter-v804/actor/PresentationCore.dll validation/QuaternionConverterParityV804/GenuineCaller/bin/Release/net10.0/QuaternionConverterReferenceCaller.dll Availability product
dotnet validation/QuaternionConverterParityV804/CallerHost/bin/Release/net10.0/CallerHost.dll artifacts/quaternion-converter-v804/actor/PresentationCore.dll validation/QuaternionConverterParityV804/GenuineCaller/bin/Release/net10.0/QuaternionConverterReferenceCaller.dll Run product
dotnet run --project validation/QuaternionConverterParityV804/FocusedTests/FocusedTests.csproj -c Release -- --coverage --coverage-output-format cobertura
```

Repeat host Availability and Run using the genuine runtime PresentationCore path and origin genuine. Preserve native availability failures as blockers, not successful behavioral parity. Retain stdout, stderr, exit status, binding identities and coverage artifacts. Compare metadata semantically, with positive whitespace and negative name/flags/parameter mutation controls. Apply the 98% line and branch gates to the entire actual src/RPF.PresentationCore/Media3D/QuaternionConverter.cs file, not changed lines or the aggregate report. Focused tests cover discovery, invariant parsing despite French culture, French formatting, inherited InstanceDescriptor conversion, unsupported types, null arguments, and all converter decision branches.
