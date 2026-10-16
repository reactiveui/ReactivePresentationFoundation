# ResourceKey parity validation

This fixture checks the abstract `System.Windows.ResourceKey` base in the RPF `PresentationFramework` assembly. It combines canonical metadata comparison, a separately compiled public subclass, a genuine managed runtime oracle, focused tests against the actual product DLL, and the shared unfiltered actual-DLL coverage gate. It does not test resource dictionary lookup or broader XAML resource loading.

## Contract and behavior

`Metadata/Program.cs` extracts the selected type's visible declarations and compares their JSON contract. The contract includes public/protected constructors, methods, properties, events and fields, exact flags and signatures, custom attributes including constructor identity and arguments, parameter names and modifiers, effective nullable state, and interfaces. For `ResourceKey`, the complete contract includes its public abstract type and `MarkupExtensionReturnType(typeof(ResourceKey))`, protected parameterless constructor, abstract getter-only `Assembly`, and virtual `ProvideValue(IServiceProvider)` override. The focused contract test independently asserts the complete declared member set and constructor-aware attribute payload.

`Genuine/Calls.cs` is compiled as a public typed caller against the WindowsDesktop 10.0.13 canonical reference assemblies. It defines a genuine public subclass whose `Assembly` getter records access. The caller invokes the inherited `ProvideValue` with a null provider and with a provider that throws from `GetService`; it reports object identity, getter access, and provider error. `Oracle.cs` can execute that unchanged caller in an isolated load context containing the official managed WindowsDesktop 10.0.12 runtime. The retained oracle output is `(True, False, )`: both calls returned the same key; the abstract getter was not read; no provider exception was observed.

`FocusedTests/Contracts.cs` has three focused tests: canonical typed behavior, the complete public/protected metadata contract, and loaded product/caller identity against an independently captured prelaunch manifest. The recorded root-v20 run passed **3/3**, with no failures or skips.

## Root-v20 evidence

The root-v20 artifacts under [`records/root-v20`](records/root-v20/) are retained as compact gzip logs/reports and JSON receipts. The metadata comparison passed for the complete contract. The shared coverage receipt identifies the full `src/RPF.PresentationFramework/ResourceKey.cs` file by source hash and reports **2/2 executable lines (100%)**, **0/0 branches (N/A)**, against the unfiltered actual DLL. This file has no reported branches, so branch percentage is not applicable.

The restoration record has `ExitCode: 0`, `restored: true`, and `manifestUnchanged: true`; it lists the restored artifact hashes. The prelaunch binding manifest pins the actor and canonical caller DLL paths, hashes, and module version IDs used for the focused checks. The run log records all three focused tests passing. The independent oracle log records the official runtime and caller locations and the behavior tuple above.

Key evidence files:

- [`resource-key-metadata-comparison.json`](records/root-v20/resource-key-metadata-comparison.json) and [`resource-key-candidate-metadata.json`](records/root-v20/resource-key-candidate-metadata.json)
- [`resource-key-run.log.gz`](records/root-v20/resource-key-run.log.gz), [`resource-key-genuine-oracle.log.gz`](records/root-v20/resource-key-genuine-oracle.log.gz)
- [`resource-key-coverage-receipt.json`](records/root-v20/resource-key-coverage-receipt.json) and [`resource-key.cobertura.xml.gz`](records/root-v20/resource-key.cobertura.xml.gz)
- [`resource-key-manifest.json`](records/root-v20/resource-key-manifest.json) and [`resource-key-restoration.json`](records/root-v20/resource-key-restoration.json)

## Provenance and limits

The provenance note at [`records/preparation-provenance.json`](records/preparation-provenance.json) discloses that `python --version` was run during preparation, invoking Python 3.12.14 to print its version. The note states that no Python script or data was passed, created, read, modified, or executed and that no product Python was involved. Validation used C#, shell, project files, and JSON orchestration. The incident is recorded here rather than omitted.

These results establish the selected abstract base's metadata and managed behavior for the tested runtime and caller. They do not establish `ComponentResourceKey` or other derived-key contracts, resource dictionary lookup, framework resource services, compiler/loader integration, native Windows/macOS behavior, or complete WPF parity.
