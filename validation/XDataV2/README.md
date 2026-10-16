# XData focused validation

This folder keeps the public metadata reader, behavior probe, focused tests and
captured JSON observations for `System.Windows.Markup.XData`. The metadata
comparison reads only selected public declarations and attributes from the
WindowsDesktop 10.0.13 reference assembly and the RPF product assembly. It does
not load or execute Microsoft's reference assembly. The behavior probe is
compiled against the genuine WindowsDesktop 10.0.13 reference assembly, then
the same compiled program is run against the official managed WindowsDesktop
10.0.12 runtime asset and RPF's `System.Xaml.dll`.

## Reproduction

From the repository root, use the official runtime DLL extracted from the
WindowsDesktop 10.0.12 `Microsoft.WindowsDesktop.App.Runtime.win-x64` package.
Set `OFFICIAL_XAML` to that extracted file; the DLL and package are local
inputs, not committed files.

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
OFFICIAL_XAML=/absolute/path/to/extracted/System.Xaml.dll

# Compile the unchanged probe against the genuine 10.0.13 reference assembly.
dotnet build validation/XDataV2/Probe.csproj -c Release -m:1 \
  -p:SystemXamlPath=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.dll

# Run the same probe once with the official managed runtime assembly staged.
cp "$OFFICIAL_XAML" \
  validation/XDataV2/bin/Release/net10.0/System.Xaml.dll
COMPlus_ReadyToRun=0 dotnet validation/XDataV2/bin/Release/net10.0/Probe.dll \
  > validation/XDataV2/records/official-observations.json

# Replace only the staged assembly and run the unchanged probe against RPF.
cp src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll \
  validation/XDataV2/bin/Release/net10.0/System.Xaml.dll
COMPlus_ReadyToRun=0 dotnet validation/XDataV2/bin/Release/net10.0/Probe.dll \
  > validation/XDataV2/records/rpf-observations.json
cmp validation/XDataV2/records/official-observations.json \
  validation/XDataV2/records/rpf-observations.json
```

Reference metadata was captured separately without target execution. For
example, with the SDK and reference packs used for these records:

```sh
dotnet run --project validation/XDataV2/Metadata/Metadata.csproj -- \
  /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0 \
  /workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0 \
  /workspace/toolchains/dotnet/sdk/10.0.401/Microsoft.Reflection.MetadataLoadContext.dll \
  /tmp/xdata-official-metadata.json \
  /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.dll
dotnet run --project validation/XDataV2/Metadata/Metadata.csproj -- \
  /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0 \
  /workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0 \
  /workspace/toolchains/dotnet/sdk/10.0.401/Microsoft.Reflection.MetadataLoadContext.dll \
  /tmp/xdata-rpf-metadata.json \
  src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll
```

The retained files are
[`reference-metadata.json`](records/reference-metadata.json) and
[`rpf-metadata.json`](records/rpf-metadata.json).

The focused TUnit project references the built RPF product and imports the
repository analyzer policy. Its seven focused tests cover public shape and
nullability, lazy parsing and errors, generated reader settings, supplied
reader identity and position, cache invalidation, and caller-owned reader
lifetime. To run the same focused suite and collect Cobertura coverage:

```sh
dotnet build src/RPF.System.Xaml/RPF.System.Xaml.csproj -c Release -f net10.0 -m:1
dotnet run --project validation/XDataV2/FocusedTests/FocusedTests.csproj -c Release -- \
  --coverage --coverage-output-format cobertura \
  --coverage-output coverage.cobertura.xml \
  --results-directory /workspace/ReactivePresentationFoundation/artifacts/xdata-v2-coverage
```

The focused tests passed **7/7** with strict analyzer settings. The retained
coverage receipt reports **8/8 executable lines and 2/2 branches (100% each)**
for `src/RPF.System.Xaml/Markup/XData.cs`, meeting the 98% gate. The root
verification was rerun successfully. The actual product DLL build completed
with zero warnings and zero errors. Coverage applies to the executable source
points in that one file, not the whole assembly or repository.

## Retained records and limits

- [`Program.cs`](Program.cs) is the unchanged runtime probe source.
- [`FocusedTests/XDataTests.cs`](FocusedTests/XDataTests.cs) contains the seven
  focused contract tests.
- [`records/official-observations.json`](records/official-observations.json)
  and [`records/rpf-observations.json`](records/rpf-observations.json) contain
  the probe results; the 30 runtime cases plus one metadata observation compare byte-for-byte.
- [`records/reference-metadata.json`](records/reference-metadata.json) and
  [`records/rpf-metadata.json`](records/rpf-metadata.json) capture selected
  public API shape and metadata. The reference record identifies the exact
  WindowsDesktop 10.0.13 assembly path and SHA-256.
- [`../../artifacts/xdata-v2-coverage/receipt.json`](../../artifacts/xdata-v2-coverage/receipt.json)
  records the scoped coverage counts and input hashes.

These managed observations do not certify native Windows WPF behavior,
automatic `x:XData` parsing by RPF, arbitrary markup-extension support, or a
framework XML loading path. `XData` stores or exposes XML input; applications
remain responsible for consuming its reader.
