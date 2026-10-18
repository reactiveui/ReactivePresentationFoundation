# ReachFramework enum validation — 2026-10-18

Status: all 28 selected runtime metadata contracts pass; three reference COM differences remain. Scope is the 28 enums and 323 literal fields listed in [the guide](../../wpf-reach-enum-contracts.md).

## Actual root evidence

`build/` retains the root strict Release owner build receipt and full stdout/stderr from `/workspace/scratch/four-enum-owner-build-v3308-RPF.ReachFramework`. Exit code was 0, timeout false, elapsed 19.2078688 seconds, zero warnings and errors. All four target frameworks (`net8.0`, `net9.0`, `net10.0`, `net11.0`) built. This documentation preparation executed no managed code, build or test.

`raw-metadata/` retains complete candidate/reference/runtime extraction JSON, exact comparison JSON and stderr for every type from `/workspace/scratch/four-enum-owner-metadata-v3314/ReachFramework`. Candidate is the `net10.0` output at `/tmp/four-enum-owner-build-v3301/bin/RPF.ReachFramework/release_net10.0/ReachFramework.dll`, SHA-256 `98e0df6deae8ae6d3d216ca508d6985d34adc780f7a5e21cbc4f09ca51524e5c`.

All 28 raw candidate/runtime comparisons pass exact complete contract JSON equality, without attribute, COM, assembly identity or field normalization. Candidate/reference comparisons pass for 25 types and fail for exactly `System.Printing.ConflictStatus`, `System.Printing.PrintTicketScope`, and `System.Printing.Interop.BaseDevModeType`. These three differ solely in `[ComVisible(false)]`, which the candidate and genuine runtime retain and the genuine reference omits. The failed raw reference receipts are deliberately retained; they are not normalized into passing results.

The raw proof reports Int32 underlying storage, zero declared methods and zero executable bodies for every enum. It also reports an enum-only candidate assembly with 28 enum types, 29 PE types including `<Module>`, zero method definitions and zero executable bodies. Executable line and branch denominators are zero: coverage is N/A, not 100%. These measurements concern this candidate, not an entire SDK.

`metadata-gate/` retains the actual gate source from `enum-metadata-gate-v3147`, including the root facade override update, and its `enum-metadata-tool-build-v3162` build receipt. Root used `/tmp/enum-metadata-gate-v3158/bin/EnumMetadataGate/release/EnumMetadataGate.dll` for the extractions. Its resolver uses pinned owner bytes and verified Core.Ref 10.0.13 bytes. The candidate metadata records Core.Ref package SHA-256 `328d34a9376870ce0cb6215e14d2a01a2ce42be6e5603b0ebad901128f903eec`.

## Provenance and preservation

`originals/remaining-25/` retains the complete original source files and source/reference paths from the 25-enum proposal, full upstream MIT license (`DOTNET-WPF-LICENSE.txt`), RPF contribution license, notice and original proposal README. `originals/initial-3/` retains the original `PrintSchema.cs`, `PTManager.cs`, `ReachFramework.cs.ref` and proposal README for Collation, Duplexing and PrintTicketScope. Original proposal notices describe their historical pending state; the actual receipts above provide the later validation boundary.

Pinned upstream is .NET Foundation WPF commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`:
<https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/ReachFramework>.

`source-evidence/` retains the normalized combined owner proposal's source map, inventory subset, original source and authority hashes, and generator text-comparison evidence. `current-product/` is a complete snapshot of the current live `src/RPF.ReachFramework` source at preparation time. Retained originals are evidence and must not be compiled into the owner.

Pinned authority SHA-256 values:

| Authority | SHA-256 |
|---|---|
| Genuine Windows Desktop 10.0.13 reference ReachFramework.dll | `e0778034b9a4f63dd36c01c0be81bd30eed44587094a63798d0283242e46e482` |
| Supplied genuine runtime ReachFramework.dll | `cf1d5720787ef5b35271db8a2b4a22cdbe7a6f7dba28ca69e293c8e1fe89d921` |
| Upstream MIT license | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |

`.gitattributes` disables text conversion for every file in this packet. `SHA256SUMS` covers all packet files except itself, preserving source, logs and raw extraction bytes. Root may append later SDK evidence and refresh hashes before publication.

## Remaining boundary

The later common admission record covers SDK selection, actual packages and genuine-reference caller binding. The raw metadata run examines the net10.0 candidate only; the four-target build does not establish separate raw metadata parity on other targets. No printing, XPS, font, DEVMODE, signature, backend or Windows execution behavior was validated.

## Later SDK integration

The [common SDK/package admission record](../enum-sdk-admission-2026-10-18/README.md) tracks later 27-package source registration, actual SDK selection tests and actual 18-case package/admission results and actual 46 typed bindings and passing changed-scope coverage. Earlier pending statements describe this metadata packet's boundary. This cross-link adds no passing metadata result or runtime behavior claim; original raw comparison failures remain unchanged.
