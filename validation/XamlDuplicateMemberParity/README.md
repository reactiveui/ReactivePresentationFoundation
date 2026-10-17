# XamlDuplicateMemberException actual product validation

The actual `src/RPF.System.Xaml/XamlDuplicateMemberException.cs` implementation
passes the scoped metadata, frozen-caller behavior, and whole-file coverage
gates. The [consumer guide](../../docs/xaml-duplicate-member-exception.md)
describes the supported API. [HANDOFF.md](HANDOFF.md) preserves the earlier
pre-acceptance instructions; its HOLD status describes that preparation stage.

## Accepted evidence

The durable records below retain the completed actual runs. Receipts preserve
their original execution paths; copied records and compressed artifacts do not
change those historical paths.

| Check | Result and evidence |
| --- | --- |
| Strict actual product build | Zero warnings/errors, 65.25 seconds: [sx-build.log](records/product-build-v200/sx-build.log). The actual System.Xaml product assembly ran with the composed actor closure. |
| Strong reference metadata | One type, 12 declared public/protected member rows; PASS with empty differences and `sourceDeclaredOwnerExempt: false`: [comparison](records/actual-v203/strong-metadata-comparison.json), [extraction](records/actual-v203/strong-metadata.json). |
| Independent strong-gate replay | Repeated canonical extraction is byte-identical; all 17 negative controls independently rejected in both modes, without owner exemptions: [receipt](records/actual-v203/root-metadata-controls.json). |
| Actual behavior | All 45 complete unchanged genuine rows PASS: [comparison](records/actual-v203/observations-comparison.json), [observations](records/actual-v203/coverage-actual.json). |
| Whole-file coverage | PASS: 23/23 executable lines and 4/4 branches, both 100%, minimum 98%: [receipt](records/actual-v203/whole-file-coverage.json), [complete compressed report](records/actual-v203/coverage.cobertura.xml.gz). |
| Provenance and restoration | Actual source/PE/PDB and frozen/focused source proofs, pre-collection inventories, loaded runner path/MVID, immutable SHA256/source/manifest checks, and post-collection recursive inventory/restoration all PASS: [manifest](records/actual-v203/coverage-manifest.json), [loaded bindings](records/actual-v203/coverage-loaded.json), [restoration](records/actual-v203/coverage-restoration.json). |

One unfiltered Cobertura report supplies both coverage denominators for the
entire new source file. There are no assembly, file, attribute or source-range
exclusions. The focused runner reports one passing test, zero failed/skipped;
that test invokes the frozen caller once and checks all 45 rows. Its test count
must not be confused with the number of observation cases.

## Contract and oracle

The normative metadata input is Windows Desktop reference 10.0.13
`System.Xaml.dll`, SHA256
`84ed34ca62f1121c29d608f5907648a06150f24037b054db562f6b9ec013990f`.
The public unsealed type derives from `XamlException`. Its surface comprises
four public constructors, one protected serialization constructor, two mutable
properties with four accessors, and the public `GetObjectData` override. The
strong comparison checks raw PE signatures and AssemblyRef identity/flags,
attributes, accessibility, nullable metadata, parameter names and flags,
defaults/modifiers, accessor associations, interfaces, and override flags.
See the [strong metadata helper](../XamlDuplicateMemberStrongMetadataV199/README.md).
No declared public `Serializable` or `Obsolete` attributes are added to match
historical runtime differences.

`records/genuine.json` retains the original invariant-culture observations
from the genuine `System.Xaml.dll`, file version `10.0.1226.42308`, SHA256
`dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48`.
The unchanged frozen caller DLL SHA256 is
`702572e2560fa8865dd3e08892955221af6c4d30853974a5634a4db15ef76a94`,
MVID `a3cb0d99-ba4c-4f65-b607-2f5be982f2cf`.
`records/frozen-caller-identity.json` pins its original sources/build inputs
and PDB; it was not rebuilt for actual execution. The genuine corpus SHA256
is `058687be657b2db5b4561941c549ef1fc77e7d855c497ae15eb328e91e73f3ec`.

All row IDs, complete results/errors, schema, invariant culture and zero native
blocks match. The 45 cases cover null/empty/Unicode messages and nested causes;
known, unknown, directive, mismatched and null member/type pairs; reference
identity and independent property mutation; inherited source coordinates;
serialization entry order and partial writes on collisions; null, missing and
wrong-type serialization entries; and identity-preserving reconstruction.
They retain the default `HResult` of `-2146233088`. Serialization exercises
`SerializationInfo`/`StreamingContext` directly, without `BinaryFormatter` or
payload deserialization.

The retained MIT-licensed dotnet/wpf guidance in `ProductDraft/Guidance/`
supplies source and resource guidance, including the name-based duplicate
message. No Microsoft private implementation IL was used.

## Reproduction and integrity

Root owns strict actual builds, composed artifact closure, actual execution,
coverage, and evidence curation. Follow the commands and directory constraints
in [HANDOFF.md](HANDOFF.md), using fresh absolute actor, runner, evidence and
results directories. Build `ReadyV197/FocusedTests` against the actual actor
closure and frozen fixture, copy the complete actor tree first and complete
focused output second, then use `ReadyV197/Gate` to launch collection. Do not
replace actor DLLs after the focused build.

The launcher rejects filtered/settings/list/exclusion arguments. It pairs DLLs
and PDBs using CodeView GUID/stamp/age and SHA256 source documents before
execution. It inventories every recursive actor/runner/fixture file, immutable
focused output, current harness sources, product source/project and applicable
build inputs. It verifies unchanged source/manifest hashes and loaded binding
path/MVID during collection, then requires complete restored inventories,
bytes, SHA256, MVID and source state after collection. Instrumented runner
bytes are not treated as immutable during instrumentation. A 180-second bound
kills the process tree on timeout and preserves stdout/stderr.

Acceptance requires matching all observations, binding proof and restoration
receipts, not merely a successful process exit. The strong metadata gate is
separate from ReadyV197 reflection preflight. The accepted evidence is scoped
to this exception and this composed artifact; it does not establish complete
XAML reader/writer parity, native Windows execution, or localized resources.

`records/product-build-v200/` retains source-before/after hashes, actor hashes,
the strict build log and compressed actual System.Xaml DLL/PDB. The actual
assembly SHA256 is
`7e6d3be61ad267f763a705e23ba74b801295358b93cb6a434def9704abff155b`,
MVID `006fd339-97f0-4e83-b342-532ca9f80b38`.
The [product source proof](records/actual-v203/coverage-product-source-proof.json)
binds that assembly and PDB to source SHA256
`ff6857f3dff5f16394a9628ae5c32b46474b201be6a3f79071b0d14f6d2a89d3`.
Separate `coverage-caller-cases-proof.json`,
`coverage-caller-program-proof.json`, `coverage-focused-source-proof.json`
and `coverage-focused-guard-proof.json` bind the frozen caller and focused
harness to their PDB source documents. The loaded receipt reports
`CasesExpected: 45`, `CasesPassed: 45`, and `BindingPass: true`; the restoration
receipt reports all integrity flags true, `ExitCode: 0` and `TimedOut: false`.

On a fresh checkout, restore the unchanged retained caller before building the
focused harness:

```sh
gzip -dk validation/XamlDuplicateMemberParity/records/frozen-caller/*.gz
```

The command refuses to overwrite existing files. The launcher verifies the
restored caller and PDB against their fixed hashes; do not rebuild this fixture.
