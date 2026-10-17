# Supplemental genuine XML-reader observations

This capsule adds 40 public scenarios without changing the original 113-case capsule. Only the isolated canonical caller was built and run. No candidate/product assembly was built or tested here.

`Canonical/Program.cs` derives from ActualV87 CanonicalV2's public-operation caller. The document table and enumerated cases are replaced, portable fixture types are extended, and one public `XmlReader` fragment configuration is added. Every case invokes the same public constructor, snapshots each public node and end state, repeats Read, then closes. Exceptions include type, parameter, message, line/position, HResult, recursive inner exceptions and complete raw diagnostics. Raw diagnostics are evidence, not an assertion that stack traces or TargetSite match.

`Inputs/` retains every XML string. `expected-public-observations.json` retains all genuine results. `records/canonical/` retains each child stdout/stderr and runtime/caller identities. `records/pins.json` pins the frozen DLL, PDB, source/input inventory, genuine runtime dependencies and host. `records/frozen-caller/` retains the exact caller DLL/PDB compressed plus runtime configuration. The unique assembly name `XamlXmlReaderParity.SupplementV104` allows this caller to coexist with the original 113-case caller in one instrumented process.

Build only the isolated canonical caller:

```sh
/workspace/toolchains/dotnet/dotnet build validation/XamlXmlReaderParity/IncrementalV104/Canonical/Canonical.csproj -c Release --nologo
```

The compiler references WindowsDesktop **reference metadata**. Before executing, replace compiler-copied `System.Xaml.dll` with the genuine runtime and add its WindowsBase dependency:

```sh
cp artifacts/reference-extension-oracle/System.Xaml.dll artifacts/reference-extension-oracle/WindowsBase.dll validation/XamlXmlReaderParity/IncrementalV104/Canonical/bin/Release/net10.0/
```

The genuine System.Xaml SHA256 must be `dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48`; do not execute the reference assembly. Run a case:

```sh
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/XamlXmlReaderParity/IncrementalV104/Canonical/bin/Release/net10.0/XamlXmlReaderParity.SupplementV104.dll document/generic-known
```

The original caller's `collect DESTINATION`, `write-inputs DESTINATION`, and `freeze RECORDS_DIRECTORY` operations remain available. Use new destinations for fresh collections; do not overwrite this evidence. Source/build artifacts may be regenerated, but candidate comparisons should consume the frozen caller identity from `records/pins.json`.

These cases intentionally retain genuine failures for malformed markup, compatibility syntax and property attributes. They may expose candidate differences. The fragment case records genuine handling of a public XmlReader configured with ConformanceLevel.Fragment; it does not assume the parser accepts two objects. Generic unknown arguments, inherited dotted members, implicit collection content, mixed text/CDATA and XML whitespace reset are retained as separate cases.
