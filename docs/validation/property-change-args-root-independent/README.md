# Current root event-argument contract review

Independent integration gate over parent `55266944`, using the actual current 18-file RPF product closure. This replaces neither the [historical worker record](../property-change-args-contracts/README.md) nor the [root regression record](../property-change-args-root/README.md).

All selected checks passed:

- One public `DependencyPropertyChangedEventArgs` struct, nine declared public constructor/method rows and three property views match pinned WPF 10.0.13 reference metadata exactly. The raw comparison includes flags, interfaces, modifiers, parameter names, recursive nullability and compiler/semantic attributes; only owning assembly and snapshot labels are excluded. The comparator's legacy `comparedDelegates: 1` field represents this one struct.
- The actual preceding NRT closure has seven distinct nullable-position differences plus three duplicate property views. The current closure has zero. No Microsoft implementation was executed or inspected.
- The args' one field and internal storage's three fields preserve their actual flags, attributes and nullable states. All 25 own generated-source body/initializer token sequences are unchanged. The preimage was regenerated using the existing generator, current unchanged schema and the committed parent template; its hash independently matches `c03696ae…`. This is a source-token comparison, not an emitted-IL claim.
- The unchanged genuine-reference caller (`870e27c3…`) returns 31 on both actual closures. The fresh actual RPF SDK caller (`19741c7b…`) returns 31 on the current closure, with private implementation, facade and framework paths/hashes recorded. All three process exits are zero. The unchanged physical source is `2a0c1f9e…`; the current SDK build passes with zero warnings/errors in 2.99 seconds. Six explicit references and their identical output copies appear in [sdk-references.json](sdk-references.json).

Only `Caller.Run` executes. `ConstructorInputs` and `EqualityInput` provide compile admission for oblivious public signatures; null equality behavior remains a separate audit. This gate does not certify every struct runtime behavior, platform rendering, threading, CPU speed or native WPF performance.

[summary.json](summary.json) binds the current WB, facade, PF and caller hashes. [guards.json](guards.json) records explicit passing counts for 534 producer inputs, both 18-product sets, both 66-file minimal private runtimes, actor inputs and tool closure. Full check logs remain in ignored artifacts; hashed input manifests and numeric results keep this bundle compact. The copied `run.sh` records exact local commands and original frozen actor/tool locations; use a new artifact directory for a fresh run.

Reproduction sources already published in this repository:

- [Public metadata reader](../property-change-args-contracts/audit-sources/PublicMetadata.cs.txt), [nullable comparator](../property-change-args-contracts/audit-sources/NullableComparison.cs.txt), and [own-field reader](../property-change-args-contracts/audit-sources/OwnFields.cs.txt).
- [Own-source token audit](../../../../validation/NullableFoundationContracts/Audit/BodyCheck.cs) and [generator](../../../../tools/GenerateWpfEventApi.cs).
- [Private fixture host](../property-callback-contracts-root-independent/tools/private-host/PrivateFixtureRunner.cs.txt), [actual SDK project](../../../../validation/PropertyChangeArgsContracts/SourceSdk/PropertyChangeArgs.SourceSdk.csproj), and [unchanged shared caller](../../../../validation/PropertyChangeArgsContracts/Shared/Caller.cs).

The historical worker's rejected pre-Application test actor and its 11 failures remain in that worker's record. They are not relabelled as current evidence. Root owns the separate current full-suite results.
