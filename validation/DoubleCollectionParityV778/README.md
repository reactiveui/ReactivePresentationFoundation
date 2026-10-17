# DoubleCollection validation harness

The captured 2026-10-17 results and their limitations are indexed in the
[dated dossier](../../docs/validation/double-collection-2026-10-17/README.md).
This harness tests the collection, converter, serializer and nested enumerator;
its assertions use retained official WPF source as guidance. Native WPF behavior
was unavailable on the captured Linux host.

## Reproduction outline (not executed by this documentation update)

Use fresh external build/output directories and a frozen actor closure. Preserve
SHA256 inventories before and after. Build `GenuineCaller` strictly against the
WindowsDesktop 10.0.13 reference pack, and build `Metadata` with its configured
MetadataLoadContext dependency. Run Metadata once against genuine reference
PresentationCore and once against the actual product, then invoke its `compare`
mode with the two JSON paths. Comparison parses JSON and compares `contract`;
property formatting and the source envelope are not declaration identity.

Build `FocusedTests` with `CandidateDir` pointing at the frozen actor. Its final
project explicitly references actor `System.Xaml`; the first historical focused
build omitted that reference and failed. Run the complete six-test collection
with Microsoft.Testing.Extensions.CodeCoverage, then run the
`validation/ChangedCodeCoverage` gate against all three whole product files,
without changed-line filters. Preserve the raw Cobertura and gate receipts.

For invocation of the unchanged genuine-reference-compiled caller use the
[isolated shared host](../CollectionActorHostV796/README.md), with the same caller
for both product and genuine origins. The old local CallerHost and `recipe.txt`
are historical preparation material. In particular, the old recipe's mention
of an `RPF.System.Xaml` carrier is stale; use the actual actor manifest. A host
exit or native initialization failure is not an API golden.

The dossier retains the successful strict builds, original failures, source
snapshots and exact runtime receipts. Reproduction needs the original actor,
caller, SDKs, packages and native dependencies; the compact capsule contains no
binaries and cannot execute on its own. Commands above are instructions, not a
claim that this documentation task re-ran validation.
