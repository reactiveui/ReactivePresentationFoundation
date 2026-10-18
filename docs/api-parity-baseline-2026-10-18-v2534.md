# Frozen declaration inventory v2534 — 18 October 2026

The [publication summary](api-parity-baseline-2026-10-18-v2534.json) compares 22 pinned WPF/shared reference assemblies with six accepted frozen candidate assemblies: PresentationCore, PresentationFramework, WindowsBase, RPF.WindowsBase, RPF.Core and System.Xaml. The metadata-only scanner completed at 08:52:33 UTC. The [provenance dossier](validation/api-parity-inventory-v2534/README.md) records the accepted `typography-v2497-accepted` cohort and verification boundaries.

| Observation | Count |
| --- | ---: |
| Reference public/protected types | 2,428 |
| Present in these six candidates | 880 |
| Absent from these six candidates | 1,548 |
| Reference declared rows, including accessors | 37,100 |
| Reference rows on present types | 13,456 |
| SDK signature matches | 9,604 |
| Strict declared-row matches | 9,363 |
| SDK gaps on present types | 3,852 |
| Strict gaps on present types | 4,093 |

These counts describe declarations, with no functional percentage or complete-type certification. The 23,644 reference rows on absent types remain in the reference/type-comparison evidence; member-gaps JSONL covers present types only. Properties, events and their accessor methods contribute separate rows. The 241 same-SDK-signature strict differences account for the difference between the two gap totals. Declared-placement gaps can be satisfied through inheritance and require caller review.

All 880 present types satisfy the scanner's normalized logical owner/alias rule. That rule does not certify raw defining-assembly identity or physical facade forwarding. Named signature types omit assembly qualification. Nullable annotations, custom attributes, full transitive generic substitution, behavior, XAML/BAML integration, threading, native services and rendering need separate evidence. Absence from these candidates is not platform-wide absence: Ribbon, Manipulations and other module outputs were outside this scan.

The genuine reference inputs are pinned Windows Desktop/shared reference-pack 10.0.13 public/protected PE metadata. System.Printing is the sole explicit ReferenceAssemblyAttribute exception; its pinned reference-pack file is not claimed to be body-free. Raw scanner prose saying “four pinned WPF references” or “Only four WPF assemblies” is preserved historical text, superseded here and by the publication summary: the actual scope is 22 references and six candidates.

The accepted actor is the frozen recovery-v2497 typography cohort. Comparison context is `0dea01b4fab3741285b3db29ffefd650be037d55`; `producerGitCommitVerified=false`. Its authoritative source/artifact digest is `a7024b51d7e1683333a5bf7b1a22f702b519cdefc86a013269815ac94632fc18`. This identifies retained source/artifact bytes, not an exact Git build. Informational version stamps may be stale. Current CharacterMetrics/CharacterMetricsDictionary source and related resources are outside the accepted old snapshot; both types remain absent here, with 21 reference rows each. This makes no claim about current assembled outputs.

Use the [bounded dependency guide](api-parity-worklist-2026-10-18-v2534.md) for ordering. WebBrowser and BrowserInteropHelper remain user-owned excluded work; their retained inventory rows authorize no implementation. The [v1711 baseline](api-parity-baseline-2026-10-17-v1711.md) remains historical evidence.
