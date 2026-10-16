# Visual ancestry validation

This isolated feature was built from published parent `2cfe9c740b6ff1cadcc0ed15c2f8f53d941f8439` after a locked fast-forward-only pull. Its baseline is the coherent published Freezable closure. All 536 recorded producer inputs matched this worktree before the new file; the candidate ledger adds that one producer input. The worktree used sparse checkout and did not modify the Browser, the pending VisualParent migration, existing product bodies, or existing test assertions.

| Gate | Result |
| --- | --- |
| Genuine WPF 10.0.13 strict build, unchanged shared source | 0 warnings/errors |
| Actual RPF SDK, same source | Before: 3 CS1061; after: 0 warnings/errors |
| Frozen genuine DLL, actual RPF parent controls | 2D and mixed-viewport controls pass before/after |
| Frozen genuine DLL, actual ancestry calls | Before: MissingMethodException; after: pass |
| New canonical metadata | 3 exact public nonvirtual signatures; effective nullable positions and non-nullable attributes match |
| Existing Visual declarations and implementation | 21 existing callable shapes unchanged; 53 existing emitted bodies unchanged |
| Object state | 11 existing fields unchanged; zero new fields or field nullable-carrier changes |
| Strict PC / facade / PF / fresh test actor | 0 warnings/errors |
| Focused operational tests | 11 passed, 0 skipped |
| Full fresh presentation actor, serial | 1,523 passed, 0 skipped |
| Warm C# allocation checks | 9 cases × 20,000 iterations: 0 bytes; allocating control: 8,216 bytes |

The three new method headers emit `NullableContextAttribute(0)` to express the canonical oblivious reference positions inside a nullable-enabled RPF type. Native reference methods have no such raw carrier. These three deliberate raw attribute-placement differences are recorded separately from matching effective nullability and non-nullable attributes. Existing private contracts remain unchanged; three private helpers are added. This does not assert that all pre-existing Visual API or raw metadata differences are resolved.

The initial allocation runner recorded 128 bytes in its first measurement span and zero in the others. That source and binary are retained under the ignored `initial-measurement` ledger. Replaying that same binary with tiered compilation disabled recorded zero in all spans. The final runner warms the same complete measurement loop, preserves separate warmup counts, and passes the unchanged zero-allocation threshold on the default runtime. These observations do not establish an exact cause for the initial 128 bytes. Shared-host timing values are diagnostic only; no native WPF CPU or memory comparison was performed.

Receiver-self inclusion and null/nonvisual/foreign-thread first-error policies are provisional RPF behavior, explicitly tested but not established by the inspected public WPF metadata/docs. The public API XML permits Visual3D common ancestors but does not settle those edge cases. No Microsoft implementation bodies were inspected. This is Linux managed-runtime evidence; Windows/macOS execution remains pending. Native rendering and complete 3D behavior are not certified by these tree queries.

The complete ignored evidence is `artifacts/visual-ancestry` in the isolated worktree, including source/18-product/runtime/actor/reference guards, raw failed setup/style attempts, original allocation harness, TRX results, metadata and IL tools, and the frozen genuine binary. `records/` curates portable text receipts, and `files.sha256` guards this curated record. The complete presentation actor uses the five required implementation runtime DLLs; its dependency graph does not request the WindowsBase facade. The separate genuine-binary observer and measurement closure include the facade from the guarded six-assembly/18-file closure.

The orchestrator must rebuild and replay relevant fixtures against the combined root changes before publication. Isolated passing tests are not proof of the later combined closure.
