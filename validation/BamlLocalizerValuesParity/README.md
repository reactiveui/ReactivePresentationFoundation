# BAML localizer value parity record

This focused validation covers the public behavior and metadata of `BamlLocalizableResource`, `ElementLocalizability`, and `BamlLocalizabilityResolver`. It supplements the product documentation in [docs/baml-localizer-values.md](../../docs/baml-localizer-values.md).

## Result

The independently frozen actual-product run is recorded in [`records/root-v35/verification.json`](records/root-v35/verification.json). It verified the built `PresentationFramework.dll` against a frozen caller and the canonical Microsoft Windows Desktop reference metadata. The exact three-file report covers 42 of 42 executable lines and 16 of 16 branches, with no filtering. The resolver's protected constructor contains two executable lines and was executed; it is included in the counts rather than treated as zero-code or not applicable.

The run includes two plain and two coverage test cases, a full canonical metadata comparison, and same-process comparisons of raw hashes in isolated assembly load contexts. The genuine Windows Desktop runtime comparison had 600 retained rows: 595 succeeded with exact raw-hash agreement. Five rows involving element/resolver paths failed because PresentationCore mixed-mode initialization requires `api-ms-win-crt-heap-l1-1-0.dll`, unavailable in the Linux environment. Those rows remain retained as failures and are not claimed as runtime-equivalent. Public Microsoft WPF v10.0.0 source is used only as supplemental guidance for those blocked cases.

The raw coverage report is expected at [`records/root-v35/coverage.cobertura.xml.gz`](records/root-v35/coverage.cobertura.xml.gz) after the root validation collector flattens it; its SHA-256 is recorded with the validation receipt. The nested report used by the run is at `records/root-v35/coverage/coverage.cobertura.xml`.

## What was checked

- Constructor defaults and explicit values, null inputs, property mutation, derived types, equality, hash behavior, and dictionary-key behavior for `BamlLocalizableResource`.
- Defaults, explicit values, mutation, derived types, and attribute reference identity for `ElementLocalizability`.
- Abstract resolver metadata, protected-constructor execution, and dispatch through a concrete implementation.
- Exact public metadata for the three types against `Microsoft.WindowsDesktop.App.Ref 10.0.13`.
- Runtime calls from the frozen caller to a single independently built product DLL. The manifest records source and binary hashes, MVIDs, runtime bindings, and restoration of originals and runner copies.

`BamlLocalizableResource` uses explicit property accessors to preserve the canonical public metadata, including the absence of `CompilerGeneratedAttribute` on those property accessors. A historical source-only preflight reported an auto-property `CompilerGeneratedAttribute` mismatch; that was a metadata-shape issue in the preflight source and is retained in the archive rather than used as runtime evidence.

## Evidence and limits

[`records/root-v35/verification.json`](records/root-v35/verification.json) is the run manifest and result. Adjacent `root-v35` records retain the plain and coverage outputs, coverage receipt, build logs, prelaunch manifest, runtime evidence, and same-process observations. Historical records are preserved for audit; compressed logs remain compressed alongside the source artifacts.

The supplemental source archive contains the public .NET WPF v10.0.0 implementation files and MIT license. Its recorded URLs and SHA-256 values are in [`records/provenance.json`](records/provenance.json); the source and license copies are retained under `records/`. The archived source is guidance only and does not convert the five CRT-blocked rows into runtime passes.

This validation concerns the three value/policy API types. It does not establish behavior for a BAML parsing or rewriting engine, nor native Windows runtime parity.
