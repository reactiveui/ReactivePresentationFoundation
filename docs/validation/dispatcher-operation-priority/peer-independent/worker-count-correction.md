# Additive arithmetic correction — four-target WindowsBase total

401 +399 +399 +399 =1598 (1,598), not1600 (1,600). Earlier worker handoff messages used the incorrect1600 shorthand; those statements are superseded. The raw four TRX counts, numeric exits, per-target compiler/runtime receipts and actual FinalEvidence per-target outcomes are correct. No product/source/test/report bytes were changed, no gate rerun, and no frozen READY manifest was replaced.

The separate current composition399 WB +1706 PF +167 Skia =2272 is correct. These framework-specific executions overlap with the current composition and must not be presented as a sum of unique tests.

Affected frozen file wording:

1. /workspace/rpf-api-workers/dispatcher-priority-setter-implementation/docs/validation/dispatcher-operation-priority/README.md — first paragraph says `not3872 unique tests`. Although negative rather than an asserted total,3872 was derived from the incorrect shorthand. Replace that comparison in root's explicitly qualified import with the positive per-target1598 explanation and separate correct2272 composition; do not label their sum unique.
2. /dev/shm/rpf-priority-final-independent/FINAL-REVIEW.md — matching `not3872 unique tests` wording has the same provenance. Reviewer owns its separate additive correction; original review/manifest remain frozen.

No1600/3872 arithmetic wording appears in the user guide docs/dispatcher-operation-priority.md, delivery/README.md, validation/DispatcherOperationPriority/README.md or FinalEvidence source. Current evidence001.json and curated records/summary.json contain the correct individual401/399/399/399 counts and no incorrect aggregate1600. Incidental1600 substrings in PDB SHA256 values are hashes, not totals, and must remain untouched.

Suggested current wording: The four matching framework-specific WindowsBase suites passed401/399/399/399 rows (1598 total executions). Separately the current net10 composition passed399+1706+167=2272 rows. These are overlapping runtime compositions, not a unique-test sum.

Root may adapt imported documentation with an explicit transport-diff guard. This addendum preserves the original worker delivery READY d5e064aaa70ce5e203c90436eaab9439ad6c07646690af12eab6a3151bb18915 and curated manifest fe230adab872ed24e87e569eb54c9f96ac3b5559032510efcb2595236624bd36 unchanged.
