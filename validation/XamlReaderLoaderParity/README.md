# XAML reader and deferred-loader parity

This validation slice records the `XamlReader` and `XamlDeferringLoader` contracts, including the internal `XamlSubreader` used by `ReadSubtree()`. It has two independent evidence sets: canonical public metadata and bounded managed behavior against a frozen genuine runtime caller. It does not exercise a complete XAML parser, XML reader integration, or object-writer pipeline.

## Scope and baselines

The public metadata scope is 25 canonical public/protected declaration rows across `System.Xaml.XamlReader` and `System.Xaml.XamlDeferringLoader`, plus the explicit `System.IDisposable.Dispose` implementation audited separately. This includes the executable protected `XamlDeferringLoader` constructor. `Load` and `Save` are abstract declarations, so neither has an executable method body; this does not make the class wholly not applicable for coverage.

The behavior oracle is official .NET Desktop `System.Xaml` 10.0.12, accessed through the frozen caller in `records/frozen-caller/Oracle.dll.gz`. The canonical public reference metadata baseline is WindowsDesktop 10.0.13. The SDK 11 RC2 is a separate installed toolchain and is not used as either baseline. Captured behavior is in `records/oracle-10.0.12.json` (42 named results); the caller entry point is `Rpf.Xaml.ReaderLoaderParity.ReaderLoaderParityCases.Run`, defined by `ReaderLoaderParityCases.cs`.

## Observed behavior

`Skip()` balances nested `StartObject`/`EndObject` or `StartMember`/`EndMember` pairs only when positioned on the corresponding start. It advances once more after the matching end, and advances once for all other node types. Therefore, when positioned at `GetObject`, the fixture observes a single advance. A truncated stream can keep receiving `Read()` calls while `Skip()` searches for a matching end; the fixture imposes a 50-call bound and records the thrown `InvalidOperationException` rather than hanging.

`ReadSubtree()` begins with a logical empty child state. Its first successful `Read()` exposes the parent's current node without advancing the parent. Subsequent reads advance the shared parent and stop at the end of the matching object or member subtree. The observations include empty/EOF starts, nested readers, `Skip()` on the child, line-info forwarding, and early close. Early child close leaves the parent open; child reads after close throw `ObjectDisposedException`. Repeated `Close()` calls invoke `Dispose(bool)` repeatedly on the reader receiving them.

The concrete loader fixture confirms the protected constructor is callable and that derived `Load`/`Save` implementations receive and can forward their reader/value and service-provider arguments. It does not establish behavior for a full XAML loading pipeline.

## Recorded outcomes and limits

Canonical source and actual metadata comparisons in `../XamlSchemaFoundationParity/records/cohort-repair-v67/` pass for 21 types and 490 declaration rows, with no differences and no source-declared owner exemption. The final package is v61 and covers seven owner pairs totaling 6,296 rows; the root review accepted all 6,296 rows.

The final actual-DLL coverage is recorded in `../XamlSchemaFoundationParity/records/root-review-v69/coverage-receipt.json`. It is an unfiltered report: all 28 per-file entries pass the 98% threshold, with 1,995/1,999 lines (99.80%) and 1,856/1,871 branches (99.20%) overall. Whole-file results for the three implementation files are:

| File | Executable lines | Branches | Result |
| --- | ---: | ---: | --- |
| `XamlReader.cs` | 25/25 (100%) | 10/10 (100%) | Pass |
| `XamlSubreader.cs` | 37/37 (100%) | 38/38 (100%) | Pass |
| `XamlDeferringLoader.cs` | 2/2 (100%) | 0/0 (not applicable) | Pass |

The final run has exit code 0 (`root-review-v69/test-exit-code.txt`) and an empty failure record (`root-review-v69/observations/failures.json`). The generated-call coverage receipt passes 4/4 lines. The final review accepted the whole 6,296-row cohort, and recursive restoration is complete (`root-review-v69/actual-restoration.json`). The earlier v57 attempt remains a historical failed run: its exit code was 2 because other owner rows failed. It is superseded by the accepted v69 review and is not the final status.

## Pins and provenance

The source audit covers `src/RPF.System.Xaml/XamlReader.cs`, `src/RPF.System.Xaml/XamlSubreader.cs`, and `src/RPF.System.Xaml/XamlDeferringLoader.cs`. Their source hashes bound to the actual-DLL coverage receipt are respectively:

| File | SHA-256 |
| --- | --- |
| `XamlReader.cs` | `4737851BF1EDE7C5591C482E314EF91C6A5C15BE2862C76F84C83DFAAED4C42D` |
| `XamlSubreader.cs` | `8B5041C89ADF16B68DC71366E34A2C1280135007B02AC1A5899A7116DE5EC599` |
| `XamlDeferringLoader.cs` | `F8D47D1620AFC3ECCAB322754EEA93DED79D78D82EBB37FCC8B79DE5E97CA858` |

The checked-in canonical caller source hash is `1C72201F588CB7811AA4CDA7E3B3F47887C7FF1C2DD307C37273222F9D199514`; caller binary and PDB hashes are in `records/caller.sha256`. The compressed frozen caller archive hash is `2CF4F2C84CF6EB737F5957A3CA373D8A9381E0FFC1E31B0A6379CF251249ABDC`. The JSON output hash is `288146DC244DE8AA5E1C29A642BB3AFC4EDFD01521ABDE430E9156D0A1444EC5`.

The accepted actual-run actor was composed from `artifacts/xaml-schema-composed-v66/actor`; its strict actor gate completed in 9.60 seconds with zero warnings and zero errors, with all guards passing. `root-review-v69/actual-manifest.json` pins the actor bytes against the runtime copies. The `System.Xaml.dll` actor SHA-256 is `197b4c4fb2615625d4297f7e61f17fcc4606c5962e8ca7df647cf67cb8dba162` (MVID `6a7b636d-3983-4424-a2e6-6fbe5fc607b7`). The full manifest retains all actor and runner pins. The source-full v67 gate completed in 10.07 seconds with zero warnings and zero errors; the v67 source/actual metadata comparisons both pass with no exemption.

Reference source excerpts are public guidance from the .NET WPF `v10.0.0` tag, under MIT. They are not the runtime oracle. The exact source and license URLs are in `records/guidance-provenance.json`; copied source and `LICENSE.TXT` hashes are in `records/guidance.sha256`. The source archive is retained under `records/guidance/`.

The focused caller source and captured runtime results are retained as records for audit. The metadata and actual-DLL receipts above come from the broader XAML schema-foundation run; final acceptance applies to that complete cohort, while the 42-case reader oracle remains a focused, unchanged behavior record.
