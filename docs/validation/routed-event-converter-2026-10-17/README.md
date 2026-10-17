# Routed-event converter evidence — 2026-10-17

The [consumer guide](../../routed-event-converter.md) describes conversion, service resolution, initialization and lookup boundaries. Product scope is the new `Markup/RoutedEventConverter.cs`, the internal nearest-owner lookup in `EventManager.Registry.cs`, and the non-executable `[Ambient]` attribute on `Style.TargetType`. Whole `Style`, other pending types in the actor, current HEAD, package parity and native Windows runtime acceptance are outside this record.

`evidence.tar.gz` retains raw official-reference and product metadata, comparison and mutation controls, focused process output, TUnit/Cobertura reports, exact changed-code coverage receipt and manifest, reference-compiled caller observations, scoped producer/harness sources, pinned dotnet/wpf v10.0.0 guidance and MIT license. Full six-module/1,043-document identity/source receipts are retained, with the three relevant PDB source documents and source for identity, bounded-process and coverage utilities. DLLs, PDBs, caches, unrelated source payloads and links are omitted. This audit capsule requires separately supplied SDK/runtime, reference assemblies and rebuilt product closure for reproduction.

Nine focused tests passed in an actual .NET 10.0.13 process, exit 0 without timeout. The entire converter plus the complete added internal lookup method reached 35/35 executable lines and 34/34 branches (100%), passing both 98% gates. The ambient discovery attribute has no executable sequence points. The final selection is `scope/RoutedEventConverter.manifest.json`; the harness's older line-range file is historical. `LookupBoundary` explicitly proves that DependencyObject-derived lookup stops after DependencyObject, while ordinary CLR lookup continues through object.

The unchanged caller compiled against genuine reference assemblies passed against the physical candidate closure, exit 0 without timeout. The consumer exercises actual XamlObjectWriter qualified/ambient conversion and harness routed-event delivery. This does not establish EventSetter/style-engine acceptance or acceptance of the separate markup-receiver feature. Reference compilation is not execution against the genuine Windows WPF runtime.

All declared public/protected converter metadata is raw-equal and semantically equal to Microsoft.WindowsDesktop.App.Ref 10.0.13, including effective nullability; 175 leaf mutations were rejected. The raw reference/product records and comparison are retained. Upstream source is implementation guidance, not a runtime oracle.

The coherent frozen actor is `/tmp/recovery-v1201-actor`, with retained sources `/tmp/recovery-v1201-sources` from producer `/tmp/rpf-recovery-v1201`. The full receipt verifies all six module identities, deterministic PDB checksums and 1,043 source documents. Payloads `sources/000335.source`, `sources/000903.source` and `sources/000986.source` correspond to registry, converter and Style. The actor contains other pending types; this record accepts only the scope above. Earlier harness builds failed on central package version configuration (NU1008) and HookType.Assembly ambiguity; harness-only fixes and historical raw logs are retained alongside final evidence.

Verify outer files from this directory:

```sh
sha256sum -c evidence.sha256
sha256sum -c records.sha256
```

Extract the archive into an empty temporary directory and run `sha256sum -c SHA256SUMS` there. Paths are relative and the archive contains no links. For reproduction, replace recorded temporary paths, build the retained caller against official references, and supply a coherent physical candidate closure. Retained projects and raw launcher arguments describe the invocations; the coverage receipt records the exact source hashes and selection. No executable artifact is included.

Coverage executes an instrumented copy of the coherent closure, so focused-test physical module hashes differ from the uninstrumented actor/caller hashes. The original actor's PDB/source receipt and the source-hashed coverage selection establish the relationship; instrumented hashes are not asserted equal to the original module bytes.

Strict PresentationFramework and WindowsBase facade product builds passed for net8.0, net9.0, net10.0 and net11.0 with zero warnings/errors. The final net10.0 logs carry `v1211`; net8.0/net9.0/net11.0 logs carry `strict-*-first`. The root independently checked the six strict net8/net9/net11 results and the two net10 results. Final scoped caller/focused process receipts report exit 0, no timeout and no error; independent coverage-gate recheck passed. Independent actor and runner hash rechecks also passed. These results accept this converter scope only: other cohorts in the same recovery batch are not represented as successful here.
