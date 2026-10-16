# WPF API declaration baseline — 16 October 2026, 16:30 UTC

Frozen public metadata inspection of six RPF core/facade Release .NET 10 products, captured at 16:29:33.926 UTC. The reference scope is 22 Microsoft Windows Desktop 10.0.13 assemblies. This measures declarations; it does not measure functional WPF parity.

## Frozen counts

| Measure | Matched/present | Reference denominator | Remaining |
| --- | ---: | ---: | ---: |
| Accessible type names | 436 | 2,428 | 1,992 absent |
| Declared SDK-key rows | 5,933 | 37,100 | 31,167 unmatched |
| Strict declaration rows | 5,666 | 37,100 | 31,434 unmatched |

The 436 present types account for 9,908 reference rows: 3,975 SDK-key and 4,242 strict rows remain unmatched within those types. Rows include methods and property/event accessors, so they are not unique APIs. All present names fall within the four core reference assemblies (436/1,928); the other 18 selected reference assemblies contribute 0/500. The candidate scope does not inventory every RPF platform package.

## Comparison with the preserved earlier snapshot

| Measure | Earlier `current` snapshot | 16:30 snapshot | Change |
| --- | ---: | ---: | ---: |
| Present type names | 420 | 436 | +16 |
| SDK-key row matches | 5,706 | 5,933 | +227 |
| Strict row matches | 5,439 | 5,666 | +227 |

These are comparisons of frozen observations with the same reference inputs, not attribution of every difference to a single implementation batch. The earlier [baseline](api-parity-baseline-2026-10-16-current.md) and its historical filenames and counts remain unchanged.

## Largest declaration gaps on present types

| Type | Missing SDK rows | Missing strict rows |
| --- | ---: | ---: |
| `UIElement` | 579 | 586 |
| `ContentElement` | 522 | 522 |
| `IInputElement` | 153 | 153 |
| `FrameworkElement` | 117 | 120 |
| `FrameworkContentElement` | 116 | 119 |
| `FlowDocument` | 113 | 113 |

These metadata differences need inheritance and genuine-caller triage before they can be treated as implementation failures. The dependency worklist retains 2,428 nodes and 1,557 edges to guide prerequisite ordering.

## Interpretation and provenance

SDK keys compare kind/name, staticness, return/parameter types and generic arity. Strict keys additionally retain encoded declaration details, parameter names, flags and constants. Neither key covers all custom attributes, nullable annotations, binary routing, rendering or behavior. Inherited placement and private-accessor artifacts can affect the gaps. Logical assembly-owner matches do not prove every physical facade forwarder. No functional parity percentage follows from these counts.

Capture HEAD was `6a05aa1b719d05b558bccacf61874a1b1818e920` with a dirty working tree. Captured products include compiled, uncommitted PresentationFramework resource work; source fingerprints also include unbuilt XamlSet/Name attribute work. HEAD and source fingerprints therefore do not establish that all captured binaries were built from HEAD or from every captured dirty source. The six own-project producer outputs, frozen hashes and build receipts identify the actual observation.

See the [dated dependency worklist](api-parity-worklist-2026-10-16-1630.json), [machine-readable summary](api-parity-baseline-2026-10-16-1630.json), [compact provenance and hash receipts](validation/api-parity-baseline-2026-10-16-1630/README.md), and [reproduction instructions](../validation/ApiBaseline/README.md).
