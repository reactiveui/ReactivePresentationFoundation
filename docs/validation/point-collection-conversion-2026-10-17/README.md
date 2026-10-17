# Point collection conversion evidence — 2026-10-17

Status: selected metadata contract PASS; focused product checks PASS; native behavioral parity HOLD.

This bounded snapshot preserves root's verified evidence. No build or test was rerun while assembling these documents. Paths in logs refer to the original execution locations; they are provenance, not portable replay instructions.

- `logs/`: strict four-target product build, caller build, initial NU1008 focused-build failure and corrected central-version build, v742 metadata-helper build, focused run, whole-converter coverage gate, actor before/after hash evidence.
- `metadata/`: v719 canonical and actual five-row declared public metadata and XML extracts, v742 semantic comparisons, whitespace-positive and name/flags/parameter-negative controls. `controls.tsv` also records the other converters checked by the shared helper; only PointCollection files are included here. The generic helper source snapshot is v742; raw extraction data remains the earlier v719 data, unchanged by that helper update.
- `coverage/`: raw compressed Cobertura report and raw TUnit results. The gate reports 10/10 executable lines and 12/12 branches, both 100%, for the complete converter file. This denominator contains no separately instrumented implicit-constructor line.
- `replay/`: raw unchanged-caller product and genuine envelopes, stderr, input hashes and after-check. Shared `exits.tsv` includes other converters for context. PointCollection product Availability/Run exited 0; genuine Availability/Run exited 1. The recursive genuine error ends in a missing `api-ms-win-crt-heap-l1-1-0.dll` while loading DirectWriteForwarder. Failure is an environment result, not a semantic golden.
- `sources/`: converter and discovery-attribute collection snapshots, metadata helper/project, caller, host, focused contracts and upstream MIT license.
- `binaries/`: gzip-compressed private product PresentationCore DLL/PDB and genuine-reference-compiled caller DLL/PDB. “Genuine-reference” describes how the caller was compiled, not a captured successful genuine runtime. No genuine runtime DLL/PDB is included.

The actor DLL/PDB came from `/tmp/converters-v713-actor`; physical product sources were `/tmp/rpf-converters-v704`. Common actor hashes were captured before and after verification. Only the PresentationCore pair is frozen here: dependent managed/native assemblies, host binaries and the full Windows runtime closure are not included. This is a partial actor evidence capsule, not an offline replay bundle.

`SHA256SUMS` inventories every retained file except itself; verify from this directory with `sha256sum -c SHA256SUMS`. Binary hashes in that inventory cover compressed bytes; decompress with `gzip -dc` to compare DLL/PDB bytes against original actor/input hashes. This evidence establishes neither full PointCollection grammar parity nor successful genuine native behavior.
