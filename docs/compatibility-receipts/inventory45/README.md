# Frozen declaration inventory — 23 October 2026

This metadata-only inventory froze six physical Debug/net10.0 producer outputs
while the worktree was clean at observed HEAD
`3c93093afb21b4143df3ae6b009293822a149f85`. It predates the Style resource and
sealing changes. Input hashes identify the inspected bytes; this receipt does
not certify an exact Git source-to-binary build relationship.

The selected reference inputs are 22 genuine Windows Desktop 10.0.13 reference
assemblies. Framework dependency references are excluded from the denominator.
Microsoft assemblies were inspected as metadata and were not executed.

| Observation | Selected 22 references | Four core reference families |
| --- | ---: | ---: |
| Accessible reference types | 2,428 | 1,928 |
| Present reference names | 1,401 | 1,401 |
| Absent reference names | 1,027 | 527 |
| Reference declaration rows | 37,100 | 30,246 |
| Strict matched rows | 16,421 | 16,421 |
| Missing strict rows overall | 20,679 | 13,825 |
| Missing strict rows on present types | 4,450 | 4,450 |

The four reference families are PresentationCore, PresentationFramework,
WindowsBase and System.Xaml. The six candidate producers are PresentationCore,
PresentationFramework, WindowsBase, the RPF.WindowsBase legacy shim, RPF.Core
and System.Xaml. Other RPF product assemblies were excluded; absence from these
candidates does not prove an API is absent from every RPF assembly.

There are 117 additional candidate type names containing 1,233 declaration rows,
and 992 additional strict rows on present reference types. Additional declarations
are not automatically compatibility defects. The scanner reports 18 base-type,
56 direct-interface and 10 type-shape mismatches; these sets can overlap.
The dependency planner verified 1,557 edges and passed its 19 self-checks.

`exact-counts.json` records exact totals, family subtotals and major gaps.
`expanded-inputs.json`, `core-inputs.json`, input hash records and `execution.json`
record the frozen input identities and guarded scanner run. The unmodified
SupportingAudit and WpfApiPriorityPlan helpers were copied and built independently
under `/tmp/rpf-inventory45`; full declaration rows and the dependency worklist
remain there alongside replay commands in its README. This concise repository
receipt does not include those local frozen binaries or the full row corpus.

The cache contains the authoritative packs under
`~/.nuget/packages/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0` and
`~/.nuget/packages/microsoft.netcore.app.ref/10.0.13/ref/net10.0`. The older capture
helper hardcodes Release outputs and obsolete producer paths, so a separate C#
manifest preparer supplied its documented guarded manifest format. Existing
scanner, planner and summary implementations were used without changes.

Strict rows use the scanner's normalized signatures, flags and default blobs.
They do not exhaustively compare attributes, nullable annotations, assembly
identity, transitive generic inheritance or callable inherited declarations.
Rendering, XAML/BAML, threading, lifetime, native services and application
compatibility require separate evidence. No functional percentage or complete
type certification is implied. Historical inventories remain unchanged.
