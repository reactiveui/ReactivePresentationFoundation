# Path conversion nullability validation — 22 October 2026

CreateFromGeometry now emits WPF's nullable-oblivious top-level return and geometry
parameter contract. Only this method's annotation context changes; warning analysis
and neighboring APIs retain their existing settings. Conversion behavior and
null-to-null handling are unchanged. No analyzer suppression is introduced.

Before the change, Roslyn reported NotAnnotated/NotAnnotated for RPF versus
None/None for genuine WPF 10.0.13 metadata; the earlier observation is preserved
in before-annotations.txt. The new nullable-caller.json reports None/None for both.
A nullable-enabled caller passing a null literal and a Geometry? variable compiles
against each reference set with warnings treated as errors and zero diagnostics.
SourceAudit.cs and its project reproduce the check outside repository imports,
using framework, candidate-list and WPF-reference-list argument conventions from
the [earlier receipt](../text-run-contracts-2026-10-22/README.md).

All 76 selected Linux net10.0 geometry/drawing cases pass without failures/skips,
including the new runtime NullabilityInfoContext test for both ReadState values,
canonical parameter naming and null behavior. The prior 75-case geometry gate also
passes. The full product/test build has zero warnings/errors. Raw logs and count
summary accompany this receipt. The preceding ellipse section's 17 native cases
remain its independent rendering validation; no rendering code changes here.

This is a semantic annotation check for one method. It does not compare raw
custom-attribute bytes, recursive annotations or unrelated PathGeometry members,
and does not certify complete geometry behavior, native Windows/macOS output or
100% WPF parity.
