# Binding inspection evidence — 2026-10-17

This capsule freezes `GetBinding` and `IsDataBound` evidence from `/tmp/rpf-binding-v687`. User behavior is described in [binding inspection](../../binding-inspection.md), with caller structure in the [fixture README](../../../validation/BindingInspectionParityV682/README.md).

Accepted receipts:

- `logs/rpf-binding-v690-build.log.gz`: Release net10 product build, zero warnings/errors.
- `logs/binding-v700-Genuine-build.log.gz`: strict genuine-reference caller build against official Microsoft WindowsDesktop 10.0.13; `receipts/genuine-resolved-references.txt` records actual compiler reference paths.
- `logs/collection.log.gz`: five portable tests passed, zero failed/skipped.
- `receipts/changed-code-coverage.json` and `logs/gate.log.gz`: six of six reported executable added lines covered (100%), at a 98% threshold. No branches were emitted for those lines (0/0); no branch percentage is claimed. `receipts/coverage.cobertura.xml.gz` is the raw report; its decompressed SHA-256 is recorded by the gate.
- `receipts/metadata.json`: selected public names, flags and parameter shapes passed. Raw owners are separately reported: Microsoft `WindowsBase` and RPF `RPF.WindowsBase` differ. This is not strict physical assembly identity parity.

`source/BindingOperations.cs` and `source/fixture/` retain the implementation and caller/metadata/test projects. `actors/` retains the exact net10 product DLL/PDB and genuine caller DLL/PDB, compressed without changing their decompressed bytes. Paths inside reports refer to the original isolated run. These artifacts preserve evidence; the capsule is not a complete standalone runtime or reference-pack distribution.

The initial `rpf-binding-v688-build.log.gz` failed because a `TargetFrameworks` override drove a generator to net8. The initial `binding-v698-focused-build.log.gz` failed on ambiguous `PropertyMetadata`; the caller was subsequently qualified and rebuilt. Both logs are failed history, not passing receipts or acceptance waivers.

The subsequent Release build passes all four target frameworks with zero warnings/errors; `logs/binding-v703-four-tfm-build.log.gz` retains that result. The physical-reference source SDK caller also builds with zero warnings/errors (`logs/binding-v718-source-sdk-build.log.gz`); implicit SDK package selection is outside that fixture. Native WPF was not executed; native exception ordering/behavior remain unverified. The portable caller covers supported OneTime/OneWay queries, authored identity, set/replacement/clear/current value, nulls and physical foreign-thread assertions. It does not establish complete BindingOperations parity or expand aggregate bindings. Compiled `{TemplateBinding}` provenance remains a separate limitation: the existing compiler lowers it to a synthetic Binding that queries can expose as bound.

`SHA256SUMS` inventories all retained files except itself. Verify with `sha256sum -c SHA256SUMS` from this directory. Decompress individual artifacts with `gzip -dc`.
