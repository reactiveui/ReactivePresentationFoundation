# Release predicate review v3269

The actual report records 35/36 branches (97.2222%) on `IsCanonicalManagedPayload`, line 378. Condition 8 alone is 50%; all other 17 conditions are 100%. All three executable method lines are covered. The separate gate correctly fails its unchanged 98% threshold.

The source calls the instance `name.StartsWith("RPF.", StringComparison.Ordinal)` before evaluating its string-pattern alternatives. A null input therefore throws before the pattern dispatch. Any null arm introduced by the compiler for that dispatch is unreachable. The coverage condition ordinal alone does not identify its IL instruction; the exact identification of condition 8 as the null arm remains unconfirmed without an IL dump. No native IL disassembler was available; no managed programs, builds, tests, or Git commands were run.

`Release.cs.patch` replaces only the seven string constant alternatives with instance `Equals(..., StringComparison.Ordinal)` calls. This preserves the same seven exact case-sensitive ordinal names, RPF prefix admission, short-circuit order, and null throwing at the first StartsWith call. It avoids compiler-generated string-switch dispatch and makes the source decisions directly auditable. The existing canonical positives plus an unrelated/empty negative exercise the intended decisions. Retain mutation negatives and add a null-throws assertion if absent. This is a behavior-preserving simplification, not evidence that the old method reaches 98%.

Root must rebuild the real Release actor, rerun the existing predicate tests and coverage, and require the unchanged 98% gate over the complete changed method (new lines 378–385) plus existing catalog ranges. Do not omit or relabel any uncovered branches. No coverage percentage is predicted or claimed for the unbuilt proposal.

Read inputs:

- `/workspace/ReactivePresentationFoundation/tools/Release.cs`: SHA-256 `9980b09c1fad98f4fa092146480250f655d9135da1c75184afd4c8a90ec7a6d1`.
- `/tmp/uia-admission-tools-v3228/bin/Release/release/Release.dll`: SHA-256 `c5110e21a95e10fafb4776296b81099fff3c0b1491644b0bcb3ef13917b06041`.
- `/tmp/uia-admission-coverage-v3263/coverage.cobertura.xml`: SHA-256 `763537fb09d3344d8cbfbb3a1641028c3ece2a24475874fb4beec0c813223b86`.
- `/workspace/scratch/uia-admission-coverage-v3263/release-result.json`: actual aggregate changed-line result 13/13 lines, 35/36 branches, failed.

Ready for root review/application and actual measurement. Live source unchanged.
