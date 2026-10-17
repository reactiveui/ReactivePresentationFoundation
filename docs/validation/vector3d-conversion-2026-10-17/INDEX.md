# Retained Vector3DConverter evidence

This bounded capsule records the 2026-10-17 validation; it is not a complete offline runtime or native Windows environment.

- `logs/` contains the initial net8.0 analyzer failure, corrected serial strict builds for all four target frameworks, harness builds, focused-build log, the three-test TUnit receipt and actor hash verification. The initial failure had four style errors and no waivers were used for the later passing builds.
- `metadata/` contains the complete five-row .NET 10 reference/product metadata reports and XML, semantic comparison including effective nullability, semantic comparison of a whitespace-only positive control, and rejected negative controls changing the type name, type flags, or a parameter.
- `coverage/` contains the TUnit report, compressed full raw Cobertura report and machine-readable coverage receipt. `Vector3DConverter` measured 10/10 executable lines and 12/12 branches (100% each); this is whole-converter coverage, not assembly-wide coverage.
- `replay/` contains the genuine-reference caller's before hash and unchanged-after check, Availability/Run results and stderr for product and genuine actors, plus process exits. Product Availability and Run exited 0. Genuine Availability and Run exited 1 during native initialization because `DirectWriteForwarder` could not load `api-ms-win-crt-heap-l1-1-0.dll`; genuine availability and behavior parity were not established.
- `sources/` retains the converter guidance, focused test, genuine caller, caller host and metadata helper sources/configuration used by the captured workflow.
- `logs/actor-before.sha256` inventories the frozen actor closure; `logs/actor-after-check.log` records successful hash verification after replay. Actor binaries are deliberately omitted. `SHA256SUMS` covers every retained capsule file, including the compressed raw coverage report.

`Vector3DConverter` delegates string parsing and formatting to the existing `Vector3D.Parse` and `Vector3D.ToString(culture)`. These checks establish converter delegation for exercised inputs; the underlying parser grammar remains uncertified. The product caller result is not an independent reference oracle.
