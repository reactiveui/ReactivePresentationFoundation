# WPF API declaration baseline — 16 October 2026, 18:51 UTC

Frozen public metadata inspection of six RPF core/facade own-project Release .NET 10 products, captured at `2026-10-16T18:51:43.7274891+00:00`. The reference scope remains 22 genuine Microsoft Windows Desktop 10.0.13 assemblies. This measures declarations and does not measure functional WPF parity.

| Measure | Matched/present | Reference denominator | Remaining |
| --- | ---: | ---: | ---: |
| Accessible type names | 472 | 2,428 | 1,956 absent |
| Declared SDK-key rows | 6,171 | 37,100 | 30,929 unmatched |
| Strict declaration rows | 5,915 | 37,100 | 31,185 unmatched |

The 472 present types account for 10,164 reference rows: 3,993 SDK-key and 4,249 strict rows remain unmatched within those types. Rows include methods and property/event accessors, so they are not unique APIs. The candidate scope does not inventory every RPF platform package.

Compared with the preserved [17:40 snapshot](api-parity-baseline-2026-10-16-1740.md), this observation changes present names by +19, SDK-key matches by +114 and strict matches by +121. Reference guards remain identical. Historical snapshots and counts remain unchanged; these differences are not attributed to one implementation batch.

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

These differences require inheritance and genuine-caller triage before implementation. The [dated dependency worklist](api-parity-worklist-2026-10-16-1851.json) contains 2,428 nodes and 1,557 recomputed edges with verified topological order. It certifies zero types complete. WebBrowser and BrowserInteropHelper remain user-owned excluded work.

SDK keys compare kind/name, staticness, return/parameter types and generic arity. Strict keys additionally retain encoded declaration details, parameter names, flags and constants. Neither key covers all custom attributes, nullable annotations, binary routing, rendering or behavior. Inherited placement and private-accessor artifacts can affect gaps. Logical assembly-owner matches do not prove every physical candidate facade forwarder. The System.Printing reference input retains the existing SHA-pinned ReferenceAssemblyAttribute exception. No functional parity percentage follows from these counts.

Capture HEAD was `3716a849fec423804ec7bd81fe091c3134f66996`; the full working-tree status is recorded in the provenance. Before the first consumer ran, all 22 canonical reference DLLs, six own-project producer DLLs, 1,160 source fingerprints, tool source/runtime files, framework resolver reference DLLs and attached evidence were hashed. All identities remained unchanged after capture, scan, plan and summary, and frozen product copies match the originals. Source fingerprints and assembly hashes identify inputs; they do not independently establish source-to-binary correspondence.

No product build or functional tests were performed by this metadata task. Five attached root producer-build receipts record PresentationCore, PresentationFramework, Skia, Rust and System.Xaml compilation; they remain separate compilation context. The [compact provenance receipts](validation/api-parity-baseline-2026-10-16-1851/README.md) retain guards, source identities and execution records. The [machine-readable summary](api-parity-baseline-2026-10-16-1851.json) is copied directly from the frozen tool summary. The [raw capture](../artifacts/api-baseline-v7/capture/) retains frozen binaries, full source provenance and metadata audit rows; these ignored files require separate preservation when sharing. See the [reproduction instructions](../validation/ApiBaseline/README.md).


Root independently verified the frozen input/source/tool/resolver/evidence guards and obtained byte-identical fresh reference declarations, type comparisons and summary. A planner rerun on the original verified audit paths reproduced the published worklist byte-for-byte. The fresh-audit worklist retained different audit-path and execution-receipt provenance; that raw comparison remains available in the root review artifacts. The snapshot remains the 18:51 observation after later producer writers were released at 18:54 UTC.
