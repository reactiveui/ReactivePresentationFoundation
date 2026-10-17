# Reproducing the canonical evidence

These commands operate only on the isolated canonical caller and metadata tools. Run them from `/workspace/ReactivePresentationFoundation/validation/XamlXmlReaderParity`. Rebuilding changes the original caller identity; use the frozen capsules when validating a future implementation.

Build with the default ReadyToRun setting:

```sh
env -u COMPlus_ReadyToRun DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build Oracle/Oracle.csproj -c Release --nologo
env -u COMPlus_ReadyToRun DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build Metadata/Metadata.csproj -c Release --nologo
```

After each caller build, replace the compiler-copied reference binary with the genuine runtime binary before executing any reader case:

```sh
cp /workspace/ReactivePresentationFoundation/artifacts/reference-extension-oracle/System.Xaml.dll /workspace/ReactivePresentationFoundation/artifacts/reference-extension-oracle/WindowsBase.dll Oracle/bin/Release/net10.0/
```

The genuine runtime DLL SHA must be `dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48`, not the reference SHA `84ed34ca62f1121c29d608f5907648a06150f24037b054db562f6b9ec013990f`.

Execute genuine cases with ReadyToRun disabled, preserving raw child output:

```sh
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet Oracle/bin/Release/net10.0/XamlXmlReaderParity.Canonical.dll write-inputs Inputs
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet Oracle/bin/Release/net10.0/XamlXmlReaderParity.Canonical.dll collect records/canonical
```

Metadata targets are loaded only into `MetadataLoadContext`:

```sh
env -u COMPlus_ReadyToRun DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet Metadata/bin/Release/net10.0/Metadata.dll /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0 /workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0 /workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll records/new-canonical-metadata.json
env -u COMPlus_ReadyToRun DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet Metadata/bin/Release/net10.0/Metadata.dll summarize records
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet Oracle/bin/Release/net10.0/XamlXmlReaderParity.Canonical.dll freeze records
env -u COMPlus_ReadyToRun DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet Metadata/bin/Release/net10.0/Metadata.dll verify-capsule records
```

The metadata output uses `FileMode.CreateNew`; it will not overwrite an original metadata record. Never overwrite the committed genuine expectations during candidate execution. Keep native/host failures as raw failures; they are not permission to replace the oracle.
