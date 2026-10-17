# Data source provider evidence — 2026-10-17

The [consumer guide](../../data-source-provider.md) describes the query lifecycle, nested initialization/deferrals, dispatcher publication, notification ordering and failure behavior. Scope is the complete `DataSourceProvider` foundation implementation and WindowsBase facade forwarder, not a binding engine, concrete data provider or genuine Windows WPF runtime acceptance.

[evidence.tar.gz](evidence.tar.gz) retains raw full reference/product metadata and comparisons, focused process output, TUnit/Cobertura reports, the exact changed-code coverage receipt, reference-compiled caller observations, scoped product/harness sources and pinned upstream guidance. Full six-module/1,036-document identity/source receipts are retained with the two relevant PDB source documents and review utility source. DLLs, PDBs, caches, unrelated source documents and links are omitted. This is an audit capsule, not a self-contained executable distribution.

Seven focused TUnit tests passed in an actual .NET 10.0.13 process, exit 0 without timeout. Coverage of the complete selected implementation reached 64/64 executable lines and 26/26 branches (100%), passing both 98% gates. The forwarder is non-executable. The genuine-reference-compiled caller passed against the actual product closure, exit 0 without timeout. Reference compilation does not turn product execution into a Windows WPF runtime oracle.

Full declared public/protected metadata compares semantically equal against Microsoft.WindowsDesktop.App.Ref 10.0.13, with an explicit `WindowsBase` → `RPF.WindowsBase` assembly packaging alias and only nullable encoding normalization, retaining effective nullability. Raw metadata is not equal. The final comparison rejected 669 leaf mutations. Four explicit event accessors removed compiler-generated metadata. Earlier raw comparisons and failed build attempts remain in the archive; they are historical evidence, not final acceptance results. Pinned dotnet/wpf v10.0.0 source is implementation guidance.

The frozen actor is `/dev/shm/foundation-v1154-actor`, mapped to `/dev/shm/foundation-v1154-sources` from producer `/tmp/rpf-foundation-v1104`. The complete receipt proves module identities, deterministic PDB checksums and all 1,036 source documents across six modules. Only `sources/000170.source` (provider) and `sources/001032.source` (forwarder) are included as source-document payloads. Identity and runner before/after hash receipts describe the frozen actor and runners, not later repository changes.

Verify the outer manifests from this directory:

```sh
sha256sum -c evidence.sha256
sha256sum -c records.sha256
```

Extract `evidence.tar.gz` into an empty temporary directory and run `sha256sum -c SHA256SUMS` there. Archive paths are relative and contain no links. Reproduction requires an actual .NET SDK/runtime, built product closure, official reference assemblies and replacement of recorded temporary paths; retained project files and raw launcher arguments describe the invocation. The coverage receipt records exact scope and source hashes.

Strict product builds passed for net8.0, net9.0, net10.0 and net11.0 with zero warnings/errors. Final PresentationFramework and WindowsBase facade net8.0/net9.0/net11.0 logs carry `v1154`; net10.0 logs carry `v1151`. PresentationFramework covers its product dependency closure. The independent final runner recheck also passed. These build checks do not alter the frozen actor or claim coverage of subsequent source changes.
