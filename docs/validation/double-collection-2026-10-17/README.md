# DoubleCollection validation — 2026-10-17

Selected public/protected metadata for `DoubleCollection`,
`DoubleCollectionConverter`, `DoubleCollectionValueSerializer`, and the complete
public nested `Enumerator` matches genuine WindowsDesktop .NET 10.0.13 reference
metadata. Six source-guided TUnit tests passed. **Genuine runtime behavior parity
remains HOLD:** native initialization failed before a genuine result could be
observed. This dossier does not claim complete functional compatibility.

| Evidence | Recorded outcome | Retained files |
| --- | --- | --- |
| Actual strict PresentationCore builds | net10.0 v793 and net8.0/net9.0/net11.0 v800: 0 warnings, 0 errors | `builds/collections-*-build.log` |
| Genuine-reference caller, metadata helper and historical caller host builds | v794: 0 warnings, 0 errors | `builds/collections-v794-*` |
| Focused harness final build | attempt 2: 0 warnings, 0 errors after explicit System.Xaml reference | `builds/*focused-build*` |
| Selected metadata | PASS, semantic contract equality | `metadata/*-{reference,product,compare}.json` |
| Semantic comparator controls | One whitespace positive; six rejected mutations for this scope | `metadata/*`, original shared `metadata-control-exits.tsv` |
| Unfiltered focused collection | 6 passed, 0 failed/skipped | `coverage/*collection.log`, TUnit report |
| Whole three new product files | 188/188 executable lines, 76/76 reported branches; 100% each | `coverage/*coverage.json`, `coverage.cobertura.xml.gz` |
| Independent host build | v805: 0 warnings, 0 errors | `builds/collection-host-v805-build.log` |
| Unchanged genuine-reference caller on product | v805 exit 0, result string `1.5 2.0 NaN` | `replay/v805/*product.json` |
| Same caller on genuine runtime | v805 exit 1, DirectWriteForwarder initialization failure, missing `api-ms-win-crt-heap-l1-1-0.dll` | `replay/v805/*genuine.json`, stderr |
| Actor/caller stability | Recorded before hashes and after checks; caller unchanged in envelope | `inputs/collections-v797-actor.sha256`, `replay/v805/` |

## Scope and interpretation

| Whole source file | Executable lines | Reported branches |
| --- | --- | --- |
| DoubleCollection.cs, including Enumerator | 172/172 | 60/60 |
| DoubleCollectionConverter.cs | 10/10 | 12/12 |
| DoubleCollectionValueSerializer.cs | 6/6 | 4/4 |

The helper selects declared public/protected constructors, methods, properties,
fields and public events, type attributes/base/interfaces and recursive public
nested types. It includes member flags, parameter names/types/flags/defaults,
return metadata, custom modifiers and custom attributes. Effective nullable
states are checked semantically through `NullabilityInfoContext`; only the
encoding `NullableAttribute` and `NullableContextAttribute` are excluded from
attribute comparison. Readonly and other compiler attributes are retained.
This is exact equality of that selected serialized contract, not an assertion
about every private member or the whole assembly.

The six negative controls mutate name, flags, parameter metadata, readonly
metadata, nested-enumerator metadata and serializer metadata. All reject with
exit 1. The compact JSON and whitespace-positive receipt show formatting does
not affect comparison. The shared exit TSV also contains Vector rows, retained
as original surrounding context; this dossier's acceptance concerns Double.

The six TUnit tests cover constructors/mutations, generic and non-generic list
and array contracts, cached enumerator current/version checks, cloning/freezing
and thread access, parser separator grammar and formatting cultures, and
converter/serializer discovery and delegation. They are assertions guided by
official source, not observations of genuine runtime outcomes. The coverage
gate covers each whole new file including the complete nested enumerator;
non-executable lines do not enter its denominator. Assembly-wide percentages
in the collection log are context, not acceptance criteria. Line/branch coverage
does not prove all input combinations or native Windows behavior.

## Preserved failure history

The v786 product build failed with 70 style errors; v790 retained 13 remaining
mechanical issues. v793 is the successful strict net10.0 build. Member-specific
naming and readonly suppressions preserve exact WPF metadata where analyzers
otherwise request incompatible changes; they are not blanket analyzer disables.
The first focused build failed for a missing System.Xaml reference. The explicit
harness project reference corrected it without a product change.

The v802 product envelope reports exit 1 because the isolated host incorrectly
assumed a returned string contained JSON. The caller actually returns plain
text. v805 preserves every string as a JSON string value and records the runtime
return type. The successful v805 product invocation used the unchanged actor
and caller; no product behavior was changed to resolve this host issue. Both
original envelopes remain retained. Genuine native failure remains failure;
there are no genuine behavior goldens or substituted expected values.

## Identity, retention and reproduction

Actual frozen actor: `/tmp/collections-v797-actor`; PresentationCore SHA256
`e00bf88dec7101d21e407ad48727dc080ae9adb450ebd463699285f575d4999f`,
MVID `1297e72c-435c-4dc3-b5e8-3a0913e05f34`. The v805 envelopes record loaded
closure paths, hashes, MVIDs, resolution decisions and caller before/after
identity. Original source paths may reference `/tmp/rpf-converters-v704`, the
producer worktree; retained scoped source hashes bind the frozen source bytes.
The four target framework producer DLL/PDB files were subsequently frozen under
`/tmp/collections-v805/four-tfm-products/`; their manifest is retained in inputs.
Later producer-output changes do not replace these captured identities.

`source-frozen/` retains all three product sources. `inputs/validators.tar.gz`
contains source-only snapshots of DoubleCollectionParityV778,
CollectionActorHostV796 and ChangedCodeCoverage (including official guidance).
No DLL/PDB or other actual binaries are copied. This is an evidence capsule,
not a standalone executable distribution. Reproduction needs the externally
retained actor/caller, genuine runtime, reference packs, SDKs and dependencies.
The raw coverage report is retained compressed without changing its uncompressed
bytes; its SHA256 is recorded in the gate and original-run manifest.

Follow the [harness README](../../../validation/DoubleCollectionParityV778/README.md)
and [isolated host instructions](../../../validation/CollectionActorHostV796/README.md)
using fresh external directories. These recipes are not re-executed results.
Verify capsule bytes with `sha256sum -c SHA256SUMS` inside this directory; verify
live product source with `sha256sum -c docs/validation/double-collection-2026-10-17/inputs/product-sources.sha256`
from the repository root. See [source provenance](inputs/provenance.md) and the
[consumer guide](../../double-collection.md).

This documentation curation ran no build, test or Git command and changed no
product or validation implementation. Captured source inventories predate the
new documentation. No clean-main, package, all-XAML or native Windows acceptance
is implied.
