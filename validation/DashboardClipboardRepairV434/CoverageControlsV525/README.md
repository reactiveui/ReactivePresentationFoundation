# Coverage gate negative controls V525

Source-only control runner. It invokes an already built Gate DLL or executable; it does not rebuild the gate, execute Rust tests, recollect profiles, or overwrite retained reports. Compile this file with the repository’s standard strict analyzer checks using .NET 10 file-based application support, then invoke the resulting program with:

```
SOURCE_ROOT ORIGINAL_RECEIPT BUILT_GATE NEW_OUTPUT_DIRECTORY
```

The output directory must not exist. Each file uses exclusive creation. The original receipt, both raw reports, and all eight receipt source inputs are hashed before and after each gate invocation and again on exit. Report and receipt copies are retained beside individual process logs for review.

Nine mutation groups assert a nonzero gate exit and the intended diagnostic: incorrect report SHA256; duplicate DA; duplicate BRDA; missing final LCOV terminator; inconsistent positive physical DA count with unchanged covered totals; JSON file summary mismatch; consistently removed clipboard context record with repaired inventory and aggregate summaries; mergedRuns=2; and consistent zero execution counts across LCOV, JSON segments, file/function branches, regions, file/full/receipt summaries. The last group preserves all mapping denominators and is expected to reach the actual aggregate 98% product threshold. It exercises zero line and branch coverage together; there are nine groups, not ten independently isolated threshold controls.

Only copied report paths/hashes and the deliberate control fields change. The context-removal group also repairs file inventory pins and totals so that missing-context validation is reached. The threshold group repairs counts in both report representations so it must pass physical mapping and summary checks before rejection. No passing provenance or runtime validation is claimed by this source-only addition; execution and compilation remain for the parent workflow after its positive gate run. Original full raw records remain immutable.
