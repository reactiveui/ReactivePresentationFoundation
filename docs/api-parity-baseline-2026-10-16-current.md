# WPF API declaration baseline — 16 October 2026, 21:21 UTC

Frozen public metadata inspection of six RPF core/facade own-project Release .NET 10 products, captured at `2026-10-16T21:21:05.9133304+00:00`. The reference scope remains 22 genuine Microsoft Windows Desktop 10.0.13 assemblies. This measures declarations and does not measure functional WPF parity.

| Measure | Matched/present | Reference denominator | Remaining |
| --- | ---: | ---: | ---: |
| Accessible type names | 522 | 2,428 | 1,906 absent |
| Declared SDK-key rows | 6,573 | 37,100 | 30,527 unmatched |
| Strict declaration rows | 6,323 | 37,100 | 30,777 unmatched |

The 522 present types account for 10,524 reference rows: 3,951 SDK-key and 4,201 strict rows remain unmatched within those types. Rows include methods and property/event accessors, so they are not unique APIs. The candidate scope does not inventory every RPF platform package.

Compared with the preserved [18:51 snapshot](api-parity-baseline-2026-10-16-1851.md), this observation changes present names by +50, SDK-key matches by +402 and strict matches by +408. Reference guards remain identical. Historical snapshots and counts remain unchanged; these differences are not attributed to one implementation batch.

The largest declared gaps on present types are:

| Type | Missing SDK rows | Missing strict rows |
| --- | ---: | ---: |
| `System.Windows.UIElement` | 579 | 582 |
| `System.Windows.ContentElement` | 486 | 486 |
| `System.Windows.IInputElement` | 147 | 147 |
| `System.Windows.FrameworkElement` | 117 | 120 |
| `System.Windows.FrameworkContentElement` | 116 | 119 |
| `System.Windows.Documents.FlowDocument` | 113 | 113 |
| `System.Windows.Controls.Primitives.TextBoxBase` | 105 | 105 |
| `System.Windows.Window` | 105 | 105 |

These differences require inheritance and genuine-caller triage before implementation. The [dated dependency worklist](api-parity-worklist-2026-10-16-2121.json) contains 2,428 nodes and 1,557 recomputed edges with verified topological order. It certifies zero types complete. WebBrowser and BrowserInteropHelper remain user-owned excluded work.

SDK keys compare kind/name, staticness, return/parameter types and generic arity. Strict keys additionally retain encoded declaration details, parameter names, flags and constants. Neither key covers all custom attributes, nullable annotations, binary routing, rendering or behavior. Inherited placement and private-accessor artifacts can affect gaps. The 6,323 strict rows are declaration-shape matches: the scanner normalizes `RPF.WindowsBase` to `WindowsBase`, and its signature keys use assembly-independent type names. They do not establish raw defining-assembly identity or complete physical facade forwarding. The bounded [WindowsBase identity review](../validation/WindowsBaseIdentityReviewV90/REPORT.md) documents the distinction and current evidence; it does not revise these frozen counts. The System.Printing reference input retains the existing SHA-pinned ReferenceAssemblyAttribute exception. No functional parity percentage follows from these counts.

Capture HEAD was `c10d16827ff87da9ab053bf769299dac4769c546`; HEAD tree and working-tree status are recorded in the provenance. All 22 canonical reference DLLs, six own-project producer DLLs, 1,211 source fingerprints, tool source/runtime files, framework resolver reference DLLs and attached evidence were hashed. Producer SHA-256/MVID, source and HEAD guards remained unchanged during the initial copy, completed at `2026-10-16T21:21:06.3125255+00:00`. Root was then released to resume source work while the scanner and planner consumed the frozen products. Tool, resolver, reference and evidence guards passed through the audit; frozen product copies match the captured originals. Source fingerprints and assembly hashes identify inputs; they do not independently establish source-to-binary correspondence.

The selected compilation history is System.Xaml/WindowsBase/facade v34, PresentationFramework v35 and PresentationCore v25 (the successful 22.53-second build). RPF.Core is explicitly reused, byte-identical to the 18:51 frozen Core at SHA-256 `ef882dce4759ef38504ddfbf6b26769633504fccd85589073c903c13d1aa630b`; this capture does not claim a new Core build. Six own-project PDBs, successful build logs, actual build scripts and source/dependency guards are copied as immutable evidence. The provenance retains original paths, sizes, timestamps, hashes and MVIDs.

No product build or functional tests were performed by this metadata task. Attached root producer-build receipts remain separate compilation context. The [compact provenance receipts](validation/api-parity-baseline-2026-10-16-2121/README.md) retain guards, source identities, execution records and compressed raw metadata/build evidence. The [machine-readable summary](api-parity-baseline-2026-10-16-2121.json) is copied directly from the frozen tool summary. The [raw capture](../artifacts/api-baseline-v37/capture/) retains frozen binaries; these ignored binaries require separate preservation for exact replay. See the [reproduction instructions](../validation/ApiBaseline/README.md).

Root independently verified this frozen snapshot at `2026-10-16T21:22:27.7560154+00:00`: all original input guards passed, a fresh audit reproduced all five metadata outputs and the summary byte-for-byte, and a planner rerun on the independently verified original audit paths reproduced the published worklist exactly. [Root evidence](validation/api-parity-baseline-2026-10-16-2121/root-verification.json) records the results. Later product/source changes are outside this snapshot.

