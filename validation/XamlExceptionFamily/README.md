# XAML exception family contract validation

This validation covers `System.Xaml.XamlInternalException`,
`XamlObjectWriterException` and `XamlSchemaException`, including the exercised
inherited `XamlException` state. The metadata probe uses `MetadataLoadContext`
to read selected public/protected declarations without inspecting Microsoft
implementation bodies. The behavior caller is compiled against the genuine
reference assembly. The host loads a selected managed implementation and then
executes that same caller unchanged.

## Reference provenance

The metadata baseline is `Microsoft.WindowsDesktop.App.Ref` 10.0.13:

- Reference: `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.dll`
- Assembly SHA256: `84ed34ca62f1121c29d608f5907648a06150f24037b054db562f6b9ec013990f`
- Retained declarations: [reference-metadata-10.0.13.json](records/reference-metadata-10.0.13.json)

The distinct behavior oracle is the official
`Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.12 package:

- [NuGet package](https://api.nuget.org/v3-flatcontainer/microsoft.windowsdesktop.app.runtime.win-x64/10.0.12/microsoft.windowsdesktop.app.runtime.win-x64.10.0.12.nupkg)
- Package SHA256: `68bce56d2402969d82ac77fbd2b2a54f55fda86ea060366e6ddb832353dab80a`
- Package entry: `runtimes/win-x64/lib/net10.0/System.Xaml.dll`
- Assembly SHA256: `dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48`
- Retained observations: [oracle-runtime-10.0.12.json](records/oracle-runtime-10.0.12.json)

[oracle-inputs.json](records/oracle-inputs.json) identifies the package,
reference, XML documentation, runtime and reference-compiled caller inputs.
The unchanged caller SHA256 is
`746edfb91e0b21bf23532a69c37fc32cb6f485dde7e8ae65489ed4899ac491e3`.
The official managed code runs on Linux .NET 10 with `COMPlus_ReadyToRun=0`.
It does not establish native Windows execution, 10.0.13 runtime behavior or
localized satellite resources. Serialization calls use `SerializationInfo`
and the protected constructor directly, without `BinaryFormatter`.

## Reproduction

Run from the repository root with the same reference assets available. The
metadata probe creates new files, so choose unused output paths. Build the
caller once against the genuine reference and reuse its DLL for every host
execution; do not recompile it against a candidate.

```sh
REF_DIR=/absolute/path/to/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
CORE_REF_DIR=/absolute/path/to/microsoft.netcore.app.ref/10.0.13/ref/net10.0
OFFICIAL_XAML=/absolute/path/to/official-10.0.12/System.Xaml.dll
MLC=/workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll

DOTNET_PROCESSOR_COUNT=2 dotnet build src/RPF.System.Xaml/RPF.System.Xaml.csproj \
  -c Release -f net10.0 -m:1 -p:UseSharedCompilation=false
DOTNET_PROCESSOR_COUNT=2 dotnet build validation/XamlExceptionFamily/Module/Module.csproj \
  -c Debug -m:1 -p:UseSharedCompilation=false
dotnet build validation/XamlExceptionFamily/Oracle/Oracle.csproj -c Release
dotnet build validation/XamlExceptionFamily/Host/Host.csproj -c Release

PRODUCT_XAML="$PWD/src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll"
MODULE_XAML="$PWD/validation/XamlExceptionFamily/Module/bin/Debug/net10.0/System.Xaml.dll"
CALLER="$PWD/validation/XamlExceptionFamily/Oracle/bin/Release/net10.0/Oracle.dll"
HOST="$PWD/validation/XamlExceptionFamily/Host/bin/Release/net10.0/Host.dll"

dotnet run -c Release --project validation/XamlExceptionFamily/Metadata/Metadata.csproj -- \
  "$REF_DIR" "$CORE_REF_DIR" "$MLC" /tmp/family-reference.json
dotnet run -c Release --project validation/XamlExceptionFamily/Metadata/Metadata.csproj -- \
  "$REF_DIR" "$CORE_REF_DIR" "$MLC" /tmp/family-module-metadata.json "$MODULE_XAML"
dotnet run -c Release --project validation/XamlExceptionFamily/Metadata/Metadata.csproj -- \
  "$REF_DIR" "$CORE_REF_DIR" "$MLC" /tmp/family-product-metadata.json "$PRODUCT_XAML"
jq -e -s 'map(.contractSha256) | unique | length == 1' \
  /tmp/family-reference.json /tmp/family-module-metadata.json /tmp/family-product-metadata.json

sha256sum "$CALLER" > /tmp/family-caller-before.sha256
COMPlus_ReadyToRun=0 dotnet "$HOST" "$OFFICIAL_XAML" "$CALLER" > /tmp/family-official.json
COMPlus_ReadyToRun=0 dotnet "$HOST" "$MODULE_XAML" "$CALLER" > /tmp/family-module.json
COMPlus_ReadyToRun=0 dotnet "$HOST" "$PRODUCT_XAML" "$CALLER" > /tmp/family-product.json
sha256sum -c /tmp/family-caller-before.sha256
cmp /tmp/family-official.json /tmp/family-module.json
cmp /tmp/family-official.json /tmp/family-product.json
```

The oracle project currently names the local genuine reference path in its
project file; adjust that asset path for another machine. The normalized
metadata hash excludes input paths and binary hashes while retaining recorded
flags, attributes, parameter names, modifiers, nullable positions and declared
member shape. The module links the actual three exception source files and
`XamlException.cs` directly. Its observations are separate from those of the
composed product. The one-line observation JSON is compared byte for byte.

The focused test uses the actual product, not the source-linked module. For a
fresh local run, pin the selected product identity before building the test;
`--pin-actor` writes `records/actor-identity.json`, so use a disposable checkout
when preserving the retained records:

```sh
dotnet run -c Release --project validation/XamlExceptionFamily/Evidence/Evidence.csproj -- \
  "$PWD" "$PRODUCT_XAML" --pin-actor
DOTNET_PROCESSOR_COUNT=2 dotnet build validation/XamlExceptionFamily/FocusedTests/FocusedTests.csproj \
  -c Debug -m:1 -p:UseSharedCompilation=false -p:CandidateXamlPath="$PRODUCT_XAML"
COMPlus_ReadyToRun=0 dotnet validation/XamlExceptionFamily/FocusedTests/bin/Debug/net10.0/FocusedTests.dll \
  --coverage --coverage-output-format cobertura \
  --coverage-output coverage.cobertura.xml \
  --results-directory "$PWD/artifacts/xaml-exception-family-reproduced"
dotnet run --project validation/ChangedCodeCoverage -- \
  --source-root "$PWD" \
  --report artifacts/xaml-exception-family-reproduced/coverage.cobertura.xml \
  --receipt artifacts/xaml-exception-family-reproduced/coverage-receipt.json \
  --file src/RPF.System.Xaml/XamlInternalException.cs \
  --file src/RPF.System.Xaml/XamlObjectWriterException.cs \
  --file src/RPF.System.Xaml/XamlSchemaException.cs
```

## Compared behavior and results

Each type has three public constructors (default, message, message/cause) and
the protected `(SerializationInfo info, StreamingContext context)` constructor.
The metadata comparison includes their canonical oblivious nullable metadata
and confirms there are no additional declared public/protected methods or
properties.

For each type, the caller checks default construction and four messages
(`null`, empty, `error`, and punctuation/newline/format-like text), both
message overloads and null/non-null causes under `en-US`, `fr-FR` and `ar-SA`.
It crosses inherited line values `int.MinValue`, `-1`, `0`, `1`, `int.MaxValue`
with positions `-1`, `0`, `1`. This produces 2,313 construction and inherited
state observations in total. Observations include message, HResult, cause
message and identity, coordinates, `Source`, `HelpLink`, `Data` contents and
stable dictionary identity. The internal exception's public constructors add
`Internal XAML system error: ` even for null/empty messages; the other two
forward messages without that prefix.

Three additional serialization matrices check entries and restoration, null
input/output, and missing `Line`, `Offset`, `Message` and `ClassName` records.
Null inputs/outputs throw `ArgumentNullException`; missing `Line`, `Offset`
or `Message` throws `SerializationException`, while missing `ClassName`
succeeds. Restoration preserves the stored internal-exception message without
adding another prefix.

Recorded results in [comparison.json](records/comparison.json):

- Complete recorded public/protected metadata matches the 10.0.13 reference
  for both [module](records/candidate-metadata.json) and
  [product](records/product-metadata.json). The contract SHA256 is
  `d6a0baf3cb46a881cf92093a1eaf3123259194cf36c54ecdc2f858a077b054c8`.
- All observations from the unchanged caller are byte-identical between the
  genuine 10.0.12 oracle, [module](records/candidate-observations.json) and
  [product](records/product-observations.json).
- The shared strict net10.0 Release product build completed in 6.62 seconds
  with zero warnings and errors. The retained [build log](records/product-build/build.log.gz)
  and before/after source checks are under [product-build](records/product-build/).
- The tested immutable product actor SHA256 is
  `dc8708f2c1ea4ef6658edc2bbb450acb9f270a98b5b4718fa1aeafa9c3cb8aa7`.
  [actor-identity.json](records/actor-identity.json) also pins its PDB and MVID.
  The test checks the staged DLL path and loaded MVID before replaying the caller.
- The implementation run and independent root run each passed 1/1 focused
  tests with zero failures or skips. The root [run log](records/root/run.log.gz),
  [coverage report](records/root/coverage.cobertura.xml.gz) and
  [execution immutability check](records/root/execution-after-check.txt) retain
  the independent replay evidence.
- The coverage receipt embedded in [comparison.json](records/comparison.json)
  selects exactly the three entire new source files: 24/24 executable lines
  (100%), eight per file, without exclusions or source ranges. The independent
  [root receipt](records/root/coverage-receipt.json) also reports 24/24.
  Reported branches are 0/0; branch coverage is not applicable and its percentage
  is null. The 98% whole-file gate passed.

The collector's aggregate percentage includes other code in the composed
assembly and caller. The selected-file receipts establish coverage for these
three exception files. [SHA256SUMS](records/SHA256SUMS),
[prelaunch-sha256.txt](records/prelaunch-sha256.txt) and
[postlaunch-sha256-verification.txt](records/postlaunch-sha256-verification.txt)
identify the retained artifacts and execution immutability checks.

These results establish the scoped exception contracts and observed inherited
behavior. They do not claim parser, schema or object-writer integration,
complete XAML loader parity, native Windows behavior, localized resources or
the 10.0.13 managed runtime.
