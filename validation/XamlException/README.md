# XamlException contract validation

This validation covers the `System.Xaml.XamlException` public/protected
contract and managed behavior exercised through independently written probes.
The metadata probe uses `MetadataLoadContext` to inspect the selected Microsoft
reference declarations only. It does not load Microsoft implementation bodies.
The behavior probe loads the selected managed assembly by path and calls its
public constructors and properties, protected coordinate setters through
reflection, and serialization methods. It does not inspect implementation
bodies or use native APIs.

## Reference provenance

The public API baseline is
`Microsoft.WindowsDesktop.App.Ref` 10.0.13:

- Reference: `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.dll`
- SHA256: `84ed34ca62f1121c29d608f5907648a06150f24037b054db562f6b9ec013990f`
- Retained metadata: [reference-metadata-10.0.13.json](records/reference-metadata-10.0.13.json)

Behavioral evidence uses the available official
`Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.12 package:

- NuGet package URL: `https://api.nuget.org/v3-flatcontainer/microsoft.windowsdesktop.app.runtime.win-x64/10.0.12/microsoft.windowsdesktop.app.runtime.win-x64.10.0.12.nupkg`
- Package SHA256: `68bce56d2402969d82ac77fbd2b2a54f55fda86ea060366e6ddb832353dab80a`
- Package entry: `runtimes/win-x64/lib/net10.0/System.Xaml.dll`
- Extracted assembly SHA256: `dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48`
- Retained observation: [oracle-runtime-10.0.12.json](records/oracle-runtime-10.0.12.json)

The managed oracle runs on Linux .NET 10 with `COMPlus_ReadyToRun=0`. Its
English message results and observed cultures do not establish localized
satellite-resource behavior. The 10.0.12 execution does not establish 10.0.13
runtime behavior. The validation executes serialization records and the
protected serialization constructor directly; it does not use
`BinaryFormatter`.

## Reproduction

The reference assemblies and extracted managed runtime are local inputs. Set
the paths below to those same package assets. Restore/build the small probes,
then capture reference and product observations:

```sh
REF_DIR=/absolute/path/to/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
CORE_REF_DIR=/absolute/path/to/microsoft.netcore.app.ref/10.0.13/ref/net10.0
OFFICIAL_XAML=/absolute/path/to/official-10.0.12/System.Xaml.dll
MLC=/workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll

dotnet run -c Release --project validation/XamlException/Metadata/Metadata.csproj -- \
  "$REF_DIR" "$CORE_REF_DIR" "$MLC" /tmp/xaml-exception-reference.json
dotnet run -c Release --project validation/XamlException/Metadata/Metadata.csproj -- \
  "$REF_DIR" "$CORE_REF_DIR" "$MLC" /tmp/xaml-exception-candidate-metadata.json \
  src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll
jq -e --slurpfile candidate /tmp/xaml-exception-candidate-metadata.json \
  '.contractSha256 == $candidate[0].contractSha256' \
  validation/XamlException/records/reference-metadata-10.0.13.json

COMPlus_ReadyToRun=0 dotnet run -c Release --project validation/XamlException/Oracle/Oracle.csproj -- \
  "$OFFICIAL_XAML" > /tmp/xaml-exception-official.json
COMPlus_ReadyToRun=0 dotnet run -c Release --project validation/XamlException/Oracle/Oracle.csproj -- \
  src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll \
  > /tmp/xaml-exception-candidate.json

cmp /tmp/xaml-exception-official.json /tmp/xaml-exception-candidate.json
```

The metadata program emits one-line JSON. The `jq` check compares the normalized
contract hash; input paths and binary hashes are excluded from that hash, while
member flags, attributes, parameter names, modifiers and nullable positions
are retained. The managed oracle emits one-line JSON, so `cmp` directly checks
byte identity. The retained run records are
[candidate-metadata.json](records/candidate-metadata.json),
[candidate-observations.json](records/candidate-observations.json), and
[comparison.json](records/comparison.json).

For the source-linked implementation and focused test module, build the product
first, then use the isolated projects:

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet build src/RPF.System.Xaml/RPF.System.Xaml.csproj \
  -c Release -m:1 -p:UseSharedCompilation=false
DOTNET_PROCESSOR_COUNT=2 dotnet build validation/XamlException/Module/Module.csproj \
  -c Debug -m:1 -p:UseSharedCompilation=false
DOTNET_PROCESSOR_COUNT=2 dotnet build validation/XamlException/FocusedTests/FocusedTests.csproj \
  -c Debug -m:1 -p:UseSharedCompilation=false
dotnet validation/XamlException/FocusedTests/bin/Debug/net10.0/FocusedTests.dll \
  --coverage --coverage-output-format cobertura \
  --coverage-output coverage.cobertura.xml \
  --results-directory "$PWD/artifacts/xaml-exception-v2/coverage"
dotnet run --project validation/ChangedCodeCoverage -- \
  --source-root "$PWD" \
  --report artifacts/xaml-exception-v2/coverage/coverage.cobertura.xml \
  --receipt artifacts/xaml-exception-v2/reproduced-receipt.json \
  --file src/RPF.System.Xaml/XamlException.cs
```

The validation run recorded a zero-warning, zero-error strict Debug module build and
six passing focused tests with zero skipped. Coverage applies to the whole
source-linked `XamlException.cs`: 37/37 executable lines and 4/4 branches, with
no exclusions or partial ranges. The [coverage receipt](records/coverage-receipt.json)
identifies the report and source hash. The parent product verification also
recorded a successful composed Release build with zero warnings and errors.

## Compared behavior

The probe exercises six messages (`null`, empty, ordinary text, punctuation,
newline, and format-like text) under `en-US`, `fr-FR`, and `ar-SA`. For each it
checks default, message, and inner-exception construction plus all 16 pairs from
line values `-1`, `0`, `1`, `12345` and position values `-1`, `0`, `1`, `54321`.
This yields 342 message/coordinate observations. It also checks the default
exception HResult, inner exception propagation, culture-sensitive coordinate
formatting, protected setter changes, direct serialization entries and round
trip, null serialization inputs, missing `Line`, `Offset`, and `Message`
entries, and a custom current-culture negative sign.

Recorded results:

- Public/protected metadata matches the 10.0.13 reference metadata.
- The normalized metadata contract SHA256 is
  `341d01cb87959afb6772c592cff5e3442a0ba49c4dd7637fd2828d97d76cfb6f`.
- All managed observations against the 10.0.12 runtime are byte-identical.
- The isolated focused module passes all six tests with zero skips.
- Whole-file coverage is 100%: 37/37 lines and 4/4 branches.

These results establish the scoped type contract and cases above. They do not
claim native Windows behavior, every localized resource, the 10.0.13 managed
runtime, or parity of the wider XAML implementation.
