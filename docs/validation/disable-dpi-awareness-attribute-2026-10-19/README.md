# DisableDpiAwarenessAttribute validation — 19 October 2026

Status: **bounded accepted** on exact integration base `7e5ea2b762cc9cef1e3bfa299c62abd2d1fa768c`. This dossier accompanies the [consumer guide](../../disable-dpi-awareness-attribute.md) and preserves the accepted AttachedPropertyBrowsableWhenAttributePresentAttribute, CollectionViewRegisteringEventArgs, and input-language documentation already present on that base.

## Accepted contract and authorities

`System.Windows.Media.DisableDpiAwarenessAttribute` is physically owned by strong-named `WindowsBase, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35`. It is a public sealed nongeneric `BeforeFieldInit` class derived directly from `System.Attribute`. It has one public parameterless IL instance constructor and no other declared members. Its only type-level custom attribute is `AttributeUsageAttribute` with `AttributeTargets.Assembly`, encoded `AllowMultiple=false`, and the effective default `Inherited=true`.

The primary public authority is Microsoft.WindowsDesktop.App.Ref 10.0.13 `ref/net10.0/WindowsBase.dll`, SHA-256 `f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c`. The canonical dotnet/wpf source is commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`; its complete `DisableDpiAwarenessAttribute.cs` has SHA-256 `9a9741aac220c121c3268c63b575e0f022db64e047ac80f04a790e3031f9a3ce`.

The same source tree's PresentationCore `ModuleInitializer.cs`, SHA-256 `650afd8a66164eab11826bb75414e342baba6623b904b972ad80bc98f2566557`, defines the genuine-WPF behavior boundary. It checks `Assembly.GetEntryAssembly()` for the marker and omits its `user32!SetProcessDPIAware` call when the marker is present. This acceptance does not claim that RPF implements that consumer or that adding the marker actively changes an already established process, thread, or window DPI-awareness context.

Framework-aligned compatibility comparisons also used the official WindowsBase references for .NET 8, 9, and 11. The source and package actors reported exact raw and semantic agreement for every target:

| Target | Official reference | WindowsBase SHA-256 | Source actor | Package actor |
| --- | --- | --- | --- | --- |
| `net8.0` | 8.0.32 | `d25ddf320b13bc3a440175bc6621845cbdb6903ca18910e9a8e8467bc6e7de2d` | exact | exact |
| `net9.0` | 9.0.21 | `3223f84a97188cf272414b11e1440b0b7fd8fcea139af616ed6d57846b3f7a5f` | exact | exact |
| `net10.0` | 10.0.13 | `f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c` | exact | exact |
| `net11.0` | 11.0.0-rc.2.26504.105 | `df21125e8584185254074f25ccee9d4c527804f9abd3faa20712494c383e29e9` | exact | exact |

Each source comparison and each package comparison rejected all 17 deliberate metadata mutations: 17/17 per target, 68/68 in each actor family.

## Technical bytes and guarded composition

The sealed technical archive is `next-wpf-leaf-contract-v3976-integration.tar.gz`, SHA-256 `a2081231af6bb4719d450a3c68a23630774dc762a4a2279bbe086dd17a22fee5`. Its exact-base guard is pinned to `a0310310dbfdc1a265ad4ffa542c3eff9715d31e` and covers nine absent preimages through a sorted NUL-delimited path manifest.

Independent documentation review rechecked every internal SHA-256 row, compared a fresh archive extraction byte-for-byte with the supplied packet directory, admitted only regular files and directories, rejected unsafe archive paths, and replayed the packet guard in a private exact-base clone. The patch's path set, absence preimages, cached apply, and overlay-to-patched-blob identity all passed. The interval from `a0310310` to integration base `7e5ea2b7` changes none of the nine reviewed technical paths, so the technical overlay applied cleanly while retaining the three preceding documentation cohorts. Root integration then retained the product, repository test, and focused project, omitted the evidence-only caller fixtures, and removed an extra no-op call from the constructor to match the canonical empty WPF source body.

| Delivered path group | Count | Preimage on `a0310310` and `7e5ea2b7` |
| --- | ---: | --- |
| Product source | 1 | absent |
| Repository test source | 1 | absent |
| Focused test project | 1 | absent |

The final product source SHA-256 is `beca40300be0421c33e0a69ffee277917d14513b0532a0a956c72a59546f4290`; the repository test SHA-256 is `90ebc2604ffda46a3fd8c14912f358b2a6862a8e90ac50ecb4e29661b61564e9`.

## Retained technical results

The exact-`a0310310` technical run records:

| Gate | `net8.0` | `net9.0` | `net10.0` | `net11.0` |
| --- | ---: | ---: | ---: | ---: |
| Strict owner Release build | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors |
| Focused tests | 3/3 | 3/3 | 3/3 | 3/3 |
| Source caller build and run | pass | pass | pass | pass |
| Package-only caller build and run | pass | pass | pass | pass |
| Source metadata and 17 mutations | pass | pass | pass | pass |
| Package metadata and 17 mutations | pass | pass | pass | pass |

The reviewed technical candidate reported 3/3 executable lines. Final root integration removed its extra `GC.KeepAlive(null)` call, leaving the canonical empty constructor; a fresh `net10.0` coverage run records 2/2 executable lines and no executable branch points. The focused tests cover distinct stateless construction, discovery of exactly one real assembly declaration, and the complete reflected public contract.

A `net10.0` caller compiled only against the official 10.0.13 reference assembly and then ran unchanged through the candidate `GenuineHost`; it passed. This proves reference-compiled consumer binding to the candidate. The execution used the candidate owner and is not a genuine Windows WPF runtime or startup-consumer result.

The pre-integration technical packages at version `0.1.0-disable-dpi-v3976` passed isolated-feed restore, resolved-reference ledger checks, caller builds and runs, package-actor metadata comparisons, and mutation controls. Their retained SHA-256 identities are evidence for that reviewed candidate; root's empty-body correction changes the final package byte identity without changing public metadata:

| Package | SHA-256 |
| --- | --- |
| `RPF.System.Xaml` | `038198cf2b0536578acb67ae9ea7b36ba1c6b312063b8a264268777a0ba97c64` |
| `RPF.Core` | `38ca330813b0400b2d1b8fa53168ef9465c27348e1ed554dfc2a0213612ef19a` |
| `RPF.WindowsBase.Canonical` | `a7724e896efb1047bf9673708cbd7cebae362a5c335f42ba7451814ecc283da3` |

The reviewed technical archive carries the original caller fixtures rather than build outputs, packages, or raw logs. Those executable fixtures are not shipped in the repository because they were evidence actors rather than product tooling and did not have whole-file coverage evidence. Their independently reviewed results remain recorded above. The committed focused project links the repository test source. A focused current-base replay is recorded separately after composition; it does not replace or broaden the exact-base evidence above.

## Exact-current focused replay

After composition on `7e5ea2b7`, root removed the candidate's extra `GC.KeepAlive(null)` call so the explicit constructor has the empty body shown by the pinned WPF source. A fresh isolated strict `net10.0` Release build of `FocusedTests.csproj` passed with 0 warnings and 0 errors. Direct execution passed 3/3 tests with no failures or skips, and an independent `dotnet-coverage` run passed the same tests while recording 2/2 final product lines (100%) with no branch points. The documentation review's earlier current-base replay also passed before this root correction.

The `a0310310..7e5ea2b7` interval changes only the later input-language cohort and has no overlap with the technical paths or their WindowsBase build prerequisites. Under shared-runner compiler contention, the current-base replay was limited to the affected `net10.0` focused gate. The exact-base four-target builds, tests, metadata, mutations, callers, and package checks remain retained compatibility evidence; the final-source strict build, tests, and 100% coverage above control the root constructor correction.

## Acceptance boundary

This slice accepts a stateless managed assembly marker, its reflection behavior, source/reference/package consumer compatibility, and four-target delivery. It does not accept or claim an RPF PresentationCore marker consumer, genuine Windows PresentationCore startup execution, a call to `SetProcessDPIAware`, manifest interaction, process/thread/window DPI-state selection, per-monitor DPI behavior, scaling, layout, rendering, monitor behavior, input-coordinate conversion, or native behavior on Windows, Linux, or macOS.

The official WPF source shows only that its separate Windows startup consumer skips one legacy opt-in call when the entry assembly carries the marker. Applications requiring a particular DPI policy must validate the complete deployed Windows startup path independently.
