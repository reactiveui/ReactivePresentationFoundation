# Foundation carrier closure evidence — 2026-10-17

**Aggregate result: HOLD.** Root's actual compiler-emitted carrier audit retains 222 exact dependency failures. Passing declaration, provenance, route and rejection controls do not establish recursive runtime binding, shipping readiness or ownership migration.

This capsule preserves complete root-produced receipts using deterministic gzip (`gzip -n -9`), plus original control tables and the strict build log. `RAW-SHA256SUMS` identifies the original absolute `/tmp` sources and their uncompressed hashes; those paths are historical provenance, not durable dependencies. `SHA256SUMS` authenticates the capsule files. The large JSON receipts can be inspected with `gzip -cd receipts/<name>.json.gz | jq ...`. No executable validation was rerun to prepare this documentation.

| Evidence | Receipt | Observed result |
|---|---|---|
| Actual-carrier strict build V659 | `actual-closure-v659-build.log` | Build succeeded; zero warnings/errors |
| Actual-carrier audit V662 | `foundation-actual-closure-v662-result.json.gz` | `Pass=false`, `Status=HOLD`, 222 failures |
| Exact resolver controls V662 | `foundation-actual-closure-v662-controls.json.gz` | 17 synthetic negative controls rejected; positive names retained |
| Orchestration controls V663 | `actual-closure-v663-controls.tsv` | Seven designated guards reject carrier MVID/hash and receipt hash/TFM/count/MVID/pins mutations |
| Reviewed package controls V636 | `foundation-profiles-v636-package-controls.json.gz` | Positive fixture validation and 53 rejection controls recorded |
| Real engine profile audit V649 | `foundation-profiles-v649-result.json.gz` | 25 canonical routes pass; exact closure fails with 222 dependency failures |
| Real schema legacy three V653 | `foundation-schema-v653-485.json.gz` | `valid=true` |
| Real schema reviewed five V653 | `foundation-schema-v653-514.json.gz` | `valid=true` |
| Real schema reviewed eight V652 | `foundation-schema-v652-eight.json.gz` | `valid=true` |
| Schema controls V655 | `schema-v655-controls.tsv` | 18 rejections: unknown/duplicate ID, version, URL, archive digest and nuspec digest for each closed profile |

All receipt names above are relative to `receipts/`. Schema acceptance proves declaration compatibility only. Profiles remain exactly the closed three, five or eight package sets. Legacy three enforces reviewed archive/nuspec catalogue digests but retains narrower asset and XML validation: it does not execute the five/eight `ValidateFivePackageAssets` path.

The actual-carrier audit includes all selected physical images and the actual carrier's AssemblyRefs/exported routes, with exact identities and authenticated V551 metadata receipts. It retains these measured role results:

| TFM | Compiler failures | Runtime failures |
|---|---:|---:|
| net8.0 | 0 | 2 |
| net9.0 | 0 | 2 |
| net10.0 | 0 | 0 |
| net11.0 | 108 | 110 |

The zero-failure roles are `CLEAN_METADATA_ROLE`; the other four roles and the aggregate remain HOLD. The same 222 failures as the dependency audit remain visible; no reachability pruning, fallback identity or owner waiver removes them. `ArchiveProvenanceProved`, `RuntimeRecursiveBindingProved`, `MigrationReceipt` and `ShippingClaim` are all false in the actual-carrier receipt. Separate five/eight archive checks do not promote the actual-carrier audit into an archive provenance claim.

Tool documentation: [actual-carrier orchestration](../../../validation/FoundationActualCarrierClosureV629/README.md), [closed package profiles](../../../validation/FoundationExternalRoutesV425/Probe/README.md), and [schema contract](../../../validation/FoundationExternalRoutesV425/SCHEMA-PROFILES-V630.md). No source ownership migration, Stage B atomic 22-package migration or 54 owner diffs are completed by this evidence.
