# CharacterMetrics final source and actual-receipt review v2571

PASS for the final product source and the inspected actual-product net10.0 evidence. No product-source blocker found. Final integrated main-test strict build v2573 also passes (exit 0, no timeout, zero warnings/errors, 96.65 seconds). Its focused run, additional targets and final sealed archive remain separate gates. No managed program, authored script, build, test, Git operation, seal or live main write was executed by this reviewer. Read `/workspace/scratch/rpf-agent-rules-v2322.md`; used ordinary shell inspection, diff, jq and sha256sum only.

## Final source

Independently read the complete final main CharacterMetrics implementation and resource helper, main tests, pinned canonical CharacterMetrics and the two reachable CompositeFontParser validation helpers; compared final implementation with the previously reviewed v2491 proposal. The v2532 product changes are mechanically equivalent: chained/discarded StringBuilder append results, an early return for zero optional values, and the negated vertical-advance condition with an early return. The vertical test deliberately uses `!(advance < 0)`, preserving the original predicate rather than substituting a different floating-point comparison.

The parser retains ASCII-space-only scanning/trimming, invariant AllowDecimalPoint|AllowLeadingSign, parse-before-validation ordering, required-empty/missing and seventh-field/excess-field precedence. Constructor null throws ArgumentNullException with `metrics`; setter null reaches the canonical NullReferenceException. Validation retains width/height/baseline/left/right/top/bottom ordering, NaN rejection, positive/signed 100-em clamps, negative required-value rejection, and horizontal then vertical advance checks after clamping. No instance field is assigned before every check succeeds. Serialization preserves optional zero omission and mandatory signed zero. Equality includes derived instances and six exact values but omits baseline; unchecked hash uses all seven values, 300 conversion and 101 accumulation, preserving the canonical equality/hash inconsistency.

The public surface remains unsealed/concrete and oblivious nullable, with the canonical names and members. Independent sorted raw `.contract` diff between `/tmp/character-metrics-v2549-candidate.json` and `/tmp/character-metrics-genuine-v2456/CharacterMetrics.json` is empty, including attributes, flags, parameter names, nullability, return information and virtual slots. The comparison receipt records raw equality plus 470 rejected leaf mutations and 234 rejected cardinality mutations. The pinned genuine PresentationCore DLL hashes to the oracle's `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31`.

All 14 main resx files are byte-identical to v2491 and the retained actual source cohort. Independently extracted and diffed all 91 XLF target key/value pairs and seven neutral values against pinned originals; all match. Resources have seven entries per culture, 98 total. The helper uses CurrentUICulture lookup and CurrentCulture formatting. The executed fixture checks direct non-fallback resource sets plus emitted diagnostics for all seven keys in all 14 cultures; neutral/French literal tests provide additional independent assertions. Resource data has no executable coverage denominator.

## Actual actor, coverage and restoration

Main, producer, retained actor sources, PDB source rows and coverage receipt agree exactly:

- CharacterMetrics.cs: `93183fb019ff0ccb21b39f8df705dda01d2615fc91234a395f7415511e782d5b`.
- CharacterMetricsResources.cs: `7393485172ea978d831f6d0af83c29c2118ce2d4f59f55c3f79b18abb25e5f81`.

The actual actor `/tmp/recovery-v2543-actor` PresentationCore DLL and its executed/restored fixture copy both hash to `584d9daee5fbd73d0621ca65ce9f11692e5b2ba1961e4645424d4ca4270663a8`; both PDBs hash to `1b7a52bb1260a825c905398b80e6a4a028d1dd8482e5b98a3f59d784a30c2863`. These match the six-module PDB identity receipt, which verifies 1,161 logical source rows. The two CharacterMetrics PDB rows name the same original producer paths present in Cobertura and retain matching source bytes. This binds measured code to the actual product rather than a substitute declaration.

Inspected v2535 strict build and v2544 fixture build receipts and stdout: both exit 0 with zero warnings/errors. Inspected v2547 plain, v2550 covered and v2553 restored closure receipts and stdout: respectively 9/9, 8/8 and 1/1 passed, zero failed/skipped. Fixture project references actual actor DLLs and compiles only test/closure code. Its closure check validates physical manifest entries and exact loaded paths/hashes. Covered run selects eight behavior methods; closure runs separately after restoring instrumentation.

Cobertura SHA-256 independently matches `58afa1ea589d1b22801b50bb0e8ce2267bd194adb39cf4cbb38722b5f1db7731`. The two whole source files (`ranges=null`) contain 116/116 and 9/9 covered executable lines; implementation branches 54/54 and helper branches 0/0 N/A. Total 125/125 lines and 54/54 branches, 100% each. Raw XML classes also report line-rate=1 and branch-rate=1. This is whole selected-file coverage, not whole-assembly coverage; the raw assembly aggregate is much lower and is not represented as 100%.

The before-instrumentation manifest and restoration log each contain 159 entries. Independently reran read-only `sha256sum -c` against the restored fixture: all 159 pass. The final actor log contains 43 successful hash entries, including 26 satellites. No evidence from the separate foundation actor was used for CharacterMetrics acceptance.

## Caller and controls

Inspected genuine-reference build v2540 receipt/log (exit 0, zero warnings/errors), caller project/host source and actual replay v2548 receipt/result. Frozen caller hash independently matches `65936caf489dfdec7339432d79abd25405b9c86bb66c83cec37de8bfe9772772`. Replay returns exactly 140 checks, with dispatchExecuted=true and guardOnly=false, against the above actual actor. The host seals every required physical candidate input before constructing its load context, validates manifest bytes against frozen pins, checks loaded locations/identities/hashes and verifies closure after dispatch. This is a genuine-SDK-compiled consumer executed on RPF; it is not Microsoft WPF runtime execution.

Read every v2551 control log and the runner source. Positive guard receipt passes all eight required physical inputs without behavioral dispatch. All 15 negatives reject for the intended reasons: eight individually missing DLLs fail physical file reads; duplicate, unknown ninth, missing entry, malformed/corrupt hash and path-bearing manifest changes fail exact sealed-manifest comparison; truncated WindowsBase fails the sealed hash. These results demonstrate early closure rejection, not execution of all deeper manifest-parser validation branches.

## Main-test and documentation boundary

The final main test file differs from the executed v2493 fixture only by replacing empty-string literals with string.Empty, inlining an equivalent six-index array, and naming its 3/4/5/6 constants. Assertions, values and eight behaviors are unchanged. This source equivalence does not turn the unchanged private-fixture receipt into execution of the later main-test file.

v2558 and v2566 are historical failed main-test strict builds (eight and four style diagnostics respectively); v2566 receipt exits 1. The four final named constants resolve its SST1471 diagnostics: independently inspected v2573 receipt and stdout confirm exit 0, no timeout, zero warnings/errors, 96.65 seconds. Do not claim v2566 PASS or final main-project execution without the later receipts.

Private proposed documentation correctly bounds Windows/native integration, coverage scope, frozen consumer replay and pending target/archive gates. Its dated README still says test source is unchanged from v2491 and v2566 remains pending. Root was notified to update those historical statements for the final main-test revision and later v2573 outcome. Final public archive and fresh extraction have not been supplied for this review and are not accepted here.
