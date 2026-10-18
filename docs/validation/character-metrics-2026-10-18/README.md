# CharacterMetrics validation — 18 October 2026

The [consumer guide](../../character-metrics.md) describes the CharacterMetrics source integrated from v2491 with the final v2532 analyzer correction. Strict net10.0 actual-product compilation, all eight behavioral tests, exact raw public metadata, 140-check genuine-reference consumer replay, localization checks, whole two-file coverage and final integrated main-project build/run **PASS**. Source-only archive and independent review are retained beside this record. This section validates net10.0 only; other target frameworks have not been validated for this addition. This record does not claim genuine Windows WPF execution or device-font/formatter integration.

## Bounded contract and source

`System.Windows.Media.CharacterMetrics` is a public unsealed BeforeFieldInit class derived from `System.Object`, with no declared interfaces or custom type attributes. Its public contract contains two constructors, eight properties and eleven methods including accessors: 21 member inventory rows. `Metrics` has a getter and setter; the seven Double properties are getter-only. Public reference parameters retain oblivious nullability. There are no equality operators or `IEquatable` interface.

The implementation preserves required width/height, five optional comma-separated fields, invariant decimal parsing without exponent/thousands styles, explicit ASCII-space handling, atomic validation and mutation, NaN rejection, 100-em bounds, negative-advance rejection after clamping, sparse optional-field serialization, and constructor-null ANE versus setter-null NRE. Exact equality ignores baseline, while the unchecked canonical mutable hash includes baseline. Derived instances participate in equality.

Two product C# files and 14 resource files supply the implementation and localization. All seven diagnostic keys are retained in neutral English plus cs, de, es, fr, it, ja, ko, pl, pt-BR, ru, tr, zh-Hans and zh-Hant. Resources use CurrentUICulture lookup and CurrentCulture diagnostic formatting; metric parsing/output use invariant culture. Source presence alone does not prove satellite loading. All eight CharacterMetrics behavioral methods pass in the actual-DLL fixture and separately in the final integrated main-project run.

| Adopted product source | Executed source SHA-256 |
| --- | --- |
| `src/RPF.PresentationCore/CharacterMetrics.cs` | `93183fb019ff0ccb21b39f8df705dda01d2615fc91234a395f7415511e782d5b` |
| `src/RPF.PresentationCore/CharacterMetricsResources.cs` | `7393485172ea978d831f6d0af83c29c2118ce2d4f59f55c3f79b18abb25e5f81` |

These identify the executed source cohort. The final implementation correction is `/tmp/character-metrics-analyzers-v2532/CharacterMetrics.cs`; the resource accessor is unchanged from v2491. The measured private fixture retains its original test source. The final main-test source has the mechanical style changes described below and its own passing execution receipt. The fixture's proposal-source binding was refreshed before execution. Earlier failed attempts are retained separately.

## Gates and evidence status

| Gate | Current status | Input or required receipt |
| --- | --- | --- |
| Canonical source, license and genuine public metadata | Retained and inspected | `/tmp/next-text-leaf-v2447/RESEARCH.txt`, `PROVENANCE.txt`, `SHA256SUMS.txt`, `sourcepins`; genuine metadata below |
| Source/analyzer preflight | Source-only review complete; no compiler PASS | `/tmp/character-metrics-preflight-v2491/REPORT.md` |
| Initial strict net10.0 build | Historical FAIL; exit 1, no timeout, process elapsed 32.6993916 s | `/tmp/character-metrics-v2529-strict-bounded/receipt.json`, `stdout.log`, `stderr.log`; corrected by v2532 |
| Final strict net10.0 build | PASS; exit 0, no timeout, zero warnings/errors, 78.05 s | `/tmp/character-metrics-v2535-strict-bounded/receipt.json`, `stdout.log`, `stderr.log` |
| Other target frameworks | NOT VALIDATED for this addition | net8.0, net9.0 and net11.0; earlier slice builds do not validate this source |
| Final actual-DLL fixture compile | PASS; zero warnings/errors, build-reported 4.96 s | `/tmp/character-metrics-v2544-fixture-build/receipt.json`, `stdout.log`, `stderr.log`; fixture `/tmp/character-metrics-fixture-v2493` |
| Plain actual-product fixture | PASS; 9 passed, 0 failed/skipped, 420 ms | `/tmp/character-metrics-v2547-plain/receipt.json`, `stdout.log`, `stderr.log` |
| Final strict integrated main-test build | PASS; exit 0, no timeout, zero warnings/errors, 96.65 s | `/tmp/character-metrics-v2573-main-tests-build/receipt.json`, `stdout.log`, `stderr.log` |
| Eight main CharacterMetrics test methods | PASS; 8 passed, 0 failed/skipped, 595 ms; exit 0, no timeout | `/tmp/character-metrics-v2576-main-tests/receipt.json`, `stdout.log`, `stderr.log` |
| Exact raw public metadata comparison | PASS; rawEqual=true, 470 leaf and 234 cardinality mutations rejected | `/tmp/character-metrics-v2549-candidate.json`, `/tmp/character-metrics-v2549-comparison.json` |
| Official-reference caller compilation and freeze | PASS; zero warnings/errors, 2.08 s | `/tmp/character-metrics-v2540-genuine-build`; `/tmp/character-metrics-v2540-frozen-caller.sha256` |
| Genuine-reference consumer replay | PASS; exactly 140 checks, dispatchExecuted=true, guardOnly=false | `/tmp/character-metrics-v2548-sdk-replay/receipt.json`, `stdout.log`, `stderr.log`; `/tmp/character-metrics-v2548-sdk-replay.json` |
| Compiled neutral and 13 satellite resource loading | PASS in actual-product behavioral tests | All seven keys and lookup/format culture checks in the eight test methods |
| Covered actual-product fixture | PASS; 8 passed, 0 failed/skipped, 974 ms | `/tmp/character-metrics-v2550-covered/receipt.json`, `stdout.log`, `stderr.log` |
| Whole new-file executable coverage | PASS; 125/125 lines and 54/54 branches, both 100% | `/tmp/character-metrics-v2550.cobertura.xml`, `/tmp/character-metrics-v2550-coverage-receipt.json` |
| Restored-binary closure fixture | PASS; 1 passed, 0 failed/skipped, 332 ms after hash-verified restoration | `/tmp/character-metrics-v2550-restore.log`; `/tmp/character-metrics-v2553-restored-closure/receipt.json`, `stdout.log`, `stderr.log` |
| Actor/source/PDB binding | PASS; 1,161 logical source records, 1,156 distinct sources and six module pairs verified | `/tmp/recovery-v2543-results/pdb-review/identity-receipt.json`, `pdb-review.log`; five duplicate logical rows |
| Closure controls and final actor integrity | PASS; root reviewed positive and all 15 intended negative rejections; all 43 actor hashes unchanged | `/tmp/character-metrics-v2551-controls`, `/tmp/character-metrics-v2551-controls.log`; `/tmp/character-metrics-v2564-actor-after.log` |
| Non-executable resource/declaration disposition | PASS; 14 resource files, all 98 diagnostic values checked against actual resources; no executable percentage | `/tmp/character-metrics-v2564-non-executable-selection.json`; seven-constant nested enum remains within the selected whole implementation file |
| Source-only evidence retention and independent extraction | See adjacent archive review | Archive, sidecar, inventories and independent review |
| Independent final source and actual-receipt review | PASS for inspected source/net10.0 receipts; archive extraction outside review scope | `/tmp/character-metrics-final-review-v2571/REPORT.md` |

Compilation and runtime acceptance in this section are limited to net10.0. Other supported target frameworks remain unvalidated for this addition. Behavior, coverage and caller results identify their runtime and physical actor. Existing declaration inventories are partial dated observations and do not establish full WPF API or behavioral parity. No installed-package consumer acceptance is claimed for this slice.

The net10.0 fixture compiles no replacement product declaration. Its nine plain cases comprise eight CharacterMetrics behavior cases and a physical-closure case. Coverage runs the eight behavioral cases; the closure case is run separately after restoring all instrumented DLL/PDB files and verifying their original hashes.

| Whole executable file | Lines | Branches |
| --- | --- | --- |
| `CharacterMetrics.cs` | 116/116, 100% | 54/54, 100% |
| `CharacterMetricsResources.cs` | 9/9, 100% | 0/0, N/A |
| Total | 125/125, 100% | 54/54, 100% |

Both files are selected whole with `ranges=null`; the source hashes match the adopted table. The report SHA-256 is `58afa1ea589d1b22801b50bb0e8ce2267bd194adb39cf4cbb38722b5f1db7731`. Both files meet the 98% line gate; the implementation meets the branch gate and the accessor's zero branch denominator is N/A.

## Frozen consumer and actor binding

The genuine-SDK-compiled caller is `/tmp/character-metrics-caller-v2500/frozen/CharacterMetricsOfficialCallerV2500.dll`, SHA-256 `65936caf489dfdec7339432d79abd25405b9c86bb66c83cec37de8bfe9772772`, MVID `cede4b54-84af-437f-a40c-f35c6c51d270`. Its 140 returned checks cover public constructors, getters/setter, invariant parsing/output, atomic validation, equality, canonical hashing and bounded public shape. It executes against RPF, without running Microsoft WPF.

The actor is `/tmp/recovery-v2543-actor`, retained sources `/tmp/recovery-v2543-sources`, results `/tmp/recovery-v2543-results`. The eight-actor manifest SHA-256 is `2f769811c4cd66e7de3b6b43a3a9a82ba2415418f51df16ec3e4d8fbb1aac27e`. Actual PresentationCore SHA-256 is `584d9daee5fbd73d0621ca65ce9f11692e5b2ba1961e4645424d4ca4270663a8`, MVID `da7fae77-25cf-41f5-8ced-71f95b8abf57`. The actor inventory binds 43 files. Initial actor preparation failed because the PresentationFramework bin directory did not contain the required dependency closure. The corrected actor uses four unchanged dependency files from the accepted v2497 actor and 26 fresh actual PresentationCore/PresentationFramework satellite files from the producer; it does not reuse stale satellite evidence.

The initial v2529 build failed analyzer checks before the v2532 correction and passing v2535 build. Genuine-caller build attempts v2530/v2533/v2536 preceded the corrected v2540 compilation/freeze. Their logs remain historical failures and do not replace the final passing receipts. Archive sealing and independent extraction review have separate records beside this dossier.

The initial integrated main-test strict build v2558 failed eight test-style diagnostics. Root replaced seven empty-string literals with `string.Empty` and inlined an index array without changing assertions. The v2566 build then reported four magic-number diagnostics; root replaced those field-index literals with four named constants. The complete original-to-final mechanical diff is `/tmp/character-metrics-v2573-final-test-style.diff`. The measured private fixture remains unchanged; its passing behavior and coverage receipts apply to that private source cohort. The later final main-test revision separately passes the v2573 strict build and v2576 eight-method actual-product run. This preserves the distinction between the measured fixture and the independently executed final main-test file.

## Retained source and oracle provenance

Canonical source is [dotnet/wpf v10.0.13](https://github.com/dotnet/wpf/releases/tag/v10.0.13), commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Complete source pins retain CharacterMetrics, CompositeFontParser validation helpers, LineServices constants, TypeConverterHelper culture selection, neutral Strings.resx and all 13 original XLF translations. The original .NET Foundation attribution and MIT license remain required.

The canonical archive was previously downloaded from the pinned commit's codeload URL and retained at `/tmp/text-run-dependencies-v2372/evidence/wpf-4726a1a.tar.gz`, SHA-256 `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`. This documentation work performed no download, managed extraction, build or test.

| Retained input | SHA-256 |
| --- | --- |
| [CharacterMetrics.cs](https://raw.githubusercontent.com/dotnet/wpf/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/CharacterMetrics.cs) | `6c96676da7de773ac999bc10cbf0ab3a23a39159d651d16efbaa2420be61e92b` |
| [WPF MIT license](https://raw.githubusercontent.com/dotnet/wpf/4726a1a94599e1c2aa090f5326e2ca930f016c7d/LICENSE.TXT) | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |
| `/tmp/character-metrics-genuine-v2456/CharacterMetrics.json` | `b988876c68b0b31b50ae9a8a8a0ad113fa4eb59e1cf9cfbe9813a0089c4bfcd4` |

The genuine metadata oracle identifies `/tmp/genuine-wpf-runtime-v2169/PresentationCore.dll`, SHA-256 `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31`, MVID `6cb5dedb-eea3-4832-9a08-c0225e9ff82f`, assembly identity `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. It was supplied by prior root work and copied unchanged as `sourcepins/CharacterMetrics.runtime.metadata.json`. This establishes genuine metadata, without establishing candidate equality or Windows execution.

The public reference baseline independently supplies the 21 member rows; its official PresentationCore reference SHA-256 is `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`. Adaptations use private complete reachable validation helpers/constants, invariant culture identical to the canonical helper value, explicit unchecked hashing and the existing RPF ResourceManager convention. They introduce no public factory or unsupported native-call stub.

## Remaining boundary

The source-only [archive](evidence.tar.gz) has an adjacent SHA-256 sidecar and independent [archive review](archive-review.md). Their verification results are retained separately so this embedded dossier does not contain its own archive hash. The archive retains canonical sources/license, final product sources, unchanged executed private fixture, final main-test style revision, raw process receipts including historical failures, exact metadata and mutation comparison, frozen-caller source/identities/replay, resource disposition, actor/source/PDB inventories, restoration and closure controls, and these four documents. Microsoft/candidate binaries and PDB backups are represented by identities and inventories.

No device-font discovery, font-engine consumer, shaping, glyph measurement, layout, rendering or native formatter integration is supplied. The executed genuine-reference compilation/replay against RPF remains distinct from genuine Windows WPF runtime execution. The existing Typography, NumberSubstitution and project-runtime-identity records retain their own acceptance boundaries; these navigation updates do not amend those records or any historical inventory.
