# Point4DConverter V766 validation recipe

Prepared but not executed. Root owns builds, tests, coverage and Git. The selected change repairs invariant parsing, inherited TypeConverter fallback behavior and genuine oblivious nullability metadata. Point4D's discovery attribute already exists and is covered. Parsing/formatting remain delegated to the existing Point4D implementation; this task does not certify its entire grammar.

Guidance is the retained dotnet/wpf v10.0.0 generated Point4DConverter.cs, downloaded from https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media3D/Generated/Point4DConverter.cs . Its MIT license is retained at ../Int32CollectionConversionParityV287/Guidance/LICENSE.TXT . Canonical XML is /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.xml.

From the repository root, with the configured dotnet CLI:

```sh
dotnet build validation/Point4DConverterParityV766/Metadata/Metadata.csproj -c Release
dotnet build validation/Point4DConverterParityV766/GenuineCaller/GenuineCaller.csproj -c Release -p:OfficialReferenceDirectory=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
dotnet build validation/Point4DConverterParityV766/CallerHost/CallerHost.csproj -c Release
```

Build the real product for every supported framework using the root verification procedure and stage its isolated dependency closure at artifacts/point4d-converter-v766/actor. Freeze and hash the GenuineCaller DLL before replaying it unchanged against product and genuine runtime actors. Reference assemblies are compilation/metadata inputs, never runtime actors.

```sh
dotnet validation/Point4DConverterParityV766/Metadata/bin/Release/net10.0/Metadata.dll /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll /tmp/point4d-reference.xml > /tmp/point4d-reference.json
dotnet validation/Point4DConverterParityV766/Metadata/bin/Release/net10.0/Metadata.dll artifacts/point4d-converter-v766/actor/PresentationCore.dll /tmp/point4d-product.xml > /tmp/point4d-product.json
dotnet validation/Point4DConverterParityV766/Metadata/bin/Release/net10.0/Metadata.dll compare /tmp/point4d-reference.json /tmp/point4d-product.json
dotnet validation/Point4DConverterParityV766/CallerHost/bin/Release/net10.0/CallerHost.dll artifacts/point4d-converter-v766/actor/PresentationCore.dll validation/Point4DConverterParityV766/GenuineCaller/bin/Release/net10.0/Point4DConverterReferenceCaller.dll Availability product
dotnet validation/Point4DConverterParityV766/CallerHost/bin/Release/net10.0/CallerHost.dll artifacts/point4d-converter-v766/actor/PresentationCore.dll validation/Point4DConverterParityV766/GenuineCaller/bin/Release/net10.0/Point4DConverterReferenceCaller.dll Run product
dotnet run --project validation/Point4DConverterParityV766/FocusedTests/FocusedTests.csproj -c Release -- --coverage --coverage-output-format cobertura
```

Repeat host Availability and Run using the genuine runtime PresentationCore path and origin genuine. Preserve native availability failures as blockers, not successful behavioral parity. Retain stdout, stderr, exit status, binding identities and coverage artifacts. Compare metadata semantically, with positive whitespace and negative name/flags/parameter mutation controls. Apply the 98% line and branch gates to the entire actual src/RPF.PresentationCore/Media3D/Point4DConverter.cs file, not changed lines or the aggregate report. Focused tests cover discovery, invariant parsing despite French culture, French formatting, inherited InstanceDescriptor conversion, unsupported types, null arguments, and all converter decision branches.
