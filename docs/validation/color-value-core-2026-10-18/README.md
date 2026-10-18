# Color value-core replacement evidence — 2026-10-18

This dossier covers mutable `System.Windows.Media.Color`: paired byte/linear channels, factories and setters, Clamp, exact linear equality and hashing, provenance-sensitive formatting, and retained RPF constructor/Parse/deconstruction. The [consumer guide](../../color-value-core.md) explains behavior and migration. `evidence.tar.gz`, its SHA-256 sidecar and `seal-verification.log` retain source-only evidence. Independent root archive review is a separate acceptance step.

## Replacement evidence boundary

The restart lost historical `/tmp` and `/dev/shm` receipts and binaries. Their earlier reported outcomes are historical context only; this dossier does not claim those missing receipts are archived or certify replacement artifacts. The initial replacement v2170 source review failed because a generated template PDB document lacked SHA-256. The first v2171 fixture build had an assembly-resolution warning from an incorrectly selected AngleSharp dependency. Neither attempt qualifies as acceptance. The final cohort is `/tmp/recovery-v2180-actor`, with fresh receipts identified below. No historical consumer or product binary hash is reused as a replacement identity.

The producer uses ordinary strict builds with the real compiler and `MinVerVersionOverride=0.0.0-preview.0` for the source-only checkout. A retained external build-only targets file supplies EmbeddedFiles and SHA-256 checksums for the generated template source across six projects. This changes source-proof build inputs without weakening analyzers or changing authored Color source. Preserve the exact targets and build logs when reproducing the cohort.

## Product source and actual-DLL tests

Final Color source SHA-256 is `375dfebe99ec644076f9c8fae3f045ebaa0ecaff7c20553be112f5db5a60b3d2`. Both strict product build logs report zero warnings and errors. The final source-proof receipt verifies all **1,145** documents and six DLL/PDB identity pairs. This count includes every PDB document, including the template inputs supplied through EmbeddedFiles; all 1,145 documents resolve to the retained snapshot. The archive contains their complete source bytes in the readable retained tree, unchanged identity receipt, explicit original/verifier/archive-path mapping and checksum manifests. Before sealing, verifier-captured bytes are compared to each mapped source; identical bytes are retained once. The eight-entry actor manifest is a bounded guard; ten root DLLs and 26 satellites are inventoried separately.

The source-only fixture compiles against eight physical candidate DLLs. The final fixture build reports zero warnings/errors. Plain execution passes 2/2: one behavior case and one closure case. The behavior case checks the complete independent numeric CSV plus formatting, mutation, equality/hash, Parse and fixture-data controls. The closure case verifies all eight physical modules' default-load-context paths, identities and hashes.

Coverage selects only the behavior case and passes 1/1, covering **125/125 executable lines and 50/50 branches** (100% each). Independent 98% thresholds pass. The manifest retains `ranges: null` for the entire Color.cs, including initialization, constructor, Parse, setters, formatting and private helpers. Raw coverage SHA-256 is `290a6ccc5564f601c7f357aa02f351e8d150537d0b4a0a9fa39bc67e860e4fee`. The source-bound receipt uses `/tmp/rpf-recovery-v1201` because Cobertura records absolute producer paths, and checks the exact final Color hash. Before instrumentation, all runner DLL/PDB bytes are backed up and hashed. Afterward, root restores every original byte, checks the complete recursive inventory and six product DLL/PDB pairs, and reruns closure verification successfully (1/1). The live restored fixture and backup establish restoration; retirement is not claimed or required. Counts overlap between executions and are not additional unique tests.

Exact run paths: `/tmp/color-v2185-plain`, `/tmp/color-v2181-covered` and `/tmp/color-v2181-restored-closure`. Their bounded-process receipts and stdout/stderr are retained. Final strict fixture build is `/tmp/color-v2185-focused-build.log`, using `-r linux-x64`; an earlier incorrectly targeted launch is excluded from acceptance.

## Independent pinned-source numeric oracle

The local C# oracle extracts selected conversion bodies and alpha/Clamp expressions from pinned dotnet/wpf v10.0.13 Color source. Separator expectations use the matching TokenizerHelper body. It neither references candidate Color nor executes Windows WPF. Bounded upstream excerpts, original whole-file hashes and the MIT licence are retained; full upstream Color/TokenizerHelper, native/ICC bodies, packages and binaries are excluded.

The fresh v2167 oracle build reports zero warnings/errors. The replacement bounded rerun at `/tmp/color-v2171-oracle-run` exits 0 on Linux x64 .NET 10.0.13 and exactly matches the frozen CSV: one header, 256 byte vectors and 800 distinct float-bit vectors. SHA-256 is `89fda10d089205eba640a284c2b50521ddbcafe9e756b3a658b263e42b3bc8a8`. Inputs include transfer thresholds and neighbors, alpha rounding boundaries, finite extremes, signed zeros, infinities and NaNs. The actual-product fixture verifies exact membership, labels, column counts and numeric parsing; empty or incomplete data cannot pass. Nonfinite alpha observations remain specific to the recorded runtime.

## Exact selected metadata and explicit limitations

Fresh candidate metadata comes from the final physical actor. The shared gate compares 28 complete public method records, eight full channel properties/accessors, type identity/flags/base/interfaces/generics, and exactly one Localizability attribute. Full records include names, nullability, attributes and modifiers without normalization. Exact selected equality passes, as do rejection checks for 1,214 scalar-leaf mutations, 546 cardinality mutations and thirteen raw negative controls.

The preserved genuine raw JSON has SHA-256 `8c60fd1ec70d7cdd3089821e66d436624426a06065322e345ad3c6681fa64f6b` and is retained unchanged. Its recorded source path is historical. A fresh official runtime-pack import at `/tmp/genuine-wpf-runtime-v2169` supplies the same PresentationCore SHA-256 `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` and MVID `6cb5dedb-eea3-4832-9a08-c0225e9ff82f`. The import requires the official NuGet catalog SHA-512. Fresh extracted JSON differs from preserved JSON only in its source path; complete contract, hash and MVID equality are explicitly checked without rewriting either input. Both raw captures, import receipt and current cross-binding receipt are retained.

**Full raw metadata equality and full type-attribute equality remain false.** The expected full comparison failure is retained. Seven numeric API gaps remain: AreClose, Add, Subtract, Multiply and the three arithmetic operators. Four ICC API gaps remain: FromAValues, FromValues, GetNativeColorValues and ColorContext including its accessor. ColorConverter and type-level TypeConverter integration remain absent. The byte constructor, Parse and Deconstruct are RPF extras. No gap is relabeled a pass.

## Genuine-reference consumer

The fresh consumer compiles against four pinned genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 references. Caller and host strict builds report zero warnings/errors. The frozen consumer SHA-256 is `e04d669bfe205be3a27b4b0780ae4ab5b3d78925ba871b0780f67a77f9acc047`; it is a new source-path-dependent deterministic build, not the historical frozen binary. Its 101 literal checks use implemented genuine Color APIs. They exclude RPF-only APIs and known numeric/ICC/converter gaps.

The bounded replay at `/tmp/color-v2183-caller` passes 101/101 against the same final actor, recording eight physical baseline assemblies and nine loaded actors including the caller, with identity/path/hash/MVID/ALC evidence. Caller sources and strict build receipts remain under `/tmp/color-value-caller-v2173`. One guard-only positive passes and fifteen copied negative controls reject for intended missing-module, exact-manifest and truncated-assembly errors. The caller and actor are rehashed after replay and controls. Genuine-reference compilation followed by RPF execution does not execute Microsoft WPF.

## Retained tool evidence and archive limits

Fresh tool inventory binds actual handwritten/generated sources, projects, strict build logs, DLL/PDB hashes and execution receipts for the bounded launcher, PDB reviewer, coverage tool, metadata extractor, shared gate and official runtime importer. Binary files remain excluded. This is fresh build/execution inventory, not the vanished v1781 tool-PDB source proof; no historical generated source or tool binary identity is claimed. The distinction does not weaken the complete current product PDB/source proof.

The archive retains fixture/caller/oracle/tool sources, current build/run/control receipts, raw coverage, frozen CSV, selected and full metadata outcomes, physical actor hashes, complete product-source proof and restore evidence. Source-only scans reject compiled members and binary archives. All payload, product-document, snapshot-source and tool-source hashes are checked after a fresh extraction. Aggregate payload is below 30 MiB and compressed archive below 10 MiB.

Mutable setters replace previous init setters and change their emitted binary signature; old RPF-preview consumers must recompile. No native ABI, ICC implementation, complete Color API, whole-framework test result, Windows WPF execution, brush formatting, rendering or animation parity is claimed. Existing rendering consumers may reconstruct linear channels from bytes and lose precision.

## Independent acceptance review

The [independent archive review](independent-review.md) passes final archive `ab639b23ddea1ebfdb3c2d98a39fd9ac204e40766f558d778477b52dcfd37689`. All 1,796 payload hashes, 1,145 product-document mappings, 1,145 snapshot mappings, 39 tool-source entries and 26 public-fixture entries verify. Earlier reproduction findings are resolved; raw execution evidence remains unchanged.
