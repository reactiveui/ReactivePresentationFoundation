# Content metadata attribute validation

This C# harness validates `AssemblyAssociatedContentFileAttribute`, `ThemeInfoAttribute`, and `TextElementEditingBehaviorAttribute`. `Genuine/Caller.cs` compiles against genuine Windows Desktop 10.0.13 reference assemblies. The focused test invokes that precompiled caller against actual product `PresentationCore` and `PresentationFramework` assemblies under the isolated .NET 10.0.13 runtime. Reference assemblies are metadata/compiler inputs, never execution candidates.

The caller covers null/empty/raw path retention, undefined enum arguments, default and mutable editing flags, exact attribute usage, inherited/overridden class declarations, assembly declarations, read-only properties, and oblivious string nullability. `FocusedTests/Contracts.cs` contains one focused test. SourceCore/SourceFramework are development scaffolding and do not substitute for the actual-assembly acceptance run.

`Metadata/FullMetadata.cs` is the generic MetadataLoadContext extractor/comparator. It accepts arbitrary type names; the original PE reader in `Metadata/Program.cs` independently targets the three attributes. Full extraction captures declared public/protected metadata and effective nullability. Comparison reports raw and normalized equality and rejects every scalar-leaf mutation. Only nullable encoding attributes are normalized; their effective meaning remains in the contract.

See the retained [evidence dossier](../../docs/validation/content-metadata-attributes-2026-10-17/README.md) for exact observed outcomes, binary identities, raw contracts, receipts, and source snapshots. No native Windows behavior or whole-framework parity is asserted.

Final acceptance uses the v966 actual product actor and the v973 focused caller run (one pass, child exit 0). Final full metadata remains raw-equal for each type. Coverage is 14/14 lines, with 0/0 branches explicitly N/A. The dossier includes four strict target build logs, DLL/PDB and 1,001 source-check identities, and three rejected tamper controls. Actor proof is tied to producer source hashes; later upstream build/SDK changes do not make it an exact-current-HEAD binary claim.
