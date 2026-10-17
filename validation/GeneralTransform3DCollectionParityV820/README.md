# GeneralTransform3DCollection validation

`Metadata` compares the genuine reference collection and nested enumerator with an isolated product actor. `GenuineCaller` compiles a caller against genuine reference assemblies; `CallerHost` supports replay with product or genuine files. `FocusedTests` exercises product collection behavior, including per-slot clone independence, dependency-property aliases/cycles, frozen child reuse, events, enumeration and frozen access. `Guidance` retains the upstream generated collection source with its MIT license.

Run commands are in [recipe.txt](recipe.txt). The root coordinator owns execution. Supply an immutable isolated `CandidateDir`; preserve its hashes and raw process output. Genuine collection behavior requires a working Windows native WPF runtime. A product caller replay or source-guided assertion alone is not a genuine behavioral golden.

The accepted 2026-10-17 run is V896: 12 tests passed, child process exit 0, collection coverage 155/155 lines and 38/38 branches; new internal graph-boundary changed ranges cover 25/25 executable lines and 10/10 branches. The existing freeze graph rejects forward cycles. The tests explicitly verify that limitation and subsequent acyclic success.

See [the evidence record](../../docs/validation/general-transform3d-collection-2026-10-17/README.md) for raw inputs, build results, failed history and scope limits.

Final supplements retain an unchanged genuine-reference-compiled caller replay against the product actor on .NET 10.0.13 (exit 0), plus a successful actor hash verification afterward. Full metadata controls accepted whitespace-only formatting and rejected member-flag, type and extra-protected-member mutations; raw mutated JSON and C# child-process receipts preserve the expected 0/1 exit results. These controls validate comparator sensitivity and the exercised product caller path, without supplying native genuine behavioral results.
