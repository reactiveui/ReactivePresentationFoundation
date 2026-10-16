# XamlParseException contract validation

This validation covers `System.Xaml.XamlParseException` and the inherited
behavior exercised by independently authored probes. The metadata probe reads
the complete recorded public/protected declaration through `MetadataLoadContext`;
no Microsoft implementation bodies were inspected. The behavior probe loads
an assembly by path and calls constructors, inherited properties, protected
coordinate setters through reflection, and direct serialization APIs.

## Reference provenance

The metadata baseline is `Microsoft.WindowsDesktop.App.Ref` 10.0.13:

- Reference: `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.dll`
- Assembly SHA256: `84ed34ca62f1121c29d608f5907648a06150f24037b054db562f6b9ec013990f`
- Retained declarations: [reference-metadata-10.0.13.json](records/reference-metadata-10.0.13.json)

The behavior oracle is the distinct official
`Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.12 package:

- [NuGet package](https://api.nuget.org/v3-flatcontainer/microsoft.windowsdesktop.app.runtime.win-x64/10.0.12/microsoft.windowsdesktop.app.runtime.win-x64.10.0.12.nupkg)
- Package SHA256: `68bce56d2402969d82ac77fbd2b2a54f55fda86ea060366e6ddb832353dab80a`
- Package entry: `runtimes/win-x64/lib/net10.0/System.Xaml.dll`
- Assembly SHA256: `dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48`
- Retained behavior: [oracle-runtime-10.0.12.json](records/oracle-runtime-10.0.12.json)

The official managed assembly executes on Linux .NET 10 with
`COMPlus_ReadyToRun=0`. This establishes the recorded cases only, not native
Windows execution, 10.0.13 runtime behavior or localized satellite resources.
Serialization uses `SerializationInfo` and the protected constructor directly;
`BinaryFormatter` is not used.

## Reproduction

Run from the repository root with .NET 10 available. Set the local package asset
paths before running the commands. The metadata program creates a new output
file, so choose unused output filenames for each run.

```sh
REF_DIR=/absolute/path/to/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
CORE_REF_DIR=/absolute/path/to/microsoft.netcore.app.ref/10.0.13/ref/net10.0
OFFICIAL_XAML=/absolute/path/to/official-10.0.12/System.Xaml.dll
MLC=/workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll

DOTNET_PROCESSOR_COUNT=2 dotnet build src/RPF.System.Xaml/RPF.System.Xaml.csproj \
  -c Release -f net10.0 -m:1 -p:UseSharedCompilation=false
DOTNET_PROCESSOR_COUNT=2 dotnet build validation/XamlParseException/Module/Module.csproj \
  -c Debug -m:1 -p:UseSharedCompilation=false
DOTNET_PROCESSOR_COUNT=2 dotnet build validation/XamlParseException/FocusedTests/FocusedTests.csproj \
  -c Debug -m:1 -p:UseSharedCompilation=false

dotnet run -c Release --project validation/XamlParseException/Metadata/Metadata.csproj -- \
  "$REF_DIR" "$CORE_REF_DIR" "$MLC" /tmp/parse-reference.json
dotnet run -c Release --project validation/XamlParseException/Metadata/Metadata.csproj -- \
  "$REF_DIR" "$CORE_REF_DIR" "$MLC" /tmp/parse-module-metadata.json \
  "$PWD/validation/XamlParseException/Module/bin/Debug/net10.0/System.Xaml.dll"
dotnet run -c Release --project validation/XamlParseException/Metadata/Metadata.csproj -- \
  "$REF_DIR" "$CORE_REF_DIR" "$MLC" /tmp/parse-product-metadata.json \
  "$PWD/src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll"
jq -e -s 'map(.contractSha256) | unique | length == 1' \
  /tmp/parse-reference.json /tmp/parse-module-metadata.json /tmp/parse-product-metadata.json

COMPlus_ReadyToRun=0 dotnet run -c Release --project validation/XamlParseException/Oracle/Oracle.csproj -- \
  "$OFFICIAL_XAML" > /tmp/parse-official.json
COMPlus_ReadyToRun=0 dotnet run -c Release --project validation/XamlParseException/Oracle/Oracle.csproj -- \
  "$PWD/validation/XamlParseException/Module/bin/Debug/net10.0/System.Xaml.dll" > /tmp/parse-module.json
COMPlus_ReadyToRun=0 dotnet run -c Release --project validation/XamlParseException/Oracle/Oracle.csproj -- \
  "$PWD/src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll" > /tmp/parse-product.json
cmp /tmp/parse-official.json /tmp/parse-module.json
cmp /tmp/parse-official.json /tmp/parse-product.json

dotnet validation/XamlParseException/FocusedTests/bin/Debug/net10.0/FocusedTests.dll \
  --coverage --coverage-output-format cobertura \
  --coverage-output coverage.cobertura.xml \
  --results-directory "$PWD/artifacts/xaml-parse-exception-v2/coverage"
dotnet run --project validation/ChangedCodeCoverage -- \
  --source-root "$PWD" \
  --report artifacts/xaml-parse-exception-v2/coverage/coverage.cobertura.xml \
  --receipt artifacts/xaml-parse-exception-v2/reproduced-receipt.json \
  --file src/RPF.System.Xaml/XamlParseException.cs
```

The normalized metadata hash excludes input paths and binary hashes and retains
recorded flags, attributes, parameter names, modifiers, nullability and declared
member shape. The oracle emits one-line JSON; `cmp` compares all observation
bytes. The module links the actual `XamlParseException.cs` and `XamlException.cs`
product files directly rather than copying their implementation.

## Compared behavior and results

The oracle checks default construction and four messages (`null`, empty,
`parse`, and punctuation/newline/format-like text), each with and without an
inner exception. It runs under `en-US`, `fr-FR` and `ar-SA`. Each message/cause
pair also exercises inherited line values `int.MinValue`, `-1`, `0`, `1`, and
`int.MaxValue`, crossed with positions `-1`, `0`, and `1`. This produces 387
construction and inherited-coordinate cases. Observations include message,
HResult, cause message and coordinates.

Additional observations cover inherited serialization entries, restoration,
null input/output records, and records missing `Line`, `Offset`, `Message` or
`ClassName`. The focused tests also check cause identity, null causes, protected
setter behavior and declared constructor/member shape.

Recorded results in [comparison.json](records/comparison.json):

- Complete recorded public/protected metadata matches the 10.0.13 reference for
  both module and product. The contract SHA256 is
  `a393071aff5cad77806b2e35aceabaf9a2e3a5a2cdf3552e9e1b2b02a50b1e4b`.
- All managed observations are byte-identical between the 10.0.12 oracle,
  [module](records/candidate-observations.json) and
  [product](records/product-observations.json).
- Strict module/test builds and the net10.0 Release product build recorded zero
  warnings and errors. [Product build log](records/product-build.log).
- All three source-linked Debug tests passed, with zero failures and skips.
  [Focused test log](records/focused-tests.log).
- The [coverage receipt](records/coverage-receipt.json) covers the entire
  `XamlParseException.cs`, with no exclusions or source ranges: 12/12 executable
  lines (100%). Reported branches are 0/0, so the branch percentage is null and
  branch coverage is not applicable. The 98% whole-file gate passed.

The aggregate collector percentage in the test log includes the linked base
class. The file-specific receipt is the evidence for this type's whole-file
coverage. [SHA256SUMS](records/SHA256SUMS) and the comparison record identify
retained inputs and outputs, including both source files and built assemblies.

These results establish the scoped exception contract. No parser integration
was added by this work, and the records do not establish full XAML loader parity,
native Windows behavior, localized resources or the 10.0.13 managed runtime.
