# Point3DConverter evidence — 2026-10-17

[evidence.tar.xz](evidence.tar.xz) is a bounded evidence archive (under 3 MB). Its adjacent [SHA256 receipt](evidence.sha256) identifies the archive. Extract into an empty directory using `tar -xJf evidence.tar.xz`, then run `sha256sum -c SHA256SUMS` to check the internal inventory.

- `logs`: four individual strict product builds (net8.0/net9.0/net10.0/net11.0, zero warnings/errors), four successful harness builds, three-test TUnit collection, private actor inventory and after-check, and caller before/after integrity records.
- `metadata`: canonical reference and product JSON/XML, successful full five-row declared-member/effective-nullability comparison, whitespace-positive result and type-name, type-flags and first parameter-name negative controls.
- `coverage`: raw Cobertura report compressed within the archive, TUnit result JSON and whole-file gate receipt (10/10 executable lines and 12/12 branches, 100%, above 98%). Collection-wide coverage percentages have a different denominator.
- `envelopes`: actual unchanged-caller product and genuine Availability/Run JSON and stderr plus the replay exit table. Product exits were 0; genuine exits were 1 because DirectWriteForwarder could not load `api-ms-win-crt-heap-l1-1-0.dll`. Genuine envelopes are failed diagnostics, not behavioral goldens.
- `sources`: current converter, scoped harness, retained official v10 converter guidance and MIT licenses.
- `commands`: reproduction invocation shapes and prerequisites.

The retained actor was `/tmp/value-converters-v811-actor`; its before SHA256 inventory and v812 after-check are included. Raw receipts retain original paths (including the build workspace `/tmp/rpf-converters-v704`) and shared Point3D/Quaternion exit or integrity tables; those shared records are preserved without rewriting. Only Point3D-scoped source and results are otherwise included. The metadata XML extracts canonical reference documentation for both runs, not independent product-generated documentation.

Product actor binaries, genuine runtime, full product dependencies, SDK and package caches are omitted. Reproduction requires those external prerequisites. These receipts establish the declared converter metadata and focused product behavior, not native genuine behavioral parity or raw assembly identity. Conversion delegates to existing invariant `Point3D.Parse`, `ToString(culture)` and base `TypeConverter` behavior; complete underlying parsing grammar is not certified.
