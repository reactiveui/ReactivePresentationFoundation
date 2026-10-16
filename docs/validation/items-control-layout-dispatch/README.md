# ItemsControl inherited layout dispatch

Final source parent: `1ec5adbc741013509a3d8a48abb5bac3125baf91`. The candidate PresentationFramework implementation is SHA-256 `e2ec0c5877ce4da8bb95488c12df81110e71438442eb2fe56ea69066c470c6d2`. Final System.Xaml is the published writer-service implementation `5b144c890b9379612ea1106665a498960f76045a990aea49ac934584a7fa1efe`; WB remains the published CurrentChanging implementation. No Browser/Servo component was edited or rebuilt.

Only ItemsControl.cs changes product behavior: its existing container measure/arrange bodies move to the existing internal Control hooks, while the open Size-based Core slots become pure base forwards. Calling the inherited canonical override base reaches real default work once; skipping base replaces that layout/realization work. No product fields, owned public/protected override declarations, container algorithm, template policy, TLS, cache or registry are added.

## Results and source epochs

The final coherent composition passes **2,348 Linux tests**: 412 WB, 1,765 PF and 171 Skia, with every result/counter and numeric exit checked. Fifteen new PF rows include the actual three-request preparation-reentry history, original failure/cleanup, cache/geometry, legacy extension, foreign-thread, collapsed and live-idle owner/container lifetime controls. Two new Skia rows verify replacement/base pixels, hit identity and resize.

Normal PF compilation ran at source parent `d46b462fd39ff2233d25c1b78e596a635d1b7417`: actual Csc, repository analyzers, zero warnings/errors, 22.43 s. Fresh PF and Skia test compilers passed in 40.51 s and 7.37 s. Native copy-local item queries are empty with both copy-local properties disabled; dependency product compilation/native copies were avoided. The real Git clone supplied normal version/SourceLink metadata; no MinVer version override was used. Generated metadata/PDB build-parent identities are preserved rather than rewritten to the final head.

Later commits add pure System.Xaml interfaces and packaging/compiler changes. The selected PF/test/sample C# and project source is unchanged. Packaging adds a project README and changes pack-only items/validation; these differences are retained in continuity records. Final runtime tests ran once after composing the latest SX. Csc input ledgers preserve the actual original reference/compiler/configuration/generated inputs, including the older SX reference used by those compilers. They are not relabeled as freshly compiled against the new interfaces. Noncanonical Core/Skia references are explicitly implementation-as-reference inputs.

Eighteen compatibility hosts on the earlier `f4b0b519` composition pass: eight unchanged genuine caller methods, eight fresh actual-SDK methods and both repaired Items methods from the old SDK caller. Genuine and fresh SDK MemberRef tables retain Control as the base-call declaring owner; raw signatures retain their image-specific type tokens. The same source/project remains under `validation/ContentLayoutDispatch`; the real SDK build passed with zero warnings/errors. Final pure-interface source continuity preserves this behavior; the root orchestrator independently replays the callers.

## Metadata, state and measured allocations

BodyAudit compares all 345 own PF types, 3,981 methods, 3,870 bodies, 1,530 fields, 735 properties and 57 events. Only two Items Core bodies change and two internal overrides are added. Control's canonical protected reuse-slot/nonfinal signatures match the pinned public WPF reference; ContentControl/UserControl/ItemsControl own no new canonical override declarations. All existing fields/headers and unrelated executable bodies match.

Two inserted methods shift the unchanged preparation lambda's generated declaring type from `ItemsControl/<>c__DisplayClass40_0` to `...42_0`. The checker allows this ONE exact full-name pair and still compares complete fields, method metadata, IL, locals and exception regions. Original unnormalized failures and the full raw comparison remain ignored and hashed; the published summary retains the actual closure projections. No WPF implementation body was read.

The same frozen 35-row allocation actor runs on actual **.NET 10.0.12**, owner thread 1, and reports identical values before/after. DO construction is 120 B, GetValue/cached layout 0 B. Items construction averages 7,047.0703125 B in this precise protocol. Empty invalidated item layout is 72 B; nonempty own items 112 B; generated 1/16/256 item paths 152/752/10,352 B. Positive allocation is 88 B. Cold 256-item trees use only four measured repetitions plus two warmups per kind. CPU ticks are diagnostics without a speed-ranking claim. Cost/journal observers and the rendered examples use the qualified f4b runtime; the later SX interfaces do not change their selected producer bodies. Raw actor/host identities are pinned.

## Actual visuals and retained limitations

The normal C# headless application builds with zero warnings/errors and exports fifteen actual PNGs/raw geometry observations. The same binary fails the old Items callback checks before the change, then passes afterward. Base-mode owner callbacks progress from measure 2 / arrange 1 on initial realization to measure 3 / arrange 2 after resize; these are actual cumulative counts, not a claim that both start at one. The dashboard source builds through the actual SDK as a library; all six real mode/resize routed-button scenes pass. No native window is shown and no complete dashboard executable/XAML build is claimed.

| Same replacement scene before | Correct returned-size output | Real base item after resize |
| --- | --- | --- |
| ![Before: red fills allocated slot](images/before-replace-small.png) | ![After: centered red item override](images/ItemsLayoutProbe-replace-small.png) | ![After: real blue own-item child](images/ItemsLayoutProbe-base-resized.png) |

Template-ignore behavior is deliberately preserved: merely assigning Template does not create/layout it, and explicit ApplyTemplate can own an extra root without making this default item host arrange it. Proper ItemsPresenter/theme hosting, complete headered/selector/ComboBox/TabControl routes and final FrameworkElement Core sealing remain separate work. Native Windows/macOS and overflow clipping remain unverified.

Historical failures remain classified: the initial missing test namespace and fixture host-type correction, strict fixture/style diagnostics, the first baseline guard's wrong working directory, and unnormalized closure audit failures. The admission report's overly broad 72-B item-invalidated summary is explicitly corrected by the published cost rows and correction note; raw values were always preserved. No passing assertion was weakened to accommodate product behavior.

Reproduction source is in [validation/ItemsLayoutDispatch](../../../validation/ItemsLayoutDispatch/README.md). Full TRX/HTML and large raw logs stay ignored; `raw-inputs.sha256` pins them, `full-xml.json` parses every result/counter, and the source/compiler/product/runtime ledgers bind the selected inputs. Source-style reviews and final independent review are supplied separately by the orchestrator.
