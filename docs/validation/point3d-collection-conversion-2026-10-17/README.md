# Point3DCollectionConverter evidence — 2026-10-17

[evidence.tar.xz](evidence.tar.xz) is a compact scoped archive with an internal `SHA256SUMS` inventory. Extract with `tar -xJf evidence.tar.xz` in an empty directory and verify with `sha256sum -c SHA256SUMS`.

- `logs`: strict product/caller/metadata/focused build logs, focused execution, coverage gate and actor integrity records; failed V714 and corrected V715 are both retained.
- `metadata/v719`: reference and actual public-declared metadata and successful comparison; `metadata/v742`: semantic comparison, whitespace-positive result and name/flags/parameter negative inputs/results. The common controls table also records the other two converter controls.
- `coverage`: raw Cobertura report and whole-converter gate (10/10 lines, 12/12 branches).
- `envelopes`: unchanged-caller product and genuine Availability/Run JSON, stderr, exit table and input identities. Genuine availability failed in DirectWriteForwarder due to missing api-ms-win-crt-heap-l1-1-0.dll; no behavioral golden is established.
- `sources`: scoped current product and harness sources, shared closed three-contract metadata helper, and separately named exact coverage-source snapshot.
- `actor`: frozen V713 product PresentationCore DLL/PDB. `frozen-caller`: genuine-reference-compiled caller and host DLL/PDB. `reference`: compiler-reference SHA256 identities.

This archive does not contain the full genuine WPF runtime, compiler reference pack, complete product dependencies or SDK/package cache. Genuine binding envelopes identify the attempted installed WPF actor. It is not a self-contained replay distribution. Metadata comparison normalizes logical full type names and does not establish raw assembly-identity equivalence. Existing collection grammar and native WPF behavioral parity remain uncertified.
