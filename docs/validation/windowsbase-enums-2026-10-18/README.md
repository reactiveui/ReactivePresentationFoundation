# WindowsBase enum validation — 2026-10-18

This record covers only the six accepted `RPF.WindowsBase` enums listed in `wpf-enum-contracts.md`.

## Results

- Strict root `net10.0` main build: passed, 0 warnings, 0 errors, 149.046 seconds. Receipt and complete logs are retained as `main-build-*`.
- Metadata gate: `metadata-gate/Program.cs` and its retained project were built successfully with warnings as errors. Its build receipt and logs are retained.
- Full raw metadata: for each of the six enum types, candidate, pinned reference, and runtime assemblies were extracted. Candidate-to-reference and candidate-to-runtime comparisons both passed for each type: 12/12 exact raw JSON comparisons. All fields, constants, attributes, and owning assembly identity were included; no attribute or identity normalization was applied. Per-type extraction and comparison outputs and receipts are retained under `metadata/`.
- Candidate declaration shape: each enum has zero declared methods and zero executable bodies. Executable line and branch coverage denominators are therefore zero (N/A); this does not claim 100% test coverage. No Windows behavior was exercised or inferred from the runtime metadata comparison.
- Source review: the independent review is retained as `source-review/REVIEW.md` with its reviewed product-file map.

## Reference identity and ownership

The pinned Windows Desktop reference is `WindowsBase.dll` from package 10.0.13 (assembly version 10.0.0.0), SHA-256 `f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c`, MVID `0210c10e-3f40-4433-a8ae-b9ef829db0cb`. The gate used the explicitly pinned owner and the verified .NET Core reference package, including a WindowsBase facade override only. Source and raw metadata evidence are kept distinct.

## Original source provenance

The six unmodified WPF source excerpts and `LICENSE.TXT` are in `source/`. They are from .NET Foundation WPF commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, under the retained MIT license. `SHA256SUMS` records hashes for every retained source and license file. Candidate source is not substituted for the original upstream source.
