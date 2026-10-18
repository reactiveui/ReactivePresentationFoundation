# PixelFormatChannelMask validation — 18 October 2026

**Scoped execution gates passed. Independent archive extraction and review are required before publication.** This record covers the bounded `System.Windows.Media.PixelFormatChannelMask` value contract on Linux/.NET 10. The [consumer guide](../../pixel-format-channel-mask.md) explains its behavior. This record retains execution results; independent archive approval is a separate review.

## Source and scope

The implementation is `src/RPF.PresentationCore/PixelFormatChannelMask.cs`, adapted from [dotnet/wpf v10.0.13 PixelFormat.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/PixelFormat.cs). Source research and provenance are `/tmp/channel-mask-research-v2286/REPORT.txt` and `/tmp/channel-mask-research-v2286/SOURCES.txt`. Genuine assembly metadata supplied to that research establishes declaration shape; Microsoft WPF runtime behavior was not executed.

The bounded contract comprises the public struct, `IList<byte> Mask`, static and object equality, two equality operators, and hashing. The getter returns null for a default value and fresh read-only snapshots for non-null backing arrays. Equality treats null and empty backing arrays as equal; hashing retains the canonical collisions and unchecked overflow. Internal construction retains the array reference. Reflection-based fixture construction of populated masks is test arrangement, not a public construction API.

The verified actor is `/tmp/recovery-v2296-actor`, with source capture `/tmp/recovery-v2296-sources` and provenance results `/tmp/recovery-v2296-results`. The PDB review records 1,148 document records and 1,143 unique source documents across six DLL/PDB pairs. The actor contains ten root DLLs and 26 satellite assemblies; the guarded caller manifest pins eight physical actors. These are distinct scopes, not interchangeable file totals. The measured source SHA-256 is `EC84692FCF21023C9065533F1B0A7480D7CDF2C2A6E1E4ED7CAA0836B6A610FF`.

## Verification gates

| Gate | Observed result and retained receipt |
| --- | --- |
| Strict product build | Passed with zero warnings and errors in 67.00 seconds: `/tmp/channel-mask-v2296-pf-strict.log`. The separate facade build passed in 5.48 seconds: `/tmp/channel-mask-v2296-facade-strict.log`. |
| Focused fixture build | Passed with zero warnings and errors in 3.50 seconds: `/tmp/channel-mask-v2300-focused-build.log`; fixture source is `/tmp/channel-mask-fixture-v2294`. |
| Actual-product fixture | Plain run: 6 passed, 0 failed, 0 skipped. Covered run: 5 behavior/contract tests passed, 0 failed, 0 skipped; the physical-closure guard is deliberately run separately. Restored closure run: 1 passed, 0 failed, 0 skipped. The bounded receipts under `/tmp/channel-mask-v2300-{plain,covered,restored-closure}/receipt.json` each record exit 0 and no timeout; their `stdout.log` files retain actual counts. |
| Exact public metadata | Raw equality passed against pinned genuine `/tmp/channel-mask-v2286-metadata/PixelFormatChannelMask.json`, with no attribute or nullability normalization. `/tmp/channel-mask-v2300-metadata/full-comparison.json` records equality plus 215 rejected leaf mutations and 105 rejected cardinality mutations. |
| Genuine-reference public consumer | Genuine SDK-reference compilation passed with zero warnings/errors in 2.45 seconds: `/tmp/channel-mask-v2299-genuine-build.log`. Replay-host build passed with zero warnings/errors in 2.40 seconds: `/tmp/channel-mask-v2300-host-build.log`. The frozen caller passed all 28 public/default-state checks against the actual candidate, with guarded dispatch executed: `/tmp/channel-mask-caller-v2289/receipts/replay.json` and bounded `/tmp/channel-mask-v2300-caller/receipt.json`. |
| Physical closure controls | All 15 negative controls were rejected for their intended guard failures: eight missing physical actors, six manifest controls and one truncated assembly. `/tmp/channel-mask-v2300-closure-controls.log` and `/tmp/channel-mask-v2300-closure-controls/` retain outcomes; the positive guard also passed. |
| Coverage and restoration | Whole new production file: 19/19 executable lines and 18/18 branches, both 100%, passing separate minimum 98% line and branch requirements. Raw report: `/tmp/channel-mask-v2300.cobertura.xml`; scoped gate: `/tmp/channel-mask-v2300-coverage-receipt.json`. The 159 backed-up fixture DLL/PDB files were restored byte for byte, recorded in `/tmp/channel-mask-v2300-restored.log`, before the successful separate closure run. |
| Evidence delivery | The source-only public fixture is `validation/PixelFormatChannelMaskParityV2296`; this dossier retains execution evidence separately. Independent archive extraction and review are required before publication. |

The five covered fixture methods cover behavior and public shape; populated-mask arrangements use reflection to invoke the internal byte-array constructor for snapshot/list behavior, equality and hashing. The genuine-reference caller uses public defaults only; it does not demonstrate a public populated-mask construction path. Its frozen DLL SHA-256 is `f9cbf12404657db922080928b0f83dc3d3b67231da07c0a5c313acce2dc2547d`.

The coverage receipt selects the whole new file without line ranges. Its recorded source path is the recovery build path `/tmp/rpf-recovery-v1201/src/RPF.PresentationCore/PixelFormatChannelMask.cs`; source capture and hashes bind that file to this actor. The collector's assembly-wide percentage is a different denominator and is not the selected-file gate.

## Corrections retained in the record

The earlier strict attempt `/tmp/channel-mask-v2292-pf-strict.log` failed on 12 analyzer diagnostics. Source corrections preceded the final successful strict build. The genuine-reference attempt `/tmp/channel-mask-v2297-genuine-build.log` failed before compilation because the required root `OfficialReferenceDirectory` argument was absent; the corrected v2299 invocation succeeded. No assertion was removed to obtain the passing result.

No build, test, managed program or Git command was run during documentation finalization; the observed results above come from the retained verification receipts.

## Boundaries

Masks ordinarily originate from `PixelFormat.Masks`; that producer integration remains absent. There is no public array constructor or factory in this slice. The internal constructor and its reflected use do not broaden the consumer contract. This record establishes no `PixelFormat` or `PixelFormats` integration, WIC/native state, decoding, rendering, complete imaging, Windows runtime execution, all-target-framework acceptance or whole-WPF parity. Earlier Color, ColorConverter, Colors and Name dossiers retain their historical evidence and scope unchanged.
