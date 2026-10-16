# BamlLocalizableResourceKey parity validation

The root-v20 validation compares the candidate with the official Windows Desktop 10.0.12 runtime using a canonical public caller compiled against Microsoft.WindowsDesktop.App.Ref 10.0.13. The caller and both framework assemblies run in the same process in separate `AssemblyLoadContext`s. All 1,235 observation rows match exactly, including raw hash values; no hash normalization or cross-process hash comparison is used. The rows cover constructor outcomes, values, equality, hashes, and dictionary behavior.

The focused tests also validate the complete canonical constructor-aware public/protected metadata contract, including exact signatures and attributes. The root-v20 run passed its plain and coverage test invocations. Its single unfiltered actual-DLL Cobertura report covers the whole `src/RPF.PresentationFramework/Markup/Localizer/BamlLocalizableResourceKey.cs` file: 18/18 executable lines and 6/6 branches (100%). The coverage receipt records the report and source hashes. The verification manifest and post-run checks record that all pinned originals and runner copies were restored.

The contract is limited to this managed key: the constructor checks `uid`, `className`, then `propertyName` for null; `AssemblyName` is always null for keys created through the public constructor; equality uses the three stored strings; and the hash is their component hash XOR. Qualified-looking class names are retained as supplied. This validation does not claim BAML parsing or full localization behavior.

## Retained evidence

The root-v20 record is the completed verification. Key evidence includes:

* [`verification.json`](records/root-v20/verification.json) — pinned actor, caller, oracle, invocations, canonical source and restoration status.
* [`same-process-observations.json.gz`](records/root-v20/same-process-observations.json.gz) — raw same-process oracle and candidate observations.
* [`plain-runtime-evidence.json.gz`](records/root-v20/plain-runtime-evidence.json.gz) and [`focused-plain.log.gz`](records/root-v20/focused-plain.log.gz) — plain focused run evidence.
* [`coverage-receipt.json`](records/root-v20/coverage-receipt.json), [`coverage/coverage.cobertura.xml.gz`](records/root-v20/coverage/coverage.cobertura.xml.gz), and [`coverage-gate.log.gz`](records/root-v20/coverage-gate.log.gz) — the single whole-file coverage report and gate.
* [`product-metadata.json`](records/root-v20/product-metadata.json) — canonical public/protected declaration metadata.

An earlier worker attempt was interrupted when the shared exec-server transport disconnected during the focused build, after its metadata and same-process comparison had completed. Its record explicitly makes no coverage, restoration, or completion claim: [`interruption.txt`](records/worker-v20-interrupted/interruption.txt). The root-v20 run is a fresh completed verification; it does not erase that historical transport interruption.
