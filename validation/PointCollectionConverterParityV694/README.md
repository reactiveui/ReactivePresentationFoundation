# PointCollectionConverter V694

Validation on 2026-10-17 established the selected declared public metadata contract and focused product behavior. Native behavioral parity remains **HOLD**: genuine Availability and Run both exited 1 during `DirectWriteForwarder` initialization, ultimately because `api-ms-win-crt-heap-l1-1-0.dll` was missing. No successful genuine semantic oracle was obtained.

The converter and PointCollection discovery attribute built across all four target frameworks with zero warnings and errors. Metadata extraction selected the public constructor and four declared overrides; comparison passed for names, member flags, signatures and parameter names. The v742 semantic comparison also accepts whitespace-only JSON changes and rejects meaningful name, flags and parameter mutations. It compares parsed metadata, not text formatting.

The genuine-reference caller and host compiled with zero warnings and errors. Their frozen caller was replayed unchanged against the private product actor: Availability and Run exited 0. All three focused TUnit tests passed. The complete selected converter source reached 10/10 reported executable lines and 12/12 branches (100% each), exceeding the 98% gate. The broad coverage report contains other assemblies; those aggregate percentages are not the converter gate. The implicit constructor has no separate reported executable source line.

The original focused-project build failed with NU1008 because explicit package versions conflicted with central package management. Removing those versions allowed the v715 build to pass. Both logs are retained; the failed setup attempt is not a product-test failure.

The converter follows the existing Int32CollectionConverter fallback pattern and delegates parsing and formatting to the existing collection. This work does not certify the underlying PointCollection grammar or full collection parity. MIT attribution is preserved.

The [frozen evidence](../../docs/validation/point-collection-conversion-2026-10-17/README.md) contains raw results, metadata and mutation controls, build history, source snapshots, compressed caller and actor binaries, and a SHA-256 inventory. Its retained actor closure is partial; it is not a self-contained offline runtime. Root owns builds, tests and Git operations; the documentation preparation did not rerun them.

For reproduction, build Metadata and run its extraction against canonical and candidate PresentationCore assemblies, then compare their JSON. Build GenuineCaller against canonical reference assemblies and freeze its bytes before replay. Run CallerHost Availability and Run for both actors, preserving stdout, stderr, status and binding hashes. Run FocusedTests against an isolated candidate dependency closure and apply the coverage gate to the complete converter file. A successful genuine availability gate is required before interpreting native behavioral results.
