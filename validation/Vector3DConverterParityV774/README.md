# Vector3DConverter V774 validation recipe

Prepared but not executed. Root owns builds, tests, coverage and Git. The selected change repairs invariant parsing, inherited TypeConverter fallback behavior and genuine oblivious nullability metadata. Vector3D's discovery attribute already exists and is covered. Parsing/formatting remain delegated to the existing Vector3D implementation; this task does not certify its entire grammar.

Guidance is the retained dotnet/wpf v10.0.0 generated Vector3DConverter.cs, downloaded from https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media3D/Generated/Vector3DConverter.cs . Its MIT license is retained at ../Int32CollectionConversionParityV287/Guidance/LICENSE.TXT . Canonical XML is /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.xml.

From the repository root, with the configured dotnet CLI:

```sh
dotnet build validation/Vector3DConverterParityV774/Metadata/Metadata.csproj -c Release
dotnet build validation/Vector3DConverterParityV774/GenuineCaller/GenuineCaller.csproj -c Release -p:OfficialReferenceDirectory=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
dotnet build validation/Vector3DConverterParityV774/CallerHost/CallerHost.csproj -c Release
```

Build the real product for every supported framework using the root verification procedure and stage its isolated dependency closure at artifacts/vector3d-converter-v774/actor. Freeze and hash the GenuineCaller DLL before replaying it unchanged against product and genuine runtime actors. Reference assemblies are compilation/metadata inputs, never runtime actors.

```sh
dotnet validation/Vector3DConverterParityV774/Metadata/bin/Release/net10.0/Metadata.dll /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll /tmp/vector3d-reference.xml > /tmp/vector3d-reference.json
dotnet validation/Vector3DConverterParityV774/Metadata/bin/Release/net10.0/Metadata.dll artifacts/vector3d-converter-v774/actor/PresentationCore.dll /tmp/vector3d-product.xml > /tmp/vector3d-product.json
dotnet validation/Vector3DConverterParityV774/Metadata/bin/Release/net10.0/Metadata.dll compare /tmp/vector3d-reference.json /tmp/vector3d-product.json
dotnet validation/Vector3DConverterParityV774/CallerHost/bin/Release/net10.0/CallerHost.dll artifacts/vector3d-converter-v774/actor/PresentationCore.dll validation/Vector3DConverterParityV774/GenuineCaller/bin/Release/net10.0/Vector3DConverterReferenceCaller.dll Availability product
dotnet validation/Vector3DConverterParityV774/CallerHost/bin/Release/net10.0/CallerHost.dll artifacts/vector3d-converter-v774/actor/PresentationCore.dll validation/Vector3DConverterParityV774/GenuineCaller/bin/Release/net10.0/Vector3DConverterReferenceCaller.dll Run product
dotnet run --project validation/Vector3DConverterParityV774/FocusedTests/FocusedTests.csproj -c Release -- --coverage --coverage-output-format cobertura
```

Repeat host Availability and Run using the genuine runtime PresentationCore path and origin genuine. Preserve native availability failures as blockers, not successful behavioral parity. Retain stdout, stderr, exit status, binding identities and coverage artifacts. Compare metadata semantically, with positive whitespace and negative name/flags/parameter mutation controls. Apply the 98% line and branch gates to the entire actual src/RPF.PresentationCore/Media3D/Vector3DConverter.cs file, not changed lines or the aggregate report. Focused tests cover discovery, invariant parsing despite French culture, French formatting, inherited InstanceDescriptor conversion, unsupported types, null arguments, and all converter decision branches.
