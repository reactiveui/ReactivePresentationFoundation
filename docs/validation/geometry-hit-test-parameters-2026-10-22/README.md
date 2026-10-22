# Geometry hit-test parameters validation — 22 October 2026

The public GeometryHitTestParameters contract now provides null validation,
independent path conversion, matrix-transform normalization and lazy frozen
snapshot caching. It neither retains nor freezes the original geometry. No new
analyzer suppression is required. The full product/test build has zero warnings
or errors.

All 62 selected Linux net10.0 geometry/drawing cases pass without failures/skips.
Six new cases check null argument naming, deep source mutation independence,
cached snapshot identity, matrix normalization, line coordinates, stream cubic
preservation, frozen cross-thread reads and public/nullable metadata. Existing
geometry result, primitive, operation, conversion and drawing tests also pass.
Raw logs and the count summary accompany this receipt.

The declaration comparison for the new class and the existing HitTestParameters
and PointHitTestParameters types has no missing/extra rows. This checks declared
accessible signatures/flags/hierarchy and parameter names/defaults; most custom
attributes, recursive annotations and full-type certification remain outside
scope. Adjacent C# audit/host sources follow the reproduction argument conventions
in the earlier [text-run receipt](../text-run-contracts-2026-10-22/README.md).

An unchanged library compiled against genuine WPF 10.0.13 references constructs
the new parameters around a transformed line, then checks local path endpoints,
transform, frozen state and cached object identity through canonical methods.
The runtime host verifies PresentationCore and WindowsBase identities with explicit
RPF dependency loading in an isolated context. The emitted DLL hash is recorded.
This proves the selected dependency slice; it does not certify default-host
deployment or arbitrary prebuilt WPF libraries.

VisualTreeHelper geometry traversal and geometry HitTestCore hooks remain absent;
non-point queries continue to fail explicitly. Some primitive and combined
path conversion retains its existing approximation limitations. This is a
parameter snapshot foundation, not a completed geometry hit-query engine or
100% WPF parity. See [contract and remaining work](../../geometry-hit-test-parameters.md).
