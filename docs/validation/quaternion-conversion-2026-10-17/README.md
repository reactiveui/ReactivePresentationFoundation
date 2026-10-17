# QuaternionConverter evidence — 2026-10-17

[evidence.tar.xz](evidence.tar.xz) is the bounded audit archive with an internal `SHA256SUMS` inventory. Extract in an empty directory with `tar -xJf evidence.tar.xz`, then run `sha256sum -c SHA256SUMS`.

- `logs`: four final strict root product builds (zero warnings/errors), four harness builds, three-test TUnit collection, actor inventory and integrity checks, caller before/after hashes, and replay exit table.
- `metadata`: full five-row reference/product declared metadata and XML, successful effective-nullability semantic comparison, whitespace-positive receipt and type-name, type-flags and parameter-name negative controls.
- `coverage`: gzip-compressed unmodified raw Cobertura, test JSON/HTML and whole-converter gate receipt: 10/10 lines and 12/12 branches (100%).
- `envelopes`: frozen genuine-reference caller product and genuine Availability/Run JSON and stderr. Product exits are 0; genuine exits are 1 in DirectWriteForwarder because `api-ms-win-crt-heap-l1-1-0.dll` is unavailable. Native parity remains HOLD; no genuine behavioral golden is established.
- `sources`: current converter, scoped validation harness and recipe, official dotnet/wpf v10 guidance, and MIT licenses.
- `commands`: reproduction notes, evidence paths and limits.

Shared integrity and exit receipts retain their original adjacent Point3D records. Product binaries, genuine WPF runtime, compiler reference pack and SDK/package cache are omitted; this is not a standalone runtime distribution. Metadata comparison concerns declared members and effective nullability, not raw assembly identity. Existing Quaternion mathematics and complete text grammar are not certified.
