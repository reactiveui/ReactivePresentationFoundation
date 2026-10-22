# Poly-segment default validation — 22 October 2026

The complete Linux net10.0 product/presentation-test build succeeds with zero
warnings/errors. All 98 selected geometry/drawing cases pass without failures or
skips. Three parameterized cases exercise each poly-segment's frozen metadata
prototype, independent mutable owner defaults, unset local values, promotion on
mutation, notification, clearing, clone isolation and explicit-null cloning.
Raw logs and counts accompany this receipt.

Initial builds caught unnecessary test casts and product formatting/member-order
issues. Those are corrected without suppressions; initial logs are retained along
with the final clean build. All registrations now use one internal frozen empty
PointCollection prototype through the existing Freezable default pipeline.

The three poly-segment types have zero missing/extra declared accessible rows
against genuine WPF 10.0.13. The expanded report also records eleven existing
PointCollection parameter-name mismatches as eleven missing/extra pairs. This
section does not claim those declarations match. The internal prototype adds no
public member. Most attributes and recursive annotations remain outside scope.
The adjacent C# auditor follows the argument conventions from the
[text-run receipt](../text-run-contracts-2026-10-22/README.md); its inherited ordinary
caller is not a poly-segment runtime proof.

See [behavior and pinned sources](../../poly-segment-defaults.md). These tests run
RPF on Linux; complete Windows/macOS behavior, nullable declarations and general
geometry equivalence remain unverified.
