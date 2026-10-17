# Routed property typed dispatch evidence — 2026-10-17

Frozen actor: **v1314**, six physical modules, **1,053 sources**. Scope: typed dispatch and declared payload metadata except assembly ownership. Full API-shape parity remains unaccepted.

| Evidence | Observed result |
| --- | --- |
| Focused tests | 5 PASS |
| Unchanged official-reference caller | Exit 0 |
| Whole-class supplemental coverage | 11/11 lines, 100%; 0 branches, N/A |
| Raw declared metadata comparison | FAIL |
| Semantic declared metadata comparison | FAIL |
| Actual contract-leaf mutation controls | 197 rejected |
| Strict framework-sixth and facade-net10 builds | Each 0 warnings, 0 errors |

[Shared closure/source/build/tool proof](../drag-event-arguments-2026-10-17/README.md) supplies the six-module and 1,053-source provenance. This seal retains its scoped product source, harness fixtures and canonical source/license/hash pins, launcher receipts, focused report, Cobertura coverage, full metadata and failing comparison records. `results/generic-{official,candidate}-v1314.json` are the extracted compared contracts: their sole difference is `assembly`, `PresentationFramework` versus `PresentationCore`. Existing forwarders for both class and delegate remain unchanged. Ownership is an architectural gap and is not normalized.

`history-v1310/` preserves the second legacy metadata attempt, whose failures included nullable/getter differences. Final metadata fixes those declared differences. Initial extraction also failed because MetadataLoadContext does not support `MethodInfo.GetBaseDefinition`; repaired extraction preserves declared virtual/newslot/final/abstract flags and `extractionLimitations`, without fabricated base identity.

The coverage file selects the whole class, including the override. Its 11/11 result is supplemental whole-class evidence, not an independently calculated changed-method percentage; the configured changed-method gate is 98% lines/branches, with zero branches reported N/A.

No DLL/PDB, bin/obj directories or symlinks belong to this archive. `SHA256SUMS` pins archived files. This documentation follow-up performed no builds, tests or Git operations; fresh verification belongs to the coordinating task.
