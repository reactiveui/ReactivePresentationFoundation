# Dependency-property callback ownership evidence — 2026-10-18

The integrated `src/RPF.WindowsBase/DependencyProperty.cs` is byte-identical to strict-refactor v2088 and the tested frozen recovery-v2094 source: SHA-256 `4efb718875fa54bbcf9d4d569cb30a245d699cca66978723a1d1d079051841bd`. The [user guide](../../dependency-property-callback-ownership.md) documents ordinary original-owner callbacks, attached global callbacks and actual-base virtual merging, with the retained RPF timing differences below. The [public replay fixture](../../../validation/DependencyPropertyCallbackOwnershipParityV2083/README.md) contains focused tests and the separate official-reference consumer/host sources.

## Results and identities

| Check | Original receipt/log | Result |
| --- | --- | --- |
| Strict product build | `/tmp/dp-v2092-pf-strict.log` | Zero warnings/errors. |
| Focused fixture build | `/tmp/dp-v2095-focused-build.log` | Zero warnings/errors. |
| Plain focused run | `/tmp/dp-v2096-plain/receipt.json`, `stdout.log` | Exit 0; 36 passed, zero failures/skips. |
| Covered behavior run | `/tmp/dp-v2106-covered/receipt.json`, `stdout.log` | Exit 0; 35 passed, zero failures/skips. |
| Whole changed-method coverage | `/tmp/dp-v2106-coverage-receipt.json` | 46/46 executable lines, 28/28 branches: 100% each; required minimum 98%. |
| Binary restoration | `/tmp/dp-v2106-restored.log`, `/dev/shm/dp-v2099-binaries/before.sha256` | Every recorded original DLL/PDB hash restored. |
| Restored actor closure | `/tmp/dp-v2107-restored-closure/receipt.json`, `stdout.log` | Exit 0; one passed, zero failures/skips. |
| Six-module source/PDB proof | `/dev/shm/recovery-v2094-results/pdb-review/identity-receipt.json` | Passed identity and all-source proof: 1,140 documents, six module pairs. |
| RPF public/protected baseline preservation | `/tmp/dp-v2110-api/comparison.json` | Raw equality passed, with 1,261 leaf and 589 cardinality mutation controls. |
| Genuine-reference caller replay | `/tmp/dp-v2117-caller/receipt.json`, private caller `receipts/replay.json` | Exit 0, no timeout/error; passed 135/135 checks with dispatch executed. |
| Caller closure controls | `/dev/shm/dp-v2119-closure-controls/positive.json`, `/tmp/dp-v2119-closure-controls.log` | Guard-only positive passed; fifteen defective copied closures rejected before dispatch. |

The plain count is 35 behavior cases plus one actual default-load-context closure case checking eight physical assemblies, their disk/loaded hashes, identities and loaded paths. Four private whole-method regression cases are included within the 35 behavior cases. The covered run excludes that closure class because instrumentation changes binary hashes. The closure check is repeated after restoration. The overlapping runs must not be added into a claim of 72 unique tests.

Frozen actor: `/dev/shm/recovery-v2094-actor`; retained snapshot: `/dev/shm/recovery-v2094-sources`; identity results: `/dev/shm/recovery-v2094-results`. The actor has eight required manifest entries, ten root DLLs and 26 resource satellites. The managed runtime recorded by the bounded receipts is `/tmp/recovery-v1201-runtime13/dotnet`, Linux x64 .NET 10.0.13. These retained physical identities identify the executed cohort; main's changed source is compared byte-for-byte before sealing.

Metadata preservation uses the same FullMetadata tool source retained from recovery-v2018. The comparison is against RPF v1988, without attribute or nullability normalization, and covers all declared public/protected metadata. It is not raw equality to WPF. No new public/protected API definition is added, so a new-definition PE gate and compiler-negative surface tests are inapplicable. The new private helper remains in the measured coverage denominator.

## Genuine-reference consumer

The private v2109 consumer was compiled RIDless against four byte-pinned genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies; retained resolved-reference paths and build logs identify the actual compile inputs. Its frozen DLL SHA-256 is `05cb646f34989e82264fd659ce2eed780e7c2fe9c501f2f652b7094a01f8cf2b`, MVID `4a4e060e-8c21-471f-8daf-2ffd6c6457a9`. Its hash is checked before and after dispatch. No caller binary is distributed in the source-only evidence.

The framework-only host verifies and preloads all eight physical actors in its isolated load context, then dispatches the unchanged consumer. The replay records eight baseline identities, paths, hashes and MVIDs; actor manifest SHA-256 is `56746d705b50c598f5f3fe62f0e074f17222e2fe7d07127d9c85c5c84b6b3a25`. The 135 checks exercise ordinary/attached callback and coercer ownership, actual effective-value writes, unrelated/derived owners, exact virtual Merge/base metadata, omitted and explicit-null defaults, cache invalidation and read-only key use. Non-baseline framework dependencies retain the host's existing fallback policy; eight required actors do not imply an exhaustive dependency closure.

Separate controls include a guard-only positive and fifteen rejected copies: eight missing physical assemblies; duplicate, unknown and missing manifest entries; corrupt and malformed hashes; a path-bearing entry; and a truncated assembly. The consumer is not rebuilt for these controls. Their logs and absence of accepted-negative JSON are retained. This establishes genuine-reference compilation followed by RPF execution, not execution of Microsoft's WPF implementation or full metadata-engine parity.

## Whole-method coverage

Raw report `/dev/shm/dp-v2106.cobertura.xml`, SHA-256 `4b2025d5f286b192f2a8bb33fed5ef3b28856d881e095e8509d815efab5aa656`, is retained. The exact scope is `root-whole-methods-v2105.json`; the per-method totals are `/tmp/dp-v2112-per-method-coverage.json`. All pin the integrated source hash above.

| Entire method scope | Source range | Covered/total lines | Covered/total branches |
| --- | --- | ---: | ---: |
| Six Register-family dispatch wrappers | 116–118, 137–139, 149–151, 172–174, 183–185, 195–197 | Each 1/1 | Each 0/0 |
| `AddOwner(Type, PropertyMetadata)` | 295–312 | 8/8 | 2/2 |
| `RegisterCore` | 397–432 | 17/17 | 10/10 |
| `OverrideMetadataCore` | 544–560 | 10/10 | 4/4 |
| New `PrepareRegistrationMetadata` helper | 439–449 | 5/5 | 12/12 |

These are complete changed methods, including short dispatchers and the new helper. Non-executable lines do not enter the denominator. Removed helpers are absent from the live denominator. The whole-module 10.9% line summary is separate from the complete changed-method scope, which reaches 100% of both measured lines and branches.

Focused behaviors include effective-value changes, ordinary/attached metadata identity, exact virtual merge dispatch/base identity, unrelated and derived owners, descendants of additional owners, metadata on a non-owner base, callback order, inherited default/coercer values, cache invalidation and all four registration families. Existing lifecycle, invalid-default, read-only wrong-key, retry and nested-registration cases remain in the gate. Initial global-default validation failure and post-owner-`OnApply` failure are separately asserted.

## Retained timing differences and source provenance

Pinned dotnet/wpf v10.0.13 `DependencyProperty.cs` and `PropertyMetadata.cs` establish the default/owner split, base-before-own callback merge, inherited missing coercer and virtual merge dispatch. Bounded excerpts, MIT license and original-source hashes retain the independently pinned v2036/v2058 source basis. A tag and content hash pin the fetched bytes; no separately resolved commit or official Windows runtime result is claimed. Whole upstream source and upstream archives are excluded.

RPF retains `PropertyMetadata.Apply`: call `OnApply`, validate the final default, then seal. It seals/validates ordinary global metadata before applying the original owner's metadata; publishes metadata after merge/application; and publishes names/inventory after all application succeeds. Read-only key authority exists before user application callbacks. Ordinary supplied-metadata trace is global validation, owner `OnApply`, final owner-default validation; attached trace remains `OnApply`, validation.

Canonical WPF validates earlier, seals without RPF's post-`OnApply` validation, publishes registration/override entries earlier and assigns read-only authority at different points. These differences affect validation counts, reentry visibility and failure side effects. RPF's existing CLR-root override extension is tested but is not canonical WPF type eligibility. Runtime-derived metadata compatibility, lazy owner initialization, recursive same-type overrides, full style/binding behavior and Windows/macOS execution are outside this cohort.

## Failed attempts, restoration and archive

The v2086 strict build failed with SST1521 line length and SST1442 branching complexity. Source-only refactor v2088 introduced the covered helper; the accepted v2092 strict build passes. Both logs remain evidence. The earlier v2099 covered attempt failed with exit 7 and is not acceptance coverage. The pinned Microsoft.Testing.Platform 2.5.1 source memo v2104 explains the corrected selection `/*/RPF.WindowsBase.Tests/(!ActorClosureTests)/*`; brackets do not express class alternatives. The v2106 success and subsequent restored closure check supply the accepted counts.

After restoration and the v2107 closure run, root losslessly retired focused `bin`/`obj` into `/dev/shm/retired-dp-fixture-v2113/bin-obj.tar.gz`. Historical executable paths in the run receipts refer to those retired files. Sealing verifies the retirement archive hash, every retired file hash, the original DLL/PDB manifest, eight actor pins and six DLL/PDB pairs before discarding temporary extraction. Binary archives and DLL/PDB files are excluded from the evidence payload.

The [source-only evidence archive](evidence.tar.gz), [archive SHA-256](evidence.tar.gz.sha256) and [fresh-extraction verification log](seal-verification.log) accompany this record. The archive retains full product portable-PDB source closure and six module identities; eight PDB-derived process/PDB-verifier source documents; executed metadata/coverage tools; public/executed fixture sources; successful and failed receipts/logs; raw Cobertura, whole-method manifests/totals; restoration checks; genuine compile provenance and caller controls; and bounded official excerpts/license. All members receive `SHA256SUMS`; product/tool source-document hashes are checked again after fresh extraction. Source-only scanning excludes compiled files, packages, scripts disguised as text and upstream archives. Temporary payload/extraction stays on `/dev/shm` and is removed on exit. Independent root review owns acceptance and repository commit.
