# Typed return carrier validation — 18 October 2026

The strict PresentationFramework owner builds pass for net8.0, net9.0, net10.0 and net11.0. The net10.0 strict focused build, five focused tests, whole-class coverage, exact declared public/protected metadata and compiled delegate body checks pass. Root approves this two-type admission within that recorded managed scope; final root packet checks passed before integration. No genuine-reference-compiled typed caller was run for this generic pair.

## Scope

`System.Windows.Navigation.ReturnEventArgs<T> : System.EventArgs` and `ReturnEventHandler<T>` belong to `PresentationFramework`. The public, unsealed class has constructors `()` and `(T result)` and mutable `T Result { get; set; }`. The delegate returns `void` with parameters `object sender` and `ReturnEventArgs<T> e`. Generic parameters have no constraints or variance; nullable annotations are oblivious. Stored values are not validated or cloned, and the parameterless constructor leaves `default(T)`.

This scope covers the standalone payload and delegate. No PageFunction implementation, return-event producer, journal/navigation engine, page lifecycle or native integration is established.

## Actual root-run results

| Gate | Recorded result | Evidence |
| --- | --- | --- |
| PresentationFramework strict Release net10.0 build v3603 | Exit 0; 37.73 seconds; `--no-restore --no-dependencies` using the existing physical closure | [receipt and logs](Evidence/build-owner-net10/) |
| Return focused strict Release build v3623 | Exit 0; 8.73 seconds | [receipt and logs](Evidence/build-focused/) |
| Return focused tests v3625 | 5 passed, 0 failed, 0 skipped; Linux net10.0 on runtime 10.0.13 | [receipt, stdout and TUnit report](Evidence/tests/) |
| Whole ReturnEventArgs source coverage | 7/7 executable lines, 100%; 0/0 branches, N/A; >=98% applicable gate passed | [scope and evaluated report](Evidence/coverage/), [raw Cobertura](Evidence/coverage/coverage.cobertura.xml) |
| Exact declared public/protected metadata v3618 | Both selected types equal genuine 10.0.13 REF and runtime PE metadata; all four comparisons have `passed=true`, `rawEqual=true`; no attribute/nullability normalization | [two-type extraction/comparison results](Evidence/metadata/results/), [actor/input pins](Evidence/metadata/inputs/) |
| Compiled delegate body proof | Candidate, genuine REF and runtime actor reports each accepted; ReturnEventHandler is one of three delegates in each shared report | [candidate](Evidence/metadata/results/candidate-delegate-body-proof.json), [REF](Evidence/metadata/results/reference-delegate-body-proof.json), [runtime](Evidence/metadata/results/runtime-delegate-body-proof.json) |
| PresentationFramework strict Release net8.0/net9.0/net11.0 builds v3626 | All exit 0; 36.8/40.0/41.1 seconds; `--no-restore --no-dependencies` using the existing physical closure | [net8.0](Evidence/build-owner-net8/), [net9.0](Evidence/build-owner-net9/), [net11.0](Evidence/build-owner-net11/) |
| Genuine-reference-compiled typed caller | Not run for this pair | No generic replay/binding acceptance claim |

The metadata receipt records a combined six-type/33-operation run. This dossier retains only the two Return type extraction/comparison directories and a scoped [exit-row extract](Evidence/metadata/results/return-process-exits.tsv). The three shared body-proof reports each also contain WritingCancelledEventHandler and WritingProgressChangedEventHandler; those two entries supply context and make no Return behavior claim. The Return class comparator rejected 133 leaf and 71 cardinality mutations per official actor; the Return delegate rejected 168 and 83 respectively. Metadata inspection reads genuine PE bytes on Linux and supplies no Windows behavior oracle.

The body proofs check runtime-generated delegate members with no authored executable IL; their shared three-delegate denominator is distinct from the measured 7-line payload denominator. Zero product branches are N/A. Raw Cobertura is only 2,169 bytes and is retained uncompressed; its original SHA-256 is `08fb6f7dd0616057001758d5d24161f9d96dd1d2f31fcb342e1cb5e07694b8c2`, also pinned by the evaluated coverage JSON. Full test/metadata source inputs and original scratch receipts remain root's provenance; no DLL or PDB is duplicated here.

## Final sources and source authority

The [current product snapshots](Source/) were copied from live source after root corrections. ReturnEventArgs SHA-256 is `d03bc32087de2c967f4162977d1546ce585978325dee6135c1c7341c304abd52`, matching the measured coverage source; ReturnEventHandler is `1c2a6bf58c711fee345270c2703e63068fd2e3aef8d2ff457e1b0b84e096fe24`. Root corrected the constructor XML summary after the v3599 SST1642 failure. Final [test/project snapshots](Evidence/focused-source/) include the v3610/v3616 corrections and shorter local SST1461 justifications; the project is renamed `ReturnFocusedTests.csproj` to avoid collision with older `FocusedTests` artifacts. Prior failing analyzer attempts remain in raw root scratch, not this passing-results packet. The [reviewer manifest](Source/reviewer-SHA256SUMS.txt) is historical source-only provenance and does not pin the corrected final class or final tests.

Task-pinned WPF 10.0.13 source commit: `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Complete [ReturnEventArgs source](Guidance/ReturnEventArgs.cs), [PageFunction source](Guidance/PageFunction.cs) containing the delegate at line 221, [PresentationFramework reference C#](Guidance/PresentationFramework.ref.cs.txt) containing the selected contracts at lines 12281–12287, and full [MIT license](Guidance/LICENSE.TXT) are retained unchanged. PageFunction is declaration provenance only and is not proposed product code.

The genuine reference PresentationFramework DLL SHA-256 is `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`; genuine runtime owner SHA-256 is `c6950a0d6addfb7a365c11fe0aa82a4677043a263102f1779aa9be8fd3624019`. Root's actor manifests retain the full physical closure identities/hashes, including historical supporting owners; this is not a newly built whole-product closure claim. Input paths in receipts preserve provenance and need not exist on another machine.

Only root ran managed commands. This documentation follow-up performed source/evidence copying and text preparation, with no managed execution, Git operation or live documentation/product write. Root's two-type approval does not extend to PageFunction/navigation lifecycle, genuine Windows behavior, package publication or whole-WPF parity. Final packet checks and integration remain root work.
