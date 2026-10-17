# Completed bounded execution retirement v224

On 17 October 2026 at 02:39 UTC, the root agent completed the reviewed C# helper's freeze, verification and deletion sequence. Exactly **1,348 obsolete generated files, totaling 2,011,564,259 logical bytes**, were retired from four directories. These counts sum file lengths; they are not a measurement of physical disk space reclaimed.

| Retired directory | Files | Logical bytes |
| --- | ---: | ---: |
| `artifacts/hourly-regression-v3/pinned` | 858 | 1,404,472,079 |
| `artifacts/content-focus-validation-v3/FocusedTests` | 174 | 476,045,802 |
| `artifacts/xaml-exceptions-composed-v41/root-v41-run` | 158 | 65,523,201 |
| `artifacts/xaml-exceptions-composed-v41/worker-v41-run` | 158 | 65,523,177 |

**Exact historical binary replay from these execution copies is retired.** Retained source hashes, canonical observations, metadata, coverage and results remain historical evidence. They do not imply that the deleted binaries remain available or can be reproduced bit for bit.

## Preserved scope and proof

The immutable before and after inventories record paths, directory entries, logical lengths and SHA-256 values. The after inventory equals the complete before inventory with exactly the four target subtrees removed: 1,350 surviving files and 1,623 surviving entries match. The scope includes every survivor in all three artifact parent directories, including ContentFocus `CoverageGate` and XAML `actor` / `actor.sha256`, plus:

- All 1,009 pinned v10 files under `artifacts/hourly-regression-v10/pinned`.
- The three retained v9 dependencies used by the frozen v140 host: `ReactiveUI.Primitives.dll`, `ReactiveUI.Primitives.Core.dll`, and `ReactiveUI.Disposables.dll` under `artifacts/hourly-regression-v9/pinned/RPF.WindowsBase.Tests/`.
- The complete historical evidence roots `docs/validation/hourly-regression-2026-10-16-1620/records`, `validation/ContentFocus/records` (including root evidence), and `validation/XamlReaderWriterExceptionsParity/records`.

The earlier [v9 cleanup receipt](../hourly-regression-2026-10-17-0144/cleanup/README.md) remains separate and unmodified. This retirement introduces no product behavior change and reruns no historical tests.

## Durable records

- [Freeze receipt](records/freeze.txt), [verification receipt](records/verify.txt), [completed deletion receipt](records/delete.txt), and [deletion-start marker](records/deletion-started.json).
- [Negative hash-guard receipt](records/negative-hash-guard.txt): an intentionally wrong before-manifest hash was rejected without mutation after retirement; this is separate from the successful deletion receipts.
- [Root consumer review](records/consumer-review.txt) and [exact-path consumer search output](records/consumer-reference-search.txt). The empty search output records no matches in the searched executable/project inputs; the review explains the historical evidence and retained consumers.
- Complete immutable [before inventory](records/before.json.gz) and [after inventory](records/after.json.gz), compressed deterministically with gzip timestamp zero. The uncompressed hashes below pin the original JSON bytes.
- The exact reviewed [C# helper source](tool/Program.cs), [project](tool/ExecutionRetirementV224.csproj), local [props](tool/Directory.Build.props) / [targets](tool/Directory.Build.targets), and [original preparation instructions](tool/README.md). The original instructions describe the pre-deletion workflow; this is a completed receipt, not authorization to run deletion again.
- [Bundle SHA-256 manifest](records.sha256), covering this README and every retained record and tool input.

| Original uncompressed file | SHA-256 |
| --- | --- |
| `before.json` | `3229c7601e8214818109642c7de2c51534ef44c29036bff63bbf07e1001d74e0` |
| `after.json` | `8dbb8d07d8a96e90221d9505096cba7b9f8629c77d0dff2f37c350117ab49f4b` |

The before inventory also pins the executed helper DLL as `e5e38605ac12c39b62f1857335c558b8a14ef4b9eaba714e85046c4e45e0b256` and the frozen consumer review as `00fe3c8de79d7bf5f54ad73da30c7eff873f4f0159869a0d1864571480c5fee2`. The source copy is retained for review; it is not a claim of bitwise reproduction of that compiled helper.

From this directory, `sha256sum -c records.sha256` checks the bundle. Decompress the inventories to check their original hashes and compare complete entry sets. Do not rerun the completed deletion sequence against its historical freeze.
