# Point4DConverter evidence — 2026-10-17

[evidence.tar.xz](evidence.tar.xz) is the compact evidence archive with an internal `SHA256SUMS` inventory. Extract it in an empty directory with `tar -xJf evidence.tar.xz`, then run `sha256sum -c SHA256SUMS`.

- `logs`: final individual strict product builds for all four target frameworks, the earlier failed combined V772 run, metadata/genuine caller/host/focused builds, three-test TUnit collection, actor hashes and integrity records.
- `metadata`: five-row reference/product metadata, successful semantic comparison, JSON whitespace-positive receipt and `contract.name`, `contract.attributes` and first method parameter-name negative controls.
- `coverage`: raw Cobertura report and whole-converter gate receipt (10/10 lines and 12/12 branches).
- `envelopes`: unchanged-caller product and genuine Availability/Run JSON and stderr, with exit table. Genuine activation failed in DirectWriteForwarder because `api-ms-win-crt-heap-l1-1-0.dll` was unavailable; no behavioral golden is established.
- `sources`: current converter, scoped validation harness and recipe, official v10 source guidance and its MIT license.
- `commands`: reproduction notes and limits.

Product actor binaries are omitted; their SHA256 inventory is retained. The archive does not include the genuine WPF runtime, compiler reference pack, full product dependencies or SDK/package cache. Metadata comparison concerns the converter's declared members and effective nullability; it does not establish raw assembly identity. Point4D parsing and formatting delegate to existing methods, and their complete grammar is not certified.
