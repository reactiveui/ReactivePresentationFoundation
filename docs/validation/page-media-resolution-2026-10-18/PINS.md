# Page-media carrier documentation and authority pins

These SHA-256 values identify the inputs inspected while preparing documentation on 19 October 2026. They are byte identities, not build, test, coverage, metadata, package, or acceptance results.

## Current corrected source snapshot

| Repository path | Lines | Bytes | SHA-256 | Note |
| --- | ---: | ---: | --- | --- |
| `src/RPF.ReachFramework/PageMediaSize.cs` | 88 | 5,682 | `0f3b5f37f8ad8097c267adf230ae52b05747d3341a99b111326337d2152307c2` | Three corrected constructor summaries. |
| `src/RPF.ReachFramework/PageResolution.cs` | 89 | 5,615 | `24d45562eb84f2615a818746e91a9bf32ac89cc79200bc6238bf0af232ece9f3` | Three corrected constructor summaries. |
| `validation/ReachPrintValueCarriersParityV3726/ReachPrintValueCarriersParityV3726.csproj` | 16 | 621 | `51e66804758d5abbe1a8d918ba443a3f41813892cb42ad893ebe4acff63f121f` | Explicit four-target focused project; only `Contracts.cs` is compiled. |
| `validation/ReachPrintValueCarriersParityV3726/Contracts.cs` | 278 | 16,782 | `301727b88e0292dd89a9ff20ac7ef4b908e3f51e3857f44365ad7eccd903eae6` | Five authored focused tests at documentation snapshot. |
| `validation/ReachPrintValueCarriersParityV3726/Caller.cs` | 68 | 3,057 | `1f622c40944c50115128fa407c2e6cc48300cf3d32bbe6122ced90c4d257bb3b` | Shared official/candidate caller source. |
| `validation/ReachPrintValueCarriersParityV3726/CandidateCaller.csproj` | 16 | 623 | `95d7cc32e66edd50957b4b599f818a0740a222bfa3c34f66c02a39c9a752ba46` | Four-target candidate caller; source analyzers disabled to compile the exact shared caller. |
| `validation/ReachPrintValueCarriersParityV3726/GenuineCaller.csproj` | 31 | 2,021 | `75f3a3e43c3591c3de214ac049639ec0f8c10a1282558c645831ad44aba94ed3` | Pinned official-reference caller; source analyzers disabled to compile the exact shared caller. |
| `validation/ReachPrintValueCarriersParityV3726/changed-lines-page-media-size.json` | 8 | 111 | `60d8d07d060e3a655d8de63861dda2adf61e7754be0cae63e2e9de5f7edd2eca` | Complete-file selector, `ranges: null`. |
| `validation/ReachPrintValueCarriersParityV3726/changed-lines-page-resolution.json` | 8 | 112 | `277bd4be14ef186deb80c426625de3d46c48e1c99207696895a4af586ba58211` | Complete-file selector, `ranges: null`. |

The source snapshot is intentionally newer than the original v3893 phase-A payload hashes for the two carrier files, focused project, and focused tests. Root must bind final receipts to the final bytes rather than reuse pre-correction receipts.

## Corrected root-only harness inputs

| Input | SHA-256 | Correction |
| --- | --- | --- |
| Corrected `CallerMetadata/Program.cs` | `98f3d70d5ef6f1b55f24b5c036a0c4c72356e4854c24d2068f499c3b936d962f` | Renames the shadowed local and selects twelve carrier-owned constructor/getter MemberRefs; `ToString()` remains `System.Object`-owned. |
| Corrected `CarrierMetadata.csproj` | `7193e5bdbbc9e63c4c1fed7cdd712e357f42bb8489e4864d78d12cb66d883e16` | Retargets the tool from `net10.0` to `net11.0` for the SDK 11 metadata-load-context dependency. |
| Package caller `NuGet.Config` | `e0891b01ca13b5d8e6e09bf2e1de4b771e5459ecdf863de165539698029a8926` | Maps only `RPF.ReachFramework` to the isolated local source and `Microsoft.*` dependencies to NuGet.org. |

## Owner and package inputs retained from phase A

| Repository path | Lines | Bytes | SHA-256 |
| --- | ---: | ---: | --- |
| `src/RPF.ReachFramework/RPF.ReachFramework.csproj` | 14 | 765 | `434325ea1f604acdb6e2988a3d83abdea293ef2a1d24ec357042138dd2c8d05a` |
| `src/RPF.ReachFramework/README.md` | 19 | 4,553 | `c758d01e6fe8a6a315bcf84db297b40e6361fbdb63931334777ff13a1cdff6c4` |
| `src/RPF.ReachFramework/NOTICE.txt` | 71 | 3,884 | `0809f97706686df2359ab845e634499696e267dd4fc869b2071140e5e743a3a1` |

## Genuine authority

| Authority | SHA-256 |
| --- | --- |
| Pinned dotnet/wpf source archive at `4726a1a94599e1c2aa090f5326e2ca930f016c7d` | `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` |
| Archive member `PrintConfig/PrtTicket_Public_Simple.cs` | `469cb15e6155e69b6cdfa5bce9550d928ecd46fd981c0d7e6d90ca23d5b0c9e5` |
| Microsoft.WindowsDesktop.App.Ref 10.0.13 `ReachFramework.dll` | `e0778034b9a4f63dd36c01c0be81bd30eed44587094a63798d0283242e46e482` |
| Reference XML | `30c6d3b2e62983a90f5d7a93b760c1721053d2690e482efd13649fd368ef444c` |
| Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 `ReachFramework.dll` | `cf1d5720787ef5b35271db8a2b4a22cdbe7a6f7dba28ca69e293c8e1fe89d921` |
| Complete upstream MIT license | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |

`PageMediaSizeName` and `PageQualitativeResolution` retain their separately accepted ReachFramework enum authority. This carrier cohort consumes those local definitions and does not recertify or modify them.
