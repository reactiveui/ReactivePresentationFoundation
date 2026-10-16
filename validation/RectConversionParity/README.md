# Rect conversion parity evidence

This validation checks `Rect.Parse`, `RectConverter` and `RectValueSerializer` through public typed calls against genuine managed WPF WindowsBase, with declaration metadata from the .NET 10.0.13 reference pack. [oracle-inputs.sha256](records/oracle-inputs.sha256) pins the genuine runtime and reference inputs. No Microsoft private state or method bodies are inspected.

## Independent root result, 2026-10-16

The independent root run used `artifacts/geometry-int32-rect-composed-v16/actor`. [root-v16-plain.txt.gz](records/root-v16-plain.txt.gz) and [root-v16-coverage.txt.gz](records/root-v16-coverage.txt.gz) each record 2/2 tests passing. All 1,048 genuine oracle rows match exactly, with no dropped rows: compare [root-v16-oracle-observations.json](records/root-v16-oracle-observations.json) and [root-v16-actor-observations.json](records/root-v16-actor-observations.json). Worker v16 records are separate supplementary evidence.

The single unfiltered actual-DLL report is [root-v16-coverage.cobertura.xml.gz](records/root-v16-coverage.cobertura.xml.gz). Its uncompressed SHA-256 is `d03fbc6a5064042b9754e50b0cbee5b17c8066eb42fe0e42ea5fa1e08f8c2f45`. The [root coverage receipt](records/root-v16-coverage-receipt.json) applies [coverage-manifest.json](records/coverage-manifest.json): 23/23 executable lines and 18/18 branches, both 100%, meeting the 98% gate. Scope is the complete `Rect.Parse` span (`Rect.cs` lines 279–301), all of `RectConverter.cs`, and all of `Converters/RectValueSerializer.cs`. There were no module/source/member collection filters or report merging. Whole-assembly coverage is not the changed-code denominator.

[root-v16-public-metadata.json](records/root-v16-public-metadata.json) retains the constructor-aware public metadata extraction. [root-v16-normalized-metadata.json](records/root-v16-normalized-metadata.json) compares exactly with [reference-normalized.json](records/reference-normalized.json), covering complete converter/serializer public/protected declarations, constructor signatures, attribute constructor overloads, NRT, interfaces, flags and parameter names. Focused runtime assertions separately check the `Rect` serializer attribute's `Type` constructor and serializer discovery. This is not a full `Rect` declaration or algebra audit.

The full analyzer/documentation source preflight is retained in [source-preflight.txt.gz](records/source-preflight.txt.gz). Source-linked checks are supplementary; root product builds remain separate evidence.

## Identity and restoration

The [C# launcher](Evidence/Program.cs) compares frozen original actor and canonical caller DLL/PDB hashes with runner copies before launching. It pins SHA-256, MVIDs and paths in an immutable prelaunch manifest. Runtime tests assert loaded actor/caller paths and MVIDs against those prebound values. The collector may rewrite runner bytes during instrumentation, so restoration is verified afterward.

The [plain prelaunch manifest](records/root-v16-plain-before.json) and [coverage prelaunch manifest](records/root-v16-coverage-before.json) retain original/copy identity pins. The corresponding [plain runtime observation](records/root-v16-plain-runtime.json.gz) and [coverage runtime observation](records/root-v16-coverage-runtime.json.gz) record execution. [plain restoration](records/root-v16-plain-after.json) and [coverage restoration](records/root-v16-coverage-after.json) both record successful exit and exact restoration of every pinned file, including actor/runner DLLs and PDBs and the canonical caller.

Frozen `RPF.WindowsBase.dll`: SHA-256 `e8cb9a801a91f380eec0ee966b824bca40a51a79c70baf54995de50d08dd6c82`, MVID `e349592a-a445-43b5-abce-15e0f8243909`.

Canonical `RectConversionParity.Genuine.dll`: SHA-256 `bd73e4f723b816d14423d5926bc151563dd76c849567926b132db688597c6127`, MVID `9a2907d5-a80c-4a7b-be62-e62eacc4c183`. The exact same caller is used against genuine and actor assemblies. Git revision information is disabled for stable caller identity across unrelated commits; [frozen-caller.sha256](records/frozen-caller.sha256) also pins its source, project and PDB.

The frozen product source hashes are retained in [frozen-source.sha256](records/frozen-source.sha256):

| Source | SHA-256 |
| --- | --- |
| `src/RPF.WindowsBase/Rect.cs` | `4a71eba291ca43652c6b7a15a37e7ca80fa3dec015fc15075b1f27c1ab165e01` |
| `src/RPF.WindowsBase/RectConverter.cs` | `c77879811cefef73b2778545555aaf2abc50f8923fd80258a765186a96f2481a` |
| `src/RPF.WindowsBase/Converters/RectValueSerializer.cs` | `e541cfdc477d6d405fcfebc6ea2e2b90191f9f7dcf01925d733c5b1af4dabb65` |

## Replay

The exact independent root rerun command, from `/workspace/ReactivePresentationFoundation`, was:

```bash
bash validation/RectConversionParity/rerun.sh \
  artifacts/geometry-int32-rect-composed-v16/actor \
  validation/RectConversionParity/records/root-v16 \
  validation/RectConversionParity/bin/root-v16
```

For a new replay, replace the record prefix and runner parent with fresh paths to preserve retained evidence and avoid concurrent use of a collector directory. The script sets the toolchain and `DOTNET_PROCESSOR_COUNT=2`, builds validation helpers serially, verifies frozen sources/caller, launches separate plain and coverage runners, applies the changed-code gate, compares metadata and all oracle rows, and rechecks source/caller hashes. The launcher sets `COMPlus_ReadyToRun=0`. The script expects the shared `validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll` to exist and the genuine oracle to remain at its pinned identity. It does not build product projects.

## Historical failures and limits

[development-differences.json](records/development-differences.json) preserves the initial behavior mismatch. [development-failures/negative-dimension-order/](records/development-failures/negative-dimension-order/) retains the first v15 candidate's frozen source, failing run and three mismatching rows: direct parsing, serializer reading and converter input for `1,2,-3,4,5`. That candidate checked `RequireEnd` before validating dimensions, reporting trailing data instead of the official negative-dimension error. The v16 source validates negative dimensions first. These failed records remain separate from the fresh successful root collection.

[development-failures/git-revision-caller/](records/development-failures/git-revision-caller/) preserves the initial SDK Git informational-version caller drift and original frozen caller identity. Other retained development failures include the incomplete evidence-helper build, expanded-probe build failure and source-preflight analyzer diagnostic. None replaces or augments the accepted root coverage collection.

The focused corpus includes `Empty` token errors, nulls, malformed numbers, missing/extra tokens, error precedence, exception messages and parameter names, cultures, custom format providers, converter/serializer capability checks and discovery. Shared `Vector.ReadToken`/`Vector.RequireEnd` implementation evidence is documented separately in [Vector conversion](../../docs/vector-conversion.md). This scope does not prove every possible input, all `Rect` operations, native Windows behavior, every target framework or complete WPF parity.
