# Key family validation

This harness validates `System.Windows.Input.Key`, `KeyConverter`, and `KeyValueSerializer` against canonical WindowsBase declarations and genuine public managed behavior. The accepted result is the independent **root v12 review, 2026-10-16**, not the supplementary source fixture or the worker's earlier runs.

## Accepted scope and results

| Check | Root result |
| --- | --- |
| Canonical typed public observations | 954/954 equal, unchanged caller |
| Focused tests | 4/4, collector and plain runs |
| Whole `KeyConverter.cs` and `KeyValueSerializer.cs` executable lines | 67/67 (100%) |
| Whole files' executable branches | 181/181 (100%) |
| `Key` executable coverage | N/A: zero PE methods, zero PDB sequence points |
| Public metadata for all three types | Match, including attribute constructor signatures |
| Prelaunch identity and postcollector restoration | Passed for every tracked original/copy DLL/PDB and caller |

The coverage gate uses one unfiltered actual-DLL Cobertura report with no module/source/member collection filters, source embedding, or report merging. The gate selects the complete two executable files, with no ranges. Whole-assembly collector summary percentages have a different denominator and are not these scoped results.

`Key` moved from generated PresentationCore into its canonical WindowsBase owner to avoid a WindowsBase-to-PresentationCore dependency cycle for converter/serializer discovery. Only its schema enum entry was removed. Canonical enum names and values are unchanged. Genuine runtime alias field order is retained; the reference stub sorts equal-value aliases differently. Metadata comparison sorts named declarations while behavioral rows independently check the resulting formatting.

Both `TypeConverterAttribute` and `ValueSerializerAttribute` on `Key` use **Type-valued constructor overloads**. An initial blob-only inference was incorrect because the string and Type payloads can be identical. The final reader retains constructor signatures, and the comparison checks them with full public/protected declaration metadata: flags, bases, interfaces, methods, fields/constants, parameter names/defaults/attributes, and nullability. Focused discovery tests additionally assert both Type constructors and canonical facade forwarding.

## Evidence locations

- Root summary: [`../../artifacts/root-key-family-review-v12.log`](../../artifacts/root-key-family-review-v12.log).
- Root acceptance and exact child invocations: [`records/root/product-verification.json`](records/root/product-verification.json).
- Coverage counts, report SHA, complete source hashes: [`records/root/product-coverage-receipt.json`](records/root/product-coverage-receipt.json).
- Unfiltered raw report: [`records/root/coverage.cobertura.xml.gz`](records/root/coverage.cobertura.xml.gz). Root child/test logs: [`records/root/orchestration.log.gz`](records/root/orchestration.log.gz).
- Declaration-only proof: [`records/root/enum-declaration-proof.json`](records/root/enum-declaration-proof.json).
- Canonical reference and actual metadata: [`records/root/reference-metadata.json`](records/root/reference-metadata.json), [`records/root/product-metadata.json`](records/root/product-metadata.json), and [`records/root/caller-metadata.json`](records/root/caller-metadata.json).
- Genuine and actual rows: [`records/root/oracle.json`](records/root/oracle.json) and [`records/root/product-observations.json`](records/root/product-observations.json).
- Frozen original/source pins: [`records/root/prelaunch-pins.json`](records/root/prelaunch-pins.json). Runner copies: [`records/root/runner-copy-pins.json`](records/root/runner-copy-pins.json). Immutable expected test identities: [`records/root/test-prelaunch-pins.json`](records/root/test-prelaunch-pins.json).
- Loaded runtime evidence: [`records/root/collector-runtime-evidence.json`](records/root/collector-runtime-evidence.json) and [`records/root/plain-runtime-evidence.json`](records/root/plain-runtime-evidence.json).

Generated HTML, test binaries, and intermediate build directories are not evidence to commit. Worker records remain separate from independent root records.

Root producer build logs are retained in [`records/product-build`](records/product-build): [WindowsBase](records/product-build/wb-build.log), [PresentationCore](records/product-build/pc-build.log), [WindowsBase facade](records/product-build/facade-build.log), and the [downstream PresentationFramework composition](records/product-build/pf-build.log). All passed with zero warnings/errors, in 18.60, 28.06, 5.92, and 54.79 seconds respectively. The directory also retains complete source/dependency prebuild hashes, postbuild checks, and [`actor.sha256`](records/product-build/actor.sha256); these are the build guards for the frozen composition, separate from the runtime acceptance pins.

## Frozen identities

Actor directory: `artifacts/input-converters-wb-composed-v12/actor`.

| Input | SHA-256 |
| --- | --- |
| `src/RPF.WindowsBase/Key.cs` | `150f23a6bae0d297d0f3bea4b868485d39d132ae44ecedf60166866b2679c4a6` |
| `src/RPF.WindowsBase/KeyConverter.cs` | `3782e0ef510116813dca7d97ebdfcb5fb97c5559769c8fb528b636d3cbd51a34` |
| `src/RPF.WindowsBase/KeyValueSerializer.cs` | `caea89eae0a917b9fc30a1a33e4df9f077d8aa4c17f1db7083db851c92172ba4` |
| Actual `RPF.WindowsBase.dll` | `8cc8e8c6ca1b5e5ec919a07d6ec3fbdb875949affad2f786800050cc0de42512` |
| Actual `RPF.WindowsBase.pdb` | `db7d13839e497227547d2bde748f3fe1927460c0a24939c7011502651ccc5187` |
| Unchanged canonical `KeyConverter.Genuine.dll` caller | `51869acb248a60e5dc1b47f348ddc9d9c7749b6aafdedd6dddfa71d5e93d8c2f` |
| Genuine oracle `WindowsBase.dll` | `1bbb63072d40ee2c40792b20866742fed08283ef5484b1e344c4f24c3caac713` |

Actual product MVID: `84908683-bade-46e2-80a4-63ecf82e9572`. Schema and facade hashes are retained in the prelaunch receipt. The launcher is independent of the runner: it hashes the frozen actor and canonical caller before launching, checks runner copies against those originals, and gives tests expected runtime paths and MVIDs. Collection may temporarily rewrite runner DLL/PDB bytes; loaded identity assertions use prebound paths/MVIDs. After collection, every tracked original and runner copy must again match its prelaunch hash. The plain rerun additionally checks pristine loaded hashes.

## What the tests exercise

`Genuine/Calls.cs` is compiled against canonical 10.0.13 references and replayed unchanged against the genuine managed oracle and actual product. Rows cover capabilities with null, valid, invalid, and hostile contexts; every enum value and alias; whitespace, numeric and comma-separated parsing; cultures; unsupported/null/wrongly boxed inputs; discovery; serializer delegation and boundaries; and exception type, message, and argument parameter.

Alias boundary rows replace each character with an invalid character and test truncation, appended characters, and lowercase aliases. These distinguish complete tokens from near matches and were rerun against the genuine oracle. Focused tests also cover consumer configuration roundtrips, derived converter exception identity, serializer capability bounds, public declarations, oblivious nullable metadata, discovery attributes, facade forwarding, and independently pinned runtime identity.

Public managed WindowsBase execution is genuine behavioral evidence here. No PresentationCore native execution claim is needed for this family. Metadata expectations come from `Microsoft.WindowsDesktop.App.Ref` **10.0.13**, not executable reference stubs. Public MIT WPF **v10.0.0** C# guidance was inspected after the public oracle; [`records/source-guidance-provenance.json`](records/source-guidance-provenance.json) records both source URLs/hashes and license URL/hash. Retained official source and license files provide attribution. No Microsoft private state or method body inspection is part of this evidence.

## Preserved failures

The initial worker coverage run failed at 67/67 lines and **163/181 branches (90.06%)**, below the 98% gate. Its raw log and report remain under `records/worker-failed-coverage*`; the final expanded public alias-boundary matrix reached 181/181 in a fresh unfiltered run. This failed report was neither merged nor used as acceptance evidence.

[`records/development-failures.txt`](records/development-failures.txt) also retains source-fixture assembly resolution, missing System.Xaml reference, analyzer, and alias-order corrections. Initial build failure logs remain separately labelled. The historical 653-row source-linked observation result is supplementary only. Narrow conditional compatibility suppressions preserve canonical enum names and parameter names; Release metadata excludes them. The corrected attribute constructor inference is documented above rather than silently treating blob equality as constructor equality.

## Root rerun

The producer actor must already exist and remain frozen. Root owns producer builds; this command builds only the independent focused validation runner and executes the verifier's recorded children:

```bash
cd /workspace/ReactivePresentationFoundation
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
COMPlus_ReadyToRun=0 /workspace/toolchains/dotnet/dotnet \
  validation/KeyConverter/Verify/bin/Release/net10.0/Verify.dll \
  /workspace/ReactivePresentationFoundation \
  /workspace/ReactivePresentationFoundation/artifacts/input-converters-wb-composed-v12/actor \
  /workspace/ReactivePresentationFoundation/validation/KeyConverter/records/root
```

Prerequisites are the built `Metadata`, `Probe`, `Genuine`, and `Verify` validation projects and the shared `ChangedCodeCoverage` gate. `product-verification.json` records exact child arguments and exit codes. Reruns must use separate runner/records directories if another collector is active and must preserve the frozen root receipt before replacing it. These docs were prepared by inspecting retained evidence; no builds or tests were run for the documentation change.

See [the behavior guide](../../docs/key-conversion.md) for consumer-facing details. This dated acceptance covers this key family only.
