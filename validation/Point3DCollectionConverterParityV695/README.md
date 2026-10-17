# Point3DCollectionConverter V695 — verified scope

See [the contract and limitations](../../docs/point3d-collection-conversion.md) and [retained evidence](../../docs/validation/point3d-collection-conversion-2026-10-17/README.md).

Root verified the four-framework strict product build (V706, zero warnings/errors), all five declared public member metadata rows (V719), and the semantic comparator's whitespace-positive and three mutation-negative controls (V742). Comparison uses logical full type names rather than raw assembly identities. The shared V694 metadata source is closed to the three collection-converter types.

Two focused TUnit tests passed (V724), with whole-converter coverage 10/10 executable lines and 12/12 branches, both 100%, against the frozen V713 actor. Tests cover declared surface, discovery, capability/base fallbacks, null/wrong inputs, descriptor invocation and collection delegation. Parse/ToString self-comparisons are not independent genuine expectations. Existing split grammar and overflow behavior are not newly certified.

The unchanged genuine-reference-compiled caller and host built strictly in V709. V733 product Availability/Run exited 0/0; genuine Availability/Run exited 1/1 with availabilityEstablished=false. DirectWriteForwarder could not load api-ms-win-crt-heap-l1-1-0.dll. No genuine behavioral goldens or native parity result exist. The host retains actor/caller identities, binding paths, hashes and native failure chains.

Compiler references are Microsoft.WindowsDesktop.App.Ref 10.0.13 under `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0`; reference-inputs.sha256 preserves their identities. GenuineCaller.csproj proves the explicit PresentationCore, WindowsBase and System.Xaml references. Frozen caller/host hashes before and after execution are retained. Product sources were built in `/tmp/rpf-converters-v704`; coverage names that source root. The retained coverage source preserves the exact executable-line mapping; the current source also retains attribution and the corrected three-dimensional XML summary.

V714 focused harness compilation failed NU1008 due to explicit versions under central package management. V715 removed those versions and passed; both logs remain evidence. Documentation preparation performed no build, test or Git operation.
