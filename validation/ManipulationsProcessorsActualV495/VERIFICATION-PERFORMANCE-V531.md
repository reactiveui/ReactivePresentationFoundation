# Staged source review (v531)

Apply only after ROOTCURRENTactualV524 exits and root reviews the patch. No repository file has been written. No build, execution, test, or Git command was run.

## Primary change

`original-row-proof.patch` changes exactly the final proof call in Frozen.VerifyOriginal and ManipFrozen.VerifyOriginal and adds Shared/OriginalRowProof.cs (already included by each Shared/*.cs compile glob).

Each invocation still executes every existing full inventory SHA256, complete recursive inventory membership check, raw/expanded pin check, original envelope byte comparison, availability/assembly/MVID/reference identity check, and PDB document/source checksum check. Focused audit, restoration, monitor, root source guards, root selected-PDB guards, Projection and ManipProjection are untouched. There is no cache.

The replaced calls compared a pinned row file recursively against the same file, in two independent deserializations. Value equality is tautological for a stable identical file. The replacement separately reads every valid original row once using JsonElement, matches each id to the unique ordered-id list, and checks the pinned row/return/throw counts: inertia 7476/7476/0; manipulation 4128/4096/32. It requires id string, object observation for inertia, and an explicitly present error field (null means return). Malformed input throws/fails; extra/missing/reordered/duplicate ids or wrong counts fail. Ordered ids are reread each invocation and retain complete fixture inventory hashing. The nine-field typed diagnostic stack exception in actual expected-vs-actual comparison is unchanged, with every other nested field still compared.

## Cost and watchdog limits

Previous self-proof consumes 2 * (668413783 + 289679781) bytes of JSON deserialization plus recursive traversal/materialization of every nested field. Replacement consumes one 958093564-byte JSON deserialization pass and inspects only id/error/count; JsonElement also avoids the per-node mutable JsonNode graph. Retained memory remains bounded by serializer buffering and largest row plus 11604 ordered ids, not the entire row corpus. Full raw envelope JsonDocument parsing and complete hashes remain, so no guaranteed runtime or speedup can be claimed without measurement. Parent observed approximately 95 seconds for the previous initial Frozen.Verify; this is an observation, not a new benchmark. Multiple full focused audits plus monitor hashing compete for I/O, and actual full-field comparison remains expensive. 180 seconds may still expire even with this optimization. There is no defensible finite worst-case execution time under arbitrary host contention; the process-tree watchdog supplies the execution bound.

Do not change the current live run or retrospectively reclassify a timeout. If the current collector fails its 180-second bound, a next revision may change BOTH Launcher Program.cs occurrences (180000 to 600000 and the corresponding 180-second diagnostic to 600-second) to an explicit bounded 600-second whole collector process-tree budget. Preserve process-tree kill, stream/output evidence, timeout failure status, and outer orchestration bounds. Do not retry indefinitely or silently extend a live deadline. A staged optional patch is deliberately omitted pending actual failure evidence.

## Verification plan (not executed)

1. After current run ends, inspect/apply the staged patch and verify the only existing source changes are the two original self-proof calls; compare Projection.cs, ManipProjection.cs, focused audits, source/PDB guards, and inventory/hash code byte-for-byte with the reviewed baseline.
2. Compile all three consuming projects to validate shared helper inclusion and JsonElement async enumerable API compatibility.
3. Directly exercise original proof against each genuine pinned rows/id pair and record elapsed time and peak memory; require counts 7476/7476/0 and 4128/4096/32. Compare those identity/count results with the existing self-comparison proof once, outside any live guarded run.
4. Exercise small independent row/id fixtures: reorder, duplicate, missing/extra id, count mismatch, null/nonstring id, missing error/observation, malformed JSON. Each must reject. Valid inertia/manipulation fixtures must produce their explicit expected counts.
5. Check that tampering with any frozen raw/expanded/inventory/source/PDB byte fails the original guards on EACH live audit and restoration; do not bypass or cache hashes. Restore tamper fixtures before full execution.
6. Retain or run meaningful actual-projection mutation coverage: change a non-stack nested field, diagnostic message/hresult/parameter/actualValue/inner/loader/aggregate field, add/remove a diagnostic member, or change a stack on an untyped object; require differences. Only stack strings in an otherwise valid nine-field typed diagnostic on both sides may be ignored.
7. Run one bounded next full collector, retain elapsed phase timings and final restoration/hash/PDB evidence. If a genuine 180-second collector failure was recorded first, root may use a separately reviewed next-revision 600-second bound. Report timeout honestly if that bound also expires.
