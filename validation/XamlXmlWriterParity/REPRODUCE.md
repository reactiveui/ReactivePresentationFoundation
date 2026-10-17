# Reproduce the genuine XamlXmlWriter evidence

Work only in `/workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity`. These are isolated validation builds; no product build/test or Git command is involved. Final output files use CreateNew and must never be overwritten.

The caller was compiled with SDK 11.0.100-rc.2.26504.105 targeting net10.0, against Microsoft.WindowsDesktop.App.Ref 10.0.13 metadata. Build first, then always replace the compiler-copied reference binaries before executing the caller:

```sh
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build Oracle/Oracle.csproj -c Release --nologo
cp /workspace/ReactivePresentationFoundation/artifacts/reference-extension-oracle/System.Xaml.dll /workspace/ReactivePresentationFoundation/artifacts/reference-extension-oracle/WindowsBase.dll Oracle/bin/Release/net10.0/
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet Oracle/bin/Release/net10.0/XamlXmlWriterParity.CanonicalV105.dll collect records/new-genuine.json
```

Main checks genuine System.Xaml and full WindowsBase SHA256 and requires COMPlus_ReadyToRun=0. It explicitly loads WindowsBase from the caller directory to prevent fallback to the shared framework's facade. Both genuine binaries originate from the retained 10.0.12 runtime package, with input pins in `records/oracle-inputs.sha256`.

To reproduce the exact caller, extract `records/frozen-caller/canonical-v105.tar.gz` at this directory (or a new isolated directory), replace System.Xaml/WindowsBase as above, and execute without rebuilding. Expected caller SHA256 is `2b5ffd1f5ddc75abbbc7f1dc247e304138fab2cb6d9bedda273490a9baa5d07d`; full MVID, PDB and source pins are in `records/frozen-caller-identity.json`. A different caller directory changes recorded loaded paths, so byte comparisons require the original path.

Metadata mode loads reference targets into MetadataLoadContext only; freeze mode reads own-caller PE/PDB metadata only:

```sh
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet Oracle/bin/Release/net10.0/XamlXmlWriterParity.CanonicalV105.dll metadata records/new-reference-contract.json
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet Oracle/bin/Release/net10.0/XamlXmlWriterParity.CanonicalV105.dll freeze records/new-caller-identity.json
sha256sum -c records/final-evidence.sha256
jq -r '.Documents[]|[.Hash,.Name]|join("  ")' records/frozen-caller-identity.json | sha256sum -c -
```

The final run and replay each exited 0 with empty stdout/stderr logs, generated 246 rows, and compared byte-identically. Earlier experiments are compressed under `records/exploratory` and are not final expectations. Preserve raw failures; a native/load failure is not authority to substitute product output for genuine output.
