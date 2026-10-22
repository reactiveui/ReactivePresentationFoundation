# PointCollection parameter validation — 22 October 2026

The scoped declared-accessible comparison against genuine WPF 10.0.13 now has zero
missing/extra rows. Before correction, eleven mismatched parameter names produced
eleven missing/extra pairs. The ordinary caller embedded in the adjacent C# auditor
uses six public named-argument methods. It previously failed against RPF with six
CS1739 diagnostics while compiling against WPF; it now compiles against both.

The before report uses a preserved RPF output from local commit abaa71d3, before
these PointCollection changes; the hashes identify both compared PresentationCore
outputs. Build the auditor outside repository imports and use the argument
conventions in the [text-run receipt](../text-run-contracts-2026-10-22/README.md).
This comparison excludes most custom attributes, recursive annotations, assembly
identity and runtime behavior.

All 100 selected Linux net10.0 geometry/drawing cases pass without failures/skips,
including two new tests for executing named calls and inspecting protected/explicit
parameter metadata. Product assemblies build successfully; the final tests-only
build with BuildProjectReferences=false has zero warnings/errors.

Initial logs retain the actual analyzer findings: canonical names conflict with
base/interface naming rules; pragma suppression style was rejected; a test LINQ
call was rejected. The final code uses member-scoped SuppressMessage attributes
only for CA1725/SST1318 compatibility conflicts and direct indexed access in the
test. Unrelated analyzers remain enabled. Logs and counts accompany this receipt.

See [behavior and suppression rationale](../../point-collection-parameters.md).
This is not complete PointCollection/geometry certification and does not execute
native WPF on Windows or certify macOS behavior.
