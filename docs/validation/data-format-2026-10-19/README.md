# DataFormat validation dossier

Status: **accepted from exact successor-validation base `421dd8b83bdb28a09133781ee5dcf46c3522e36d`.**

This record accompanies the accepted `System.Windows.DataFormat` carrier in physical strong-named assembly `PresentationCore`, supplied by project and package `RPF.PresentationCore`. The compact tracked [root evidence](evidence/README.md) binds the final sources, actors, package, commands, results, negative controls, and dirty-state guard.

## Reviewed contract

| Area | Accepted behavior or shape |
| --- | --- |
| Construction | `DataFormat(string name, int id)` rejects null first, rejects only zero-length names, then stores the exact string reference and signed ID bits. |
| Empty name | `ArgumentException(String)` with null `ParamName`; the message comes from the current-UI-culture resource. |
| Accepted values | Whitespace, embedded-null, and long nonempty names; every signed `Int32` value. |
| Public surface | Public sealed concrete nongeneric class; one constructor; getter-only `Name` and `Id`; two nonvirtual getters; direct `System.Object` base. |
| Resources | One neutral key plus exact `cs`, `de`, `es`, `fr`, `it`, `ja`, `ko`, `pl`, `pt-BR`, `ru`, `tr`, `zh-Hans`, and `zh-Hant` translations. |
| Dependencies | Managed storage and `ResourceManager` lookup only; no plural `DataFormats`, registration, cache, OLE, or native call. |

The selected WPF 10.0.13 reference surface contains five rows: one constructor, two properties, and two public getters with flags `2182`; it has no interface or MethodImpl row. The official source declares generic `System.Private.Windows.Ole.IDataFormat<DataFormat>` and explicit static `Create`. The compiled runtime has two readonly backing fields, two direct interface rows (nongeneric and generic), getter flags `2534`, explicit `Create` flags `145`, and one MethodImpl mapping. The candidate intentionally retains the backing fields while following the REF interface, method, and getter profile. Public-reference comparison and every disclosed runtime-private difference are separate gates.

## Authority

| Authority | Exact identity | Use |
| --- | --- | --- |
| WPF source | dotnet/wpf tag `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`; archive SHA-256 `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` | Constructor, getters, private runtime shape, and canonical resources |
| Reference assembly | `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`; SHA-256 `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` | Public declaration authority |
| Runtime assembly | Same assembly identity; SHA-256 `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` | Selected compiled implementation profile; not an executed Windows oracle |

The complete package, source-member, resource, license, policy, predecessor, and packet identities are in [PINS.md](PINS.md).

## Executed validation scope

The cohort contains four authored tests: valid-value identity and signed boundaries, null rejection, neutral/satellite/fallback behavior, and selected public shape. It also contains one executable source caller, one official-reference compile caller, one executable local-package caller, whole-file coverage selectors for both production C# files, and separate REF/runtime/candidate raw metadata plus symbolic-body expectations. All were executed against the final actors.

The tracked combined C# validator uses `PEReader`, `System.Reflection.Metadata`, and `ZipArchive` without loading inspected assemblies. Its complete handwritten source passes 639/642 lines and 240/243 branches (99.53% and 98.77%) with coherent leaf/union hit-loss failures. The package caller restores through a 45-package hash-listed local feed and a new empty cache for every target; removing the exact `RPF.Core` dependency produces the intended `NU1101`.

## Root evidence

Every row below is bound to the final composed sources and binaries by the tracked [evidence manifest](evidence/MANIFEST.sha256).

| Evidence group | Accepted result |
| --- | --- |
| Composition and policy | Guarded navigation preimages, collision/case/symlink checks, evaluated items, central versions, analyzers, and private-worktree isolation pass. The 63f-to-9e interval has zero intersection with all 202 destinations in the exact-63f predecessor packet; six exact-9e evidence additions bring that packet to 208 mapped destinations. The [exact-421 successor review](EXACT-421-SUCCESSOR.md) records zero technical overlap and the semantic reconstruction of all four navigation files. |
| Builds and focused behavior | 24/24 strict four-target actor builds have zero warnings/errors; main and focused actors each pass 4/4 on every target. |
| Coverage | Product files and union are 100%; the validator is 639/642 lines and 240/243 branches. Every per-file/union loss control returns 1. |
| Metadata and IL | No-load raw metadata and symbolic bodies pass for REF, runtime, four source actors, and four package actors. The two runtime interfaces, getter flags `2534`, `Create` flags `145`, and one MethodImpl remain explicit. |
| Resources | All four source and four package TFMs contain the exact neutral base and 13 one-key satellites with exact culture/value identities. |
| Package and callers | The 67-entry package, genuine-reference compile, four source runs, and four new-empty-cache package runs pass; all eight executable observations are exact. |
| Negative controls | The 80-case validator suite plus project, feed, coverage, dirty, and evidence controls reach the intended semantic gates with exact nonzero exits. |
| Documentation and evidence | Link/fragment checks, nonempty tracked receipts, deterministic manifest/seal, final diff, authorized external-delta isolation, and immediate dirty-state equality pass. |

The stable-path [root result ledger](ROOT-RESULTS-PENDING.md) contains exact final counts, hashes, and receipt paths. The filename is retained so predecessor links remain valid.

## Claim boundary

The accepted evidence establishes only the selected five-row public contract, managed construction/getter behavior, localized empty-name diagnostics, deliberate private-helper omission, four-target candidate execution, measured whole-file product/tool coverage, selected callers, and the inspected four-target package surface.

It does not establish clipboard-format registration, the plural `DataFormats` catalog, OLE/native integration, the omitted runtime-private interface, official Windows runtime execution, or whole-WPF parity.

The [consumer guide](../../data-format.md) describes the accepted API and this evidence boundary.
