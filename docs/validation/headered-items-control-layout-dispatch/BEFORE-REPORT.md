# HeaderedItemsControl before admission

Read-only epoch: `d1a7ae4c46ae7f74fa7a80ba15d380b50c990c73`, fresh locked pull, clean independent sparse repository. No product edits or product builds. Prior plan `bfb1dafa...` and completed B outputs remain immutable.

## Same physical public caller

`callers/Shared/Calls.cs` is byte-identical to the admitted plan source, SHA `4b604556e9bbd717b1ead07602662545905b450178432092ab4da107a41a4191`. Genuine WindowsDesktop10.0.13 reference build: strict0W/E2.66s. Actual repository SDK build: strict0W/E2.16s. The initial SDK setup failure RPF0005 is retained; retry supplied the frozen published real compiler via RPFCompilerPath without changing caller/project or rebuilding the compiler. That compiler SHA is `7631421ee1feb4cfa01a7c873a761f43ef0bc8f294889e45537711f24e2d8988`.

Actors: genuine `65e8f9d15d4e88905f30c2a605a1d99fe553695429c98b89bdf944b60b5a7d29`; SDK `d3de37e8f3b9da5e1c48200485ba52c36a45bdba815f91b8eb90f018e462587c`. Each ran the same eight entries on the published indexing closure. All16 hosts report the correct caller, private context, and exact published product owners: genuine6, SDK5 (no forced unused WindowsBase facade load). Public base MemberRefs in BOTH physical assemblies name Control.MeasureOverride and Control.ArrangeOverride; no Headered/Selector-owned hook is needed. Token bytes differ as expected between caller reference tables.

| Entry | Both actual exits | Actual before result |
|---|---:|---|
| Control | 0 | Healthy constructor/type control |
| SelectorOverrides | 0 | M1/A1, desired/render17x19, valid |
| SelectorBase | 0 | M2/A1, selected identity preserved, own item measured/arranged once, desired30x20 |
| HeaderedOverrides | 1 | M1/A0; header measured before entry, desired17x31, render100x80 |
| HeaderedWithoutHeader | 1 | Canonical arrange still bypassed independently of header presence |
| HeaderedForward | 1 | M2/A0, desired30x32, header/item each measured/arranged once |
| PortableHeaderGeometry | 0 | Existing header12x12 plus item30x20 -> desired30x32 |
| Observe | 0 | Raw genuine/SDK observation objects byte-identical |

There are no unexpected exceptions in these calls. Genuine compile/execution on RPF does not establish native Windows theme behavior. The fixed private host actually runs .NET10.0.12; corelib `26304a2985357b9ee277f273667fcd9c892edae3ee6eba76f739033e95eb39b3`. Published PF is `e2ec0c...`, SX `a71008...`, WB `34c886...`. Complete eighteen-product and runtime guards pass before/after.

## Finite frozen RPF-only journal

Journal compiled strict0W/E2.31s and ran actual0, marker31. All11 rows have Unexpected=null. `records/journal-before.jsonl` is authoritative raw history; compact `journal-summary.jsonl` retains counts and order. Factory/VisualChildren/VisualParent/Bounds are explicitly RPF extensions. Canonical overrides, HeaderTemplateSelector and DataContextChanged are public callback surfaces; their observed ordering is still an RPF observation.

- Default base forwarding: first Measure M1/A0 with measure invalid after item attachment; Arrange remeasures to M2/A0 and valid30x32; cached repeat stable; explicit invalidation M3/A0. Header leaf precedes first owner callback. No-base: M1/A0, desired17x31, header still laid out; item never realized.
- Explicit template: both forwarding and no-base owners see M0/A0, one factory, root23x25 measured/arranged once; cached repeat stable. Clearing Template restores the retained default paths (base M2/A0; no-base M1/A0). An action in canonical MeasureOverride that clears Template never executes BEFORE because the explicit-template branch bypasses it.
- Canonical callback replacing Header before base: old header was already measured; replacement7x9 is current and later measured/arranged, desired30x29, old parent null. This ordering should intentionally change when default work moves inside the base hook.
- Header leaf MeasureOverride installing Template: first pass measures old item/default path and remains invalid; Arrange applies nested template23x25, still invalid; separately requested repeat converges valid. This is existing behavior to preserve/observe, not blanket new layout authority or an admitted lifecycle fix.
- Header selector replacing Header is called twice; the second invocation deliberately returns the same candidate. Its labelled `obsolete` leaf is consequently the accepted CURRENT second selection, not evidence of stale publication. Do not interpret that label as an ownership bug.
- Header presenter detach callback clears Template and replaces Header: both hosts restored, replacement current, old parent null; later desired30x29 and valid. Throwing after replacement preserves exact original exception identity while retaining newer Header and ownership; later layout converges.
- Legacy RPF Core forwarding: Core M2/A1, canonical M2/A0, desired30x32. Preserve the old open bridge, repair inherited canonical dispatch once, and do not duplicate header/item default work.

## Frozen cost protocol

Measure actor compiled strict0W/E2.28s and ran actual0. SAME physical source/DLL must be replayed after any future change. It records36 raw rows, owner-thread identity, actual runtime and cache/count observations. All synchronous rows start/end on one physical owner thread. Background foreign-thread Measure/Arrange reject, leave counts unchanged, then owner recovery is valid. Positive byte[64] allocation is88B/op. CPU ticks are diagnostic only; no quiet-window speed ranking.

Measured before: ordinary DO constructor120B, GetValue0B, cached passes0B. Headered constructor11366.140625B/op for this1024-iteration warmed protocol (do not generalize fractional growth amortization into a fixed object size). Default-header base invalidation: empty112B; own nonempty152B; generated1=192B/16=792B/256=10392B. No-header replacement invalidation72B, no-header base112B; explicit-template invalidation72B in both modes. All cold costs remain in raw data: cold256 is only4 measured+2 warmup trees PER kind, smaller counts16+2, not10k large trees. No-header replacement/template modes are the measured no-base controls; this actor does not claim a full header-bearing no-base allocation matrix.

## Proposed next scope and policy decision

Evidence supports the plan's one-file route: preserve pure legacy Core base bridges; move header/template work into existing internal MeasureControlContent/ArrangeControlContent; use base.MeasureControlContent ONLY for reduced-height retained items; retain Headered's own explicit-template branch because ItemsControl ignores Template; return finalSize from internal arrange without arranging items twice.

Application canonical override entry should intentionally precede default header/template work. No-base replaces it. Base forwarding reads CURRENT Header/Template after callback; no old prefix, finally cleanup, duplicate detach, new fields or protected-owned canonical slot. Existing property-version, detach first-error and container policies stay untouched. The observed header-measure/template convergence behavior is NOT an implicit request to add a fence or retry. Preserve Selector's healthy controls and all explicit partial-descendant/Browser sealing limitations.

Await root review of these concrete observations before product authoring. No product/compiler admission is inferred from this before packet.

## Inputs and reproduction

Working directory is this epoch root. Source guards: `records/caller-source001.sha256` (9), `baseline-inputs.sha256` (10); actors12 and tools7. Product/runtime producer ledgers are pinned without duplicating them. `records/host-summary.jsonl` plus paired observation comparison and raw exits classify all16 outcomes. First SDK setup failure is retained as setup failure, not a missing API proof.

Run public calls with the pinned existing Host.dll:

```
/workspace/toolchains/dotnet/dotnet /dev/shm/rpf-content-control-admission/fixtures/Host/bin/Release/net10.0/Host.dll /dev/shm/rpf-xaml-indexing-reader-admission/final3074/runtime <absolute-caller.dll> unused HeaderedLayoutCalls <entry>
```

Use the same host/protocol with Journal DLL, `HeaderedBeforeCalls Run`, or Measure DLL, `HeaderedMeasureCalls Run`. The full genuine/SDK/journal/cost sources and projects are local; no framework implementation source, native rebuild or Browser component is involved.
