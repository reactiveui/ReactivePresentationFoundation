# XAML names and definitions parity records

This directory records reference behavior and metadata for `XamlTypeName`, `XamlTypeTypeConverter`, `MemberDefinition`, and `PropertyDefinition`. It separates genuine reference observations from actual implementation coverage and from assembly-wide metadata comparison.

## Frozen genuine observations

[`Genuine/Cases.cs`](Genuine/Cases.cs) contains the named cases; [`records/v4/genuine-observations.json`](records/v4/genuine-observations.json) is the frozen result used by the current evidence set. The observations include constructor and mutable-list behavior, formatting, simple and recursive parsing, arrays, list parsing, prefix resolution, converter services, known and unknown types, and definitions/default attributes. The caller implementation and PDB are archived as [`canonical-caller.dll.gz`](records/v4/canonical-caller.dll.gz) and [`canonical-caller.pdb.gz`](records/v4/canonical-caller.pdb.gz); [`frozen-caller.sha256`](records/v4/frozen-caller.sha256) records their uncompressed hashes alongside the source and observation hashes.

The genuine caller references `System.Xaml.dll` from the Windows Desktop reference pack 10.0.13, as specified in `Genuine/Genuine.csproj`. Its behavior is not the same provenance claim as a runtime observation: the actual framework runtime version recorded by the schema-context runtime provenance is 10.0.12. The source excerpts in `guidance/` are MIT-licensed WPF v10.0.0 sources; provenance and file hashes are in `guidance/provenance.json` and `guidance/sha256.txt`. The canonical observation build log records SDK 11.0.100-rc.2.26504.105.

The frozen observations are reference evidence, not a test-run acceptance receipt. `Genuine/Cases.cs` exposes `XamlNamesDefinitionsParity.Fixtures.NamesDefinitionsParityCases.Run` for the collected cases.

## Metadata scope

[`records/canonical-metadata.json`](records/canonical-metadata.json) contains the 40 declared rows for these four types: `System.Xaml.Schema.XamlTypeName`, `System.Xaml.Schema.XamlTypeTypeConverter`, `System.Windows.Markup.MemberDefinition`, and `System.Windows.Markup.PropertyDefinition`. The final source and actor metadata comparisons are recorded in [`cohort-repair-v67`](../XamlSchemaFoundationParity/records/cohort-repair-v67/): both passed with no source-declared owner exemption. The full actor inventory covers 21 scoped public/protected metadata types and 490 rows, with PE metadata only and no IL/body inspection. The accepted actor was composed at `artifacts/xaml-schema-composed-v66/actor/`; its `System.Xaml.dll` SHA-256 is `197b4c4fb2615625d4297f7e61f17fcc4606c5962e8ca7df647cf67cb8dba162` and MVID is `6a7b636d-3983-4424-a2e6-6fbe5fc607b7`.

The strict actor build completed in 9.60 seconds with zero warnings or errors; its source, dependency, and build-input guards are recorded under `artifacts/xaml-schema-composed-v66/`. The full source build completed in 10.07 seconds with zero warnings or errors, as recorded in [`source-build.log`](../XamlSchemaFoundationParity/records/cohort-repair-v67/source-build.log).

The final actual attempt used the actor binaries above and captured the caller/runtime files in `artifacts/xaml-schema-actual-v69/attempt1/runner/`. Bindings, SHA-256 values, and MVIDs are pinned in [`actual-manifest.json`](../XamlSchemaFoundationParity/records/root-review-v69/actual-manifest.json); [`actual-restoration.json`](../XamlSchemaFoundationParity/records/root-review-v69/actual-restoration.json) records successful restoration of the complete runner file set. The immutable v61 fixture package contains seven caller DLL/PDB pairs and 6,296 observations. It retains this area’s original v4 caller and its 435 frozen observations unchanged.

## Actual coverage and acceptance status

The final accepted run used one unfiltered DLL coverage report for the complete schema cohort and emitted separate per-file reports. All 28 selected files passed the 98% threshold; the global result was 1,995/1,999 executable lines and 1,856/1,871 branches. The four target files also passed individually: `XamlTypeName.cs` 190/190 lines and 150/150 branches; `XamlTypeTypeConverter.cs` 19/19 lines and 24/24 branches; `MemberDefinition.cs` 2/2 lines; and `PropertyDefinition.cs` 7/7 lines and 2/2 branches. The reports, including report and source hashes, are under [`records/root-review-v69/per-file/`](../XamlSchemaFoundationParity/records/root-review-v69/per-file/). `MemberDefinition` is a real included class and has no N/A exemption.

All 435 E-owned names-and-definitions rows matched their expected observations; this fixture stayed frozen while the current seven-pair package was assembled. The accepted root review is [`records/root-review-v69/`](../XamlSchemaFoundationParity/records/root-review-v69/): the focused test exited 0 with an empty failure list, the coverage gate passed, generated-call coverage passed 4/4, and restoration succeeded. These records establish final acceptance for the shared cohort.

The earlier v57 actual run remains available as historical evidence in [`records/actual-attempt1-v57/`](../XamlSchemaFoundationParity/records/actual-attempt1-v57/). That run matched the 435 rows here and passed these four per-file coverage reports, while the then-current shared suite failed on 28 rows owned by other areas. The later v69 review supersedes its pending status and failure outcome.

For implementation guidance, see [`docs/xaml-type-names-definitions.md`](../../docs/xaml-type-names-definitions.md). The broader final acceptance record is maintained by the shared XAML schema foundation effort.
