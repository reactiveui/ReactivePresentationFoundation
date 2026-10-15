# Recovered Decorator late-initialization source review

Verdict: no blocker in the narrow repair. This is a read-only source review; the reviewer ran no compiler or target runtime. Candidate execution and wider admission remain separate gates owned by the parent and compatibility worker.

Reviewed inputs:

- `artifacts/decorator-recovery/late-init-repair/before.cs.txt`: SHA256 `4810674323f613e11e150ad844c7b73af6fa1b96f5d61ee71846641445cece3b`.
- `artifacts/decorator-recovery/late-init-repair/final-repair.diff`: SHA256 `9595a2ec43773b1efaa1e95afafc1a52bc251d698058ce326bdafa678cb960b9`.
- Final `src/RPF.PresentationFramework/FrameworkElement.ChildTransactions.cs` and frozen `final.cs.txt`: SHA256 `4780c8998eb92af1e6f7dfa0ff852f6be14407ce83aebf836bc111fb3440f52d`.
- Unchanged `src/RPF.PresentationFramework/Decorator.cs`: SHA256 `fed71a9efc055b302de0deb02ce5da4205263d4586b05f84e9af5bc309f6948d`.

The joint publisher retains context and namescope publication before the physical callback. It removes the early initialization traversal and attempts initialization after the independent physical notification, including a logical-only transition with no physical notification. The final guard requires the captured raw logical ownership revision, actual logical parent identity, and physical revision. It deliberately does not reject a still-owned child merely because its context revision changed. Logical failure or staleness does not suppress independent physical delivery. Physical and initialization exceptions preserve the first captured ExceptionDispatchInfo.

Decorator's separately fenced preowned/bare-visual fallback is unchanged and runs only without a new logical token. It therefore does not duplicate the repaired joint initialization traversal. Ordinary logical Add/Remove publication is unchanged. Moving joint initialization after physical callbacks is the bounded RPF completion repair under review; it establishes no native WPF handler-order or initialization-timing equivalence.

The fresh late-descendant positive test adds an uninitialized descendant in the real physical callback and observes initialization before layout or property reads. The preowned control/removal pair distinguishes valid completion from obsolete raw logical authority. The compatibility worker and parent reported the unchanged actor's late-initialization failure against core010; this note does not relabel that negative as final-candidate success.

The separate Current-iterator test correction addresses a fixture precondition: current Panel.Children.Add supplies a visual parent without the assumed logical parent. Its frozen correction uses the existing protected logical-owner helper and raw visual attachment, asserts both owners before the operation, and retains materialization, before-final-read coercion progress, effective value, final ownership, Current and disposal assertions. Original source and actor are preserved under `artifacts/decorator-recovery/test-017-before/`; corrected seven-source ledger is `085c71600c5ec58bb148d8d21d25435c710a2ebbf607b7222ccc58b9f98c6553`, and the correction diff is `277df1735a3f21bcddb21b974238917dcf8ca4cdeb6fd68264fa09f8ecb81052`. Final runtime verification of that corrected fixture is pending.
