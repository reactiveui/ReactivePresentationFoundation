# Current-value acceptance boundaries

This closes the callback-failure hole in source-preserving `SetCurrentValue`. An accepted current value remains owned until a replacing source actually writes its raw assignment. The implementation changes only the WindowsBase dependency-property pipeline and its private current-value helper; the public API, ordinary dependency-object fields and publication record size remain unchanged.

The actual baseline was built normally from `9c85b1cfa048c4b6d47df075863f57aaa4862e2a` plus the approved prior P1 dependency overlay. Before that overlay, all 522 supplied producer hashes and 18 root003 products matched. The before and after closures each contain coherent, guarded products. Earlier P1 and installed-expression proofs remain immutable historical records; this record is authoritative for failure boundaries.

The same physical canonical source compiles strictly against WPF reference assemblies and the RPF SDK. Those unchanged binaries reproduce and resolve two failures:

- A nested local assignment whose noncaching framework resource lookup throws leaves raw `1` and cached effective `2`. A later coercion previously fell back to `1`; it now retains current `2`.
- An installed local binding transfers `30` over raw `10` and current `20`. If expression coercion throws, raw `10` survives and a later coercion now retains current `20`.

Actual template-layer tests use RPF's existing `SetTemplateBinding` helper. They are separate from canonical paired callers because `FrameworkElementFactory` and `ControlTemplate.VisualTree` remain absent. The test matrix also covers all seven raw assignment layers, validation rejection, publication entry and ordinary payload equality failures, pure preparation with reentrant reads, newer current requests, pending reservations, hidden lower layers, and the existing raw-only `UnsetValue` acceptance policy. Retained P1 tests exercise thread affinity, freezing, cloning and release of superseded values.

The [generated evidence](evidence.json) contains exact test counts, individual before/after observations, allocation measurements, source/product guards and public metadata comparisons. The [API layout comparison](api-layout.json) verifies all 476 existing public/protected declarations and 12 dependency-object fields remain unchanged.

The final unchanged actors pass **240 WindowsBase**, **1,511 presentation**, **1,488 retained presentation**, and **159 Skia** tests with no skips. Against the before closure, the same new actors reproduce seven raw-assignment and six expression failure cases. Seven additional controls confirm that coercion failure after an accepted raw write preserves the newly accepted raw source rather than restoring the previous modifier. Fresh SDK callers also compile strictly and reproduce the frozen passing caller observations.

An older sealing-era presentation actor expects application publication during construction. Its eleven application-policy failures reproduce identically against both closures and are kept as an explicit test-epoch mismatch. The retained gate above uses the source-compatible root003 actor; the current source assertions are preserved.

Linux/.NET 10 allocation controls retain construction at **120 B**, warmed reads at **0 B**, and warmed current replacement at **56 B**. First-modifier measurements report promotion at 0, 1, 16 and 256 raw locals; process-first observations include initialization costs. `ValuePublication` stays **80 B** and the source stamp stays **24 B**. Timing samples are diagnostic and do not establish a speedup.

Genuine WPF reference callers execute against RPF on Linux here. Windows and macOS execution, binding admission before expression installation, binding `ReadLocalValue` projection, the broader ordinary-refresh authority fence and `InvalidateProperty` remain separate work. These tests do not assert unobserved native WPF failure policies.
