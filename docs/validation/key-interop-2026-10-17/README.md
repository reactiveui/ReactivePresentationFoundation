# KeyInterop verification — 2026-10-17

The [consumer guide](../../key-interop.md) describes the managed virtual-key conversion, unknown-value defaults and non-bijective aliases. The [harness README](../../../validation/KeyInteropParityV1133/README.md) supplies reproduction commands and pinned upstream provenance. Scope is `KeyInterop.cs` and its single central WindowsBase facade forwarder; there is no claim about native input, hardware, keyboard layouts or complete Windows WPF behavior.

One exhaustive focused TUnit test passed in an actual .NET 10.0.13 child, exit 0 without timeout. Whole-file coverage reached 346/346 executable lines and 425/425 branches (100%), passing both 98% gates. The non-executable facade forwarder is outside the coverage denominator. The genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 reference-compiled caller passed against the actual candidate closure, exit 0 without timeout. Its receipt retains the actual candidate directory and genuine caller DLL arguments. Reference compilation and metadata inspection do not establish genuine Windows WPF runtime acceptance.

Full declared public/protected metadata agrees semantically with the official reference. The explicit `WindowsBase` → `RPF.WindowsBase` packaging alias explains the raw difference: raw equality is false. The generic comparator permits nullable encoding normalization while retaining effective nullability; no additional KeyInterop difference is claimed. All 52 leaf mutation controls were rejected. Earlier comparison attempts remain historical evidence, not final acceptance. Licensed WPF v10.0.0 source is unbuilt implementation guidance.

The fresh frozen actor is `/tmp/recovery-v1201-actor`, produced from `/tmp/rpf-recovery-v1201`, with source snapshot `/tmp/recovery-v1201-sources`. The full receipt verifies identities, deterministic PDB checksums and all 1,043 documents across six modules. Only the two relevant source-document payloads, `sources/000236.source` and `sources/001038.source`, accompany that full receipt. The actor contains other cohorts whose acceptance is outside this dossier. Temporary paths are provenance, not a claim that this documentation checkout was built or executed.

The compact archive retains raw metadata and comparisons, focused process output and reports, exact changed-code coverage, caller observations, product/harness sources and guidance, fresh actor identity receipts, runner checks and strict build logs. DLLs, PDBs, packages, caches, unrelated source-document payloads and symbolic links are omitted. Earlier pre-restart temporary assets are unavailable and are not prerequisites of this dossier. This is an audit capsule, not a self-contained executable distribution.

Verify from this directory:

```sh
sha256sum -c evidence.sha256
sha256sum -c records.sha256
```

Extract `evidence.tar.gz` into an empty directory and run `sha256sum -c SHA256SUMS` there. Archive paths are relative and contain no links. Reproduction needs actual .NET SDK/runtime installations, official reference assemblies, a built candidate closure and replacement of recorded temporary paths. The raw launcher arguments and retained harness projects describe execution; the coverage receipt pins the exact source scope and hashes. Documentation assembly ran no builds, tests or Git operations.

The enclosing V1214 batch wrapper exited 1 with cause unresolved. The focused child and caller receipts each record exit 0, and independent coverage-gate rechecks passed with exit 0. Independent actor and runner hash rechecks also passed. These separate results are retained; the wrapper is not reported as a successful aggregate run. Its exit status is retained as an explicitly labeled orchestrator observation, not a raw shell receipt.

Strict PresentationFramework and WindowsBase facade builds passed for net8.0, net9.0, net10.0 and net11.0, each with zero warnings and errors. PresentationFramework logs cover the product dependency closure. Net10 logs carry V1211; the other targets use the fresh recovery `strict-*-first.log` records. These successful compilation checks do not redefine the frozen actor or establish acceptance of later source changes.
