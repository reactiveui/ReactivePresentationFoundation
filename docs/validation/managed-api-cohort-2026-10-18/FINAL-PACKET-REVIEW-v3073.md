# Independent sealed-packet review v3073

PASS for the source/proof packet, within the limitations below. No packet blocker found.

Reviewed only after root declared v3076 ready and supplied its hash. Independently extracted `/tmp/six-api-sealed-v3076/MANAGEDCOHORT-source-evidence.tar.gz` with ordinary tar into `/tmp/six-api-packet-review-v3073`.

Archive SHA256: `787912a55cc2ab99fd4dba68da8f7ca32220d93cac576c35feed380526db21e2`.
Actual size: **4,614,956 bytes**. Archive contains 2 directories and 2,006 ordinary files, no links or unsafe member paths. All 2,005 PAYLOAD-SHA256SUMS entries passed; the file inventory exactly matches the checksum inventory plus the checksum file itself. All three PREPARATION-SHA256SUMS entries passed. Verification output is retained in `payload-checksums.log` beside this review.

## Retention and identity

- 3,438 unique INPUTS aliases address 1,997 CAS blobs. Every mapped blob length was checked; all blobs were covered by the passing payload hashes. No nonempty CAS blob is classified binary; the sole empty blob is harmless. No symlink or unsafe logical alias was found.
- 1,715 frozen aliases: all 1,694 historical snapshot map rows match hash/length/CAS, and all 21 additional product-input hashes match. The historical map and snapshot checksum list correctly cover 1,694 historical files, not the additional 21.
- All 1,189 PDB document-instance rows exactly regenerate from the retained v3037 receipt and join the INPUTS alias/hash/length/CAS fields. Receipt records six verified modules with source counts 8, 154, 123, 5, 460 and 439. All twelve recorded module DLL/PDB hashes match the external actor omissions. Repeated original PDB paths retain separate numbered instances.
- 79 omission rows include exactly 42 actor DLL/PDB files. The 42 actor manifest entries match their omission hashes. Exactly three original actor manifests remain payload; their hashes also agree with the candidate comparison inputs. The packet makes no binary-complete closure claim.
- Genuine WPF authority is commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`; original tar hash `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` remains recorded. All 21 retained genuine source/license entries match the selected-source proof: six API sources, neutral PresentationFramework Strings.resx, thirteen XLF catalogs and original MIT license. Runtime MIT license and nuspec identify Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 and retain package provenance.

## Actual evidence

The unchanged original Cobertura XML is 10,828,740 bytes, SHA256 `10a956db483e5ac0784c55474d99af42679e1932c671daa6c7efc3541d220a1e`. Independent ordinary-shell counting of class-level line records, deduplicated by source path/line, agrees with v3038 over all seven whole files. All ranges are null; all seven source hashes match frozen source blobs.

| File | Covered lines | Covered branches |
| --- | ---: | ---: |
| ValidationResult | 14/14 | 8/8 |
| HierarchicalVirtualizationConstraints | 19/19 | 10/10 |
| HierarchicalVirtualizationHeaderDesiredSizes | 10/10 | 6/6 |
| HierarchicalVirtualizationItemDesiredSizes | 43/43 | 30/30 |
| DocumentPage | 35/35 | 10/10 |
| PageRange | 20/20 | 8/8 |
| PageRangeResources | 2/2 | N/A (0 denominator) |
| Total | **143/143** | **72/72** |

v3038 is re-evaluation of this retained report, not new instrumented execution. Original focused logs retain 97 plain passes, 96 covered behavior passes and one restored guard pass. Precoverage/restored manifest bytes are identical. The original focused fixture project and seven original fixture test sources are not established as recovered: this remains a reproduction gap, explicitly disclosed in RETENTION/REPLAY. The seven current MAIN test sources are retained distinctly and must not be presented as original fixture recovery.

Independently compared raw v3040 `.contract` trees: all six candidate contracts exactly equal genuine runtime; five equal genuine reference. DocumentPage reference differs solely by CompilerGenerated on add_PageDestroyed/remove_PageDestroyed, represented twice each across method/accessor views. The raw reference failure and exit 1 remain intact; runtime and other reference comparisons retain exit 0, without timeout. No attribute normalization was used.

v3043/v3050 actual receipts retain executable/args/cwd/time, exit 0 and no timeout. Raw observations report Linux .NET 10.0.13 and ReadyToRun=0: six cases over five value types, zero exceptions. Independently applying only hashA/hashB equality replacement reproduces the common archived normalized tree from each raw stream: exactly 30 pairs per stream and zero differences. Raw numeric hashes remain available. DocumentPage genuine behavior and PageRange.ToString genuine behavior are outside these observations; no absolute cross-process hash or Windows behavior claim follows.

## Integrated MAIN and replay boundaries

v3056 retains integrated context commit `490c2267bb5362be7e425b08b3227e480b18a992`. All 28 `main-source/` payloads (21 product/resource inputs and seven current tests) match its source pins and, at this review, compare byte-identically to their current physical origins. The additional PageRangeSelection.cs pin is context-only, outside the six-API packet source cohort.

v3060 strict integrated build retains exit 0, no timeout, zero warnings/errors, and actual command arguments with no analyzer/strictness suppression; retained Directory.Build.props enables TreatWarningsAsErrors and latest analysis. v3063 six actual class-filtered runs have 11 + 24 + 16 + 28 + 14 + 3 = **96 passes**, zero failures/skips, exit 0 and no timeout, using the integrated output directory and .NET 10.0.13 host. The earlier v3054 build timeout is preserved separately (exit 137, TimedOut=true, 180-second bound). These records do not constitute a new post-seal build or new managed PDB inspection.

The packet retains standalone recovered helper project/source inventories and standalone oracle projects, plus current build policy/project/schema inputs. Reviewed replay.sh resolves CAS from its own packet directory and treats physical origins as data; byte reconstruction requires no historical filesystem, network, omitted binaries or managed execution. Its checksum and per-selected-blob length/hash checks operate against packet-relative files. Full managed reproduction still requires omitted actor/runtime/reference/toolchain dependencies; archived commands with historical paths need explicit reviewed relocation. The exact original focused fixture remains unavailable.

This reviewer used ordinary shell inspection, checksum verification, jq/awk comparisons and tar extraction only. No authored/archived script, managed program, build, test, verification seal or Git command was executed; no live product or documentation was changed. Root alone owns archived replay/helper execution and publication. This PASS accepts retained evidence integrity and its stated bounded claims, not full WPF parity, binary reproducibility, fresh instrumentation, Windows/native behavior or recovery of lost fixture source.
