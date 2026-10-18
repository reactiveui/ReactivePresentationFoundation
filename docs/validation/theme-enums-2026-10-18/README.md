# Theme enum validation packet — 2026-10-18

Status: all six strict four-target builds and all seven selected reference/runtime metadata comparisons pass. Scope is seven enum declarations, six physical owners and 51 literals. This packet supports review of a pure declaration section independently of the separate SDK33 admission section. It does not establish SDK selection, produced packages, genuine caller compilation, theme controls, rendering or backend behavior.

## Actual results

| Gate | Observed result | Retained evidence |
| --- | --- | --- |
| Six strict Release project builds across net8.0/net9.0/net10.0/net11.0 | All six exit 0, each reports 0 warnings and 0 errors; all 24 owner/TFM outputs shown | `evidence/build-{Aero,Aero2,AeroLite,Classic,Luna,Royale}/{receipt.json,stdout.log,stderr.log}` |
| Seven net10.0 candidate enums versus genuine reference 10.0.13 | All seven extract/compare exit 0; exact complete contract equality | `evidence/metadata/results.tsv`, `reference.json`, `candidate.json`, `compare-reference.json` per owner/type |
| Seven net10.0 candidate enums versus genuine implementation 10.0.13 | All seven extract/compare exit 0; exact complete contract equality | Same tree: `runtime.json`, `compare-runtime.json` |
| Candidate executable coverage applicability | Whole-assembly proof reports zero MethodDefs and zero executable bodies for each candidate; executable line/branch denominators N/A | Seven `candidate.json` proof objects (Luna's assembly appears twice) |
| Metadata run | Actual bounded receipt exit 0 without timeout | `evidence/metadata-run/` |
| SDK33 selection, packages, feed acceptance, missing-source cases and genuine consumer compilation | Pending separate root verification | No success claimed |
| All-four-TFM metadata comparison | Pending beyond the actual net10.0 comparisons above | Build success is not metadata parity proof for the other TFMs |
| Evidence integrity | Root checked current source snapshots and refreshed the packet hash manifest | `SHA256SUMS` |

The metadata tree contains 21 raw extraction JSON files, 14 comparison JSON files and 35 corresponding stderr logs, plus the original targets/results TSVs. Each comparison reports `passed: true`, `rawEqual: true`, and exact complete contract equality without attribute, COM, assembly identity or field normalization. The gate compares complete symbolic contract objects, including canonical physical assembly identity/version/culture/full public key/flags, enum backing/base types, interfaces, generic metadata, enum/field raw attributes, modifiers, constants and signatures. Repeated `ScrollGlyph` names are compared separately by owner; AeroLite retains three members and values 0/1/2.

`tools/run-theme-enum-metadata-v3410.sh` is the actual root-run script. `tools/enum-metadata-gate/` retains its C# source/project and original tool notes; `evidence/gate-build/` retains the successful strict rebuild receipt/logs targeting `/tmp/enum-metadata-gate-v3158`. Original tool/source notes and absolute paths in retained evidence describe their historical capture context, not current acceptance status. The gate performs metadata inspection without executing candidate or genuine WPF assemblies. Linux metadata evidence does not establish Windows behavior.

## Source and licensing

`source/current/` snapshots all six current projects: 31 files comprising seven declaration sources, six project files, six package READMEs, six notices and six full upstream MIT licenses. These are the styled v3395 declarations used by the actual project builds. Root checked the snapshots against the declaration sources selected for this commit.

`source/original/` retains the complete v3268 source preparation packet: seven full upstream source files, seven original extracted declaration proposals, original full `LICENSE.TXT`, original `SHA256SUMS`, provenance README and raw input/inventory evidence. Its historical missing-owner and pending-result statements describe that earlier preparation stage. Source is pinned to dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, beneath `src/Microsoft.DotNet.Wpf/src/Themes/`.

The original five `ScrollGlyph.cs` proposals were byte copies of upstream. Original `ClassicBorderStyle` retained upstream `ClassicBorderDecorator.cs` license lines 1–2 and enum documentation/declaration lines 12–106, adding a namespace close; original `ThemeColor` similarly retained Luna `ButtonChrome.cs` lines 1–2 and 12–22. Full source files remain available for verification.

Current product sources differ from those upstream presentations. The v3395 correction retains upstream license headers, adds repository headers, uses file-scoped namespaces, regularizes summary punctuation/spacing and whitespace, and documents ThemeColor members. Public enum names, owner identities, member names/order/implicit values and attribute absence are preserved. Current sources must not be described as byte-for-byte upstream copies. `source/style-review-v3395.md` retains the review rationale; its pending gates are historical and superseded only where actual results above exist.

Each current project's full `DOTNET-WPF-LICENSE.txt` and `NOTICE.txt` are retained, and each project marks both for NuGet packing. Successful packing remains pending. Full source licensing is also retained at `source/original/LICENSE.TXT`; genuine runtime package licensing is retained separately at `evidence/runtime-authority/LICENSE`.

## Genuine authority and reproducibility

Reference authority is Microsoft.WindowsDesktop.App.Ref 10.0.13, `ref/net10.0`. Original path/hash/length records are in `source/original/evidence/genuine-owner-inputs.json`; each raw reference extract independently records input SHA256 and MVID. Core resolution is pinned to Microsoft.NETCore.App.Ref 10.0.13; raw extracts retain its path/version/package SHA256.

Implementation authority is Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13, extracted from `/tmp/genuine-wpf-runtime-v2169/official-runtime.nupkg`, SHA256 `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2`. Entries are under `runtimes/win-x64/lib/net10.0/`. `evidence/runtime-authority/` retains the unmodified full license, nuspec, provenance README and original `authority.sha256` for all six DLLs and package metadata. The nuspec identifies Microsoft, MIT and dotnet/dotnet commit `4099f83977f4d29604a9aeb971fb0a7bc1d5f699`. Package signature/SHA512 verification was not performed by the original extraction task.

Genuine DLLs are deliberately not duplicated here. Their retained original paths/hashes plus raw metadata extracts preserve the exact inputs and inspected output; re-execution requires restoring those pinned inputs and the toolchain at the paths in the retained script. Source and receipts retain original absolute paths to avoid altering raw evidence. All packet bytes are preserved by `.gitattributes`; root verified the SHA-256 manifest after final review. No managed execution, builds, tests, Git operations or live repository writes were performed during this documentation assembly.
