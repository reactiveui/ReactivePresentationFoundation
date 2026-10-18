# UI Automation provider enum validation — 2026-10-18

This packet retains actual root results, copied without rewriting. See the [contract guide](../../wpf-uiautomation-client-provider-enums.md) for member values and scope.

## Results and provenance

The raw/ directory contains the genuine reference, genuine runtime and candidate metadata extractions, comparison JSON, and stderr for each selected enum. All runtime comparisons pass. Client reference comparisons pass; the provider reference comparison is an expected failure because NavigateDirection's runtime ComVisible/Guid attributes are stripped from the reference. No attributes or owner identity were normalized. These are metadata-only inspections, not Windows runtime behavior tests.

Root's build/receipt.json and unchanged stdout/stderr record a successful strict Release build for net8.0, net9.0, net10.0 and net11.0, with zero warnings and errors. The client build uses a scoped conditional SuppressMessage for CA1711 on canonical PropertyConditionFlags; the successful raw equality demonstrates that this suppression is absent from emitted enum metadata. Candidate extraction selected the net10.0 output; cross-target raw metadata equality is not claimed.

Candidate proof fields confirm an enum-only assembly with zero PE method definitions and zero executable bodies. Client has three enum types; provider has one. Executable line and branch coverage are N/A, not measured percentages. Genuine owner assemblies contain unrelated executable types and were checked only for the selected enum's zero methods.

Each extraction records physical owner path, SHA-256, MVID, complete assembly identity and Core.Ref 10.0.13 hash. Genuine runtime bytes came from the official WindowsDesktop 10.0.13 runtime package (SHA-256 af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2). Runtime owners were physically copied to /tmp/genuine-enum-owners-v3146, not inferred from source directory names. Reference owners came from Microsoft.WindowsDesktop.App.Ref/10.0.13. The data-only gate source and its instructions are retained in metadata-gate/; root operated /tmp/enum-metadata-gate-v3158/bin/EnumMetadataGate/release/EnumMetadataGate.dll. This documentation agent performed no builds, managed execution, tests, or Git operations.

## Source and boundaries

product/ snapshots the current live owner project, declarations, notices and licenses. authority/ retains complete upstream source/reference files and MIT license from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d. The original archive SHA-256 is 468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac; recovery records are retained in provenance/. Source files reside under src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient or UIAutomationProvider in that archive. SHA256SUMS records the retained packet bytes; .gitattributes preserves raw bytes and upstream whitespace.

This establishes four enum declarations across the two packets only. No SDK 27-owner registration has been applied in this evidence set. No backend, provider operation, Windows execution, caller, package, or consumer capability is claimed. Future interfaces are excluded. Product copies are evidence snapshots, not additional implementation files.

## Later SDK integration

The [common SDK/package admission record](../enum-sdk-admission-2026-10-18/README.md) tracks later 27-package source registration, actual SDK selection tests and actual 18-case package/admission results and actual 46 typed bindings and passing changed-scope coverage. Earlier pending statements describe this metadata packet's boundary. This cross-link adds no passing metadata result or runtime behavior claim; original raw comparison failures remain unchanged.
