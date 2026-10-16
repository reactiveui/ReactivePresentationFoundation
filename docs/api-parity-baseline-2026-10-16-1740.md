# WPF API declaration baseline — 16 October 2026, 17:40 UTC

Frozen public metadata inspection of six RPF core/facade Release .NET 10 products, captured at 17:39:29.873 UTC. The reference scope remains the same 22 genuine Microsoft Windows Desktop 10.0.13 assemblies. This measures declarations; it does not measure functional WPF parity.

| Measure | Matched/present | Reference denominator | Remaining |
| --- | ---: | ---: | ---: |
| Accessible type names | 453 | 2,428 | 1,975 absent |
| Declared SDK-key rows | 6,057 | 37,100 | 31,043 unmatched |
| Strict declaration rows | 5,794 | 37,100 | 31,306 unmatched |

The 453 present types account for 10,052 reference rows: 3,995 SDK-key and 4,258 strict rows remain unmatched within those types. Rows include methods and property/event accessors, so they are not unique APIs. All present names fall within the four core reference assemblies (453/1,928); the other 18 selected reference assemblies contribute 0/500. The candidate scope does not inventory every RPF platform package.

Compared with the preserved [16:30 snapshot](api-parity-baseline-2026-10-16-1630.md), this observation adds 17 present type names, 124 SDK-key row matches and 128 strict row matches. The earlier `current` snapshot remains frozen at 420 present names and 5,439 strict matches. These comparisons use identical reference guards and do not attribute every difference to one implementation batch.

The largest declared gaps on present types remain:

| Type | Missing SDK rows | Missing strict rows |
| --- | ---: | ---: |
| `UIElement` | 579 | 582 |
| `ContentElement` | 486 | 486 |
| `IInputElement` | 147 | 147 |
| `FrameworkElement` | 117 | 120 |
| `FrameworkContentElement` | 116 | 119 |
| `FlowDocument` | 113 | 113 |

These differences require inheritance and genuine-caller triage before they can be treated as implementation failures. The [dated dependency worklist](api-parity-worklist-2026-10-16-1740.json) retains 2,428 nodes and 1,557 verified topological edges. It certifies zero types complete. WebBrowser and BrowserInteropHelper remain user-owned excluded work; their inventory rows are retained without implementation authorization.

SDK keys compare kind/name, staticness, return/parameter types and generic arity. Strict keys additionally retain encoded declaration details, parameter names, flags and constants. Neither key covers all custom attributes, nullable annotations, binary routing, rendering or behavior. Inherited placement and private-accessor artifacts can affect gaps. Reference exported forwards are not duplicate TypeDefs; logical assembly-owner matches do not prove every physical candidate facade forwarder. The System.Printing reference-pack input retains the existing SHA-pinned ReferenceAssemblyAttribute exception. No functional parity percentage follows from these counts.

Capture HEAD was `088f403d7b2dd6e4cf79c7e42e01cb1b23523bdf` with a dirty working tree. Source fingerprints include pending ContentFocus changes and concurrent platform/presentation edits. Captured binaries are the six actual own-project outputs selected by exact hashes; HEAD and source fingerprints do not establish that those outputs were built from HEAD or include every captured dirty source. No product build or test was run for this metadata refresh. Build history and behavioral validation require separate producer receipts and review.

The [compact provenance receipts](validation/api-parity-baseline-2026-10-16-1740/README.md) retain guarded manifests, input stability evidence and independent root verification without binaries or large audit rows.

The [machine-readable summary](api-parity-baseline-2026-10-16-1740.json) is copied directly from the frozen tool summary. The local [raw capture](../artifacts/api-parity-baseline-2026-10-16-1740/) retains canonical manifests, full source provenance, six frozen DLLs, reference/candidate declarations, type comparisons, member gaps, metadata execution receipt and consumer command/tool identities. `original-inputs-before.json` and `original-inputs-after.json` pin all 22 original reference and six original producer paths, lengths and SHA-256 values; all were unchanged across the scan, plan and summary. Frozen candidate hashes also match those originals. These raw artifacts are ignored build outputs and must be preserved separately when sharing the report. The [reproduction instructions](../validation/ApiBaseline/README.md) describe a fresh capture; rebuilding later creates a new observation.
