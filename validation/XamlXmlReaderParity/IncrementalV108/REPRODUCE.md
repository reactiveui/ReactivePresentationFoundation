# V108 genuine XML-reader capsule

This new capsule replaces V104's supplemental caller with 50 scenarios: its original 40 document operations, with the unique assembly name changed to `XamlXmlReaderParity.SupplementV108`, plus 10 residual cases. Combine it with the immutable original 113 scenarios for 163 scenarios in one process. Do not load V104 alongside V108 or count the preserved 40 twice.

Only this isolated canonical caller was built and executed. The compile reference is WindowsDesktop 10.0.13 metadata; execution uses genuine WindowsDesktop 10.0.12 System.Xaml and WindowsBase from `artifacts/reference-extension-oracle`, with `COMPlus_ReadyToRun=0` only at execution. Compiler optimization defaults are unchanged. No product build, product tests, private Microsoft IL or state inspection was performed.

The additions cover Stream plus nonnull settings BaseUri; settings BaseUri/XmlLang/XmlSpacePreserve together; source base/lang/space overrides; explicitly prefixed same-owner ordinary attributes; protected getter-only, protected-internal and private properties; unknown root visibility; multiline whitespace CDATA; empty and paired property elements declaring namespaces; and repeated Read after nested markup failure through EOF. Existing 40 scenarios retain their operations. The added recovery case retains each additional result, exception and node, with a 50-read ceiling.

`Inputs/` retains exact XML, `records/full-inputs-receipt.json` records constructors/settings/schema/operations, `expected-public-observations.json` retains all 50 observations, and `records/canonical/` retains all child stdout/stderr and genuine runtime receipts. Exceptions retain recursive type, parameter, message, line, position, HResult and raw diagnostics. Raw stack traces are evidence, not a parity assertion. `records/derived-v104-program.diff` makes the additions reviewable.

Build only `Canonical/Canonical.csproj` in Release with `/workspace/toolchains/dotnet/dotnet build`; then copy the genuine System.Xaml.dll and WindowsBase.dll from `artifacts/reference-extension-oracle` into its `bin/Release/net10.0` directory before execution. The genuine System.Xaml SHA256 is `dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48`. Never execute the compile reference.

Run the DLL with `document/CASE`, `write-inputs DESTINATION`, `collect NEW_DIRECTORY`, `export CAPSULE_ROOT`, or `freeze RECORDS_DIRECTORY`. Always use fresh evidence destinations. Set `COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2` for execution. Existing frozen evidence must remain unchanged.

`records/pins.json` pins caller DLL/PDB, assembly MVID, PE CodeView GUID/age/path/stamp, portable PDB ID and source checksums, source/input/observation files, genuine runtime paths/hashes/MVIDs/versions and host. Frozen compressed caller artifacts are in `records/frozen-caller/`. Candidate comparisons must consume those exact caller artifacts and must preserve both previous capsules.
