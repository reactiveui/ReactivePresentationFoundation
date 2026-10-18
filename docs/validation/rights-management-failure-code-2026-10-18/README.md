# RightsManagementFailureCode validation — 18 October 2026

## Scope and actual results

This dossier covers `System.Security.RightsManagement.RightsManagementFailureCode`, a public Int32 enum with 94 literal members owned by `WindowsBase` and supplied by `RPF.WindowsBase`. It retains root-produced evidence; the documentation author performed only file inspection and copying.

| Check | Actual result | Retained evidence |
| --- | --- | --- |
| Release owner build, net10.0 | PASS; exit 0; 0 warnings, 0 errors; 17.717 seconds receipt elapsed | [Receipt](build/receipt.json), [stdout](build/stdout.log), [stderr](build/stderr.log) |
| Enum versus genuine WPF 10.0.13 reference | PASS; complete contract equality | [Comparison](metadata/reference-comparison.json) |
| Enum versus genuine WPF 10.0.13 runtime | PASS; complete contract equality | [Comparison](metadata/runtime-comparison.json) |
| Executable coverage for this declaration | N/A: 0 declared methods and 0 executable bodies | [Candidate proof](metadata/candidate.json) |

The build receipt retains the exact command and tool hash. This evidence is a strict net10.0 build, not a four-target-framework build. Build stdout reports 17.07 seconds; the receipt measures total process elapsed time. Candidate owner SHA-256: `f0a0982e6b35fbe374f2b15d6f46d0874ec8e28e94f580eb82af56428a8552ab`.

## Exact comparison evidence

Five unmodified JSON files retain the [candidate](metadata/candidate.json), genuine [reference](metadata/reference.json), genuine [runtime](metadata/runtime.json), and both comparison results. Both comparison records report `passed: true` and `rawEqual: true`. They compare the entire `contract` object without normalization: owner identity and key/token, type flags, underlying/base types, interfaces, attributes and raw blobs, field flags/types/modifiers, and constant types/blobs. Provenance and proof remain separate from that comparison.

Genuine reference owner SHA-256: `f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c`. Genuine runtime owner SHA-256: `1569eafc8370e8f6ad29087beda0430ec04c08a339862341e20daedf9632a6ae`. Each extraction records its input path, hash, MVID, and pinned Core.Ref package identity.

The [gate source](tool/Program.cs), [project](tool/EnumMetadataGate.csproj), and [interface notes](tool/README.md) are retained. The notes' enum-only candidate suggestion does not apply to this existing owner: actual extractions use `enumOnlyAssembly: false`. The candidate owner has 1,484 method definitions and 1,353 executable bodies belonging to other declarations. The selected enum has zero methods and bodies; its 95 PE fields comprise 94 literal members and the enum backing field. Executable line and branch denominators for this declaration are zero, so coverage is N/A.

Extraction inspects PE metadata using MetadataLoadContext with SHA-pinned owner bytes and verified Microsoft.NETCore.App.Ref 10.0.13 bytes. It does not execute owner code or instantiate attributes. Inspecting a runtime DLL does not constitute a runtime behavior test.

## Source provenance and licensing

The [unmodified original source](original/RightsManagementFailureCode.cs) comes from dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, path `src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Security/RightsManagement/RightsManagementFailureCode.cs`. The [full .NET Foundation MIT license](original/DOTNET-WPF-LICENSE.txt) is retained alongside it.

The [product snapshot](product/RightsManagementFailureCode.cs) retains the live declaration, including repository and upstream license notices, file-scoped namespace, XML summaries, canonical declaration order, and original value expressions. Its scoped `RCS1154` suppression preserves upstream member order; the conditional analysis attribute is not emitted, as the exact metadata evidence confirms. The default Int32 underlying type is verified in emitted metadata.

[SHA256SUMS](SHA256SUMS) records every retained evidence file and snapshot. Original source whitespace is preserved by the local `.gitattributes`. These hashes identify retained inputs and outputs; no reproducible artifact-equality claim is made.

## Limits

The results validate this enum contract and net10.0 compilation of its owner. They do not validate a rights-management service, native DRM backend, licensing operations, or Windows behavior. No executable coverage run, signing validation, packaging, publication, or whole-owner API-completeness claim follows from this dossier.
