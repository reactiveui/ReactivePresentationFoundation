# TextChange and TextChangedEventArgs focused validation

The fixture contains eight behavior tests from `tests/RPF.Presentation.Tests/TextChangedEventArgsTests.cs` and one actual default-load-context closure guard. `CandidateDir` must identify the frozen physical candidate assemblies and their eight-entry `CANDIDATE-SHA256SUMS` manifest. The fixture references these candidate DLLs directly and prevents the framework WindowsBase facade from substituting for the candidate reference.

The behavior tests cover all valid undo actions and the shared empty payload, public construction/property signatures, null-id validation before invalid-action checks, collection identity and permitted null, typed dispatch and callback failures, TextChange constructor/setter visibility and stored values, and the current TextBox/RichTextBox payloads. The controls publish `UndoAction.None` with empty changes; this does not test or implement edit-delta generation or undo-stack semantics.

The closure guard checks eight physical assemblies, their hashes/identities and the corresponding assemblies actually loaded in the normal default load context. Plain v2072 passed 9/9 with exit code zero and no timeout. Instrumented binaries require a separately recorded coverage actor policy; the plain hash guard result cannot certify instrumented bytes.

The instrumented v2077 run passed 8/8 behavior tests using the tree-node filter and excluded the plain physical-hash guard because instrumentation changes binary bytes. Source-bound coverage measured 37/37 executable lines and 6/6 branches (100% each) across whole TextChange.cs and TextChangedEventArgs.cs and the declared changed caller ranges. Original physical DLL/PDB hashes were restored and verified; sealing also checks the privately retired fixture tree against the original frozen cohort.

All 11 independent PE contract gates passed; missing-type and wrong-assembly controls failed. The official-reference caller's unchanged bytes executed with typed dispatch and result 73 against eight physical candidate actors. Three separate SDK compiler negatives and fifteen closure negatives were rejected. The [OfficialCaller](OfficialCaller/README.md) harness supplies the caller sources and pinned reference policy for reproduction.

See the [consumer guide](../../docs/text-change-events.md) and [dated evidence dossier](../../docs/validation/text-change-events-2026-10-18/README.md) for receipts and exact scope. Genuine-runtime metadata equality does not turn the retained reference-only raw failures into passes. No Windows execution is claimed.
