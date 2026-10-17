# Frozen genuine DataGridLength observations

`FrozenV244` is an immutable evidence snapshot of the existing root Release build and genuine execution. Do not regenerate it from a candidate. The full matrix has 10,784 unique ordered IDs: 2,743 returns and 8,041 throws. Availability has five returns and zero throws. Signed-zero IDs are distinct; duplicate-ID inspection found none.

The raw JSON wrappers are preserved byte-for-byte under deterministic gzip. Decompression recovers the original hash in `capture/raw-original.sha256`. Extracted `.result` JSON retains every diagnostic stack and nested exception. `ordered-ids.json` freezes ordering. `manifest.json` and `SHA256SUMS` pin counts and the complete copied caller/host bin, obj, handwritten sources, generated source documents, build metadata and official compile reference. The original source directories were not edited. Treat file hashes as the immutability contract; do not update the snapshot or its hashes after replay.

`capture/binding.json` records the genuine host's selected actor path, actor hash/MVID and caller hash. Candidate replay must use the frozen caller DLL; preserve the candidate host wrapper separately and check its caller hash against the manifest. Hash the selected actor immediately before/after execution and compare its MVID to the wrapper. Actor identity is binding evidence, separate from portable observation comparison.

`ExactReplay` is an independent C# helper with no product reference. Preparation has not built or executed it. Root can build it with the established offline/analyzer overrides, then run:

```sh
dotnet <ExactReplay.dll> identity validation/DataGridLengthParityV239/FrozenV244/closure/GenuineCaller/bin/Release/net10.0/DataGridLengthReferenceCaller.dll validation/DataGridLengthParityV239/FrozenV244/closure/GenuineCaller/bin/Release/net10.0/DataGridLengthReferenceCaller.pdb > <separate-identity-report.json>
dotnet <ExactReplay.dll> compare validation/DataGridLengthParityV239/FrozenV244/capture/genuine-full.rows.json <candidate-wrapper.json> > <separate-comparison.json>
```

The identity command reads PE module MVID, CodeView GUID/age/stamp/path, portable PDB ID, and every PDB document name/checksum. Root must verify CodeView GUID against the first 16 portable-PDB-ID bytes (GUID byte order), CodeView stamp against the next four bytes, and each document checksum against its copied source document. This deferred identity verification is explicitly outstanding; file hashes already pin exact bytes.

The comparator fails duplicate IDs and checks row order and all result/error JSON fields, including assembly-qualified exception type, message, parameter and recursive inner diagnostics. Only `stack` properties on the exception chain are excluded; raw stacks remain intact in frozen evidence. JSON object key order is immaterial. Numeric/string representations emitted by the caller remain exact. It produces a nonzero exit status for mismatches and never trains or rewrites expectations.

A focused replay should still invoke the frozen `Run` method once and select desired IDs from the resulting observations by exact ID afterwards. Do not compile a new filtered caller, change its input matrix, or substitute successful availability for full parity. Availability can be compared independently using its frozen rows. Keep helper build output, candidate observations, identity reports and comparisons outside `FrozenV244`.
