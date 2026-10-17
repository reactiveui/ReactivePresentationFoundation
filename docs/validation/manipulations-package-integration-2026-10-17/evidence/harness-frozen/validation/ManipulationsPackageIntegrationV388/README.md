# Manipulations package integration V388 — prepared, HOLD

This is a fresh source-only adaptation of the validated V321 harness. No build, test, feed creation, coverage collection, Git operation or product edit was performed to prepare it. There is no passing result, coverage percentage, final package version or signature/trust claim. `validation/RibbonPackageIntegrationV321` and its original twenty-package evidence remain unchanged.

The root coordinator must finish and freeze the applied V383 integration source, preserve the previous twenty-package feed, commit the final product source as required by the release workflow, and produce the genuine twenty-one-package feed before this harness is run. The feed version is read from its actual aligned nuspecs; no version is assumed here. `prepare` rejects a twenty-package feed and requires the original twenty IDs plus `RPF.Input.Manipulations`.

The positive fixture copies all actual feed bytes. Its Manipulations assets must be exactly `lib/{net8.0,net9.0,net10.0,net11.0}/System.Windows.Input.Manipulations.dll`, with name `System.Windows.Input.Manipulations`, assembly version `10.0.0.0`, neutral culture, the ECMA public key `00000000000000000400000000000000`, and the PublicKey flag. Each must contain `System.Windows.Input.Manipulations.Manipulator2D` and match the corresponding root-built `src/RPF.Input.Manipulations/bin/Release/<tfm>/System.Windows.Input.Manipulations.dll` byte for byte. The four genuine Extensions payload hashes retain V321's unchanged approval policy. No generated PE or package enters the positive feed.

The prepared unfiltered suite has 50 cases: the 19 V321 cases adapted for the twenty-one-package set, 12 Manipulations package/owner/identity/malformed-PE negatives, 18 exact-DLL-path negatives, and an added Release duplicate-file negative. These are counts of prepared cases, not execution results. Every identity `&&` term is independently false in a minimal public metadata PE used only in a copied negative fixture. Path cases remove or duplicate each canonical TFM asset, insert extra lib/tools/ref/runtimes assets, and vary directory, filename and extension case. Previous Ribbon and genuine Extensions negative cases remain present.

The separately compiled actual `InspectPackages.dll` and `Release.dll` entry points are invoked without discovering or invoking private product helpers. The test assembly never compiles their source. `Actors/` supplies independent executable projects that compile the exact repository tool files with portable PDBs. The guard binds each actor's CodeView/PDB identity, MVID and SHA256, and binds the PDB's SHA256 source document checksum to current product source. It hashes the complete feed file set, pristine fixture, harness source and product registration/source inputs before and after collection. It does not hash actor DLLs while the static collector may instrument them; the post-check must run only after the collector process exits and must prove pristine restoration.

Release verification uses fixture-only unsigned-package command-protocol recorders with a fake all-`A` Certum fingerprint. It proves twenty-one package verifier calls, the exact digest multiset/count of all selected owned payloads, all four actual Manipulations TFM assets, previous owned-name alternatives and exclusions including genuine Extensions. It does not establish signatures, trust, signing, credentials or publishing. The Focused executable must be launched as its apphost (`UseAppHost=true`); launching `dotnet Focused.dll` can bypass the recorder through Unix fixed executable-directory search. Both recorders require their kernel `/proc/<ppid>/exe` to equal the recorded fixed apphost process path, and save PID/PPID/executable evidence separately from their protocol log.

`run-collection.sh` launches that apphost unfiltered under a 180-second external watchdog (5-second termination grace), records exact arguments and pre/post input/apphost hashes, and samples kernel process parentage, executable links and command lines. Raw TUnit output remains in `collection.log`; every case writes its own actor result and protocol observation. A watchdog timeout or missing lineage/protocol evidence is a failure/HOLD requiring diagnosis, not a retry to discard.

`changed-lines.json` intentionally starts empty. After the final product source is frozen, the Driver's `pin` command resolves actual line positions and writes the manifest plus `scope-pins.json`. It includes the entire new `ManipulationsPackageInspector` class, entire `ManagedAssemblyInspector.ValidateManipulations`, inserted managed-owner branch and call, package-set edits, and the entire changed `Release.OwnedPayload` method. The root coordinator must reconcile that selection with the final baseline diff, retaining every changed executable line; the registration literals in Build and SDK tests are frozen data changes. If product source changes afterward, rebuild actors and explicitly regenerate/review pins and all evidence. Never narrow ranges to covered lines.

After collection, `coverage-proof` verifies that every visible selected portable-PDB sequence-point **start line** appears in class-level Cobertura lines, including unexecuted points. It supplements the existing independent `ChangedCodeCoverage` gate, which must report at least **98% lines AND 98% branches** for a single unmerged report. Do not configure source/member exclusions or merge reports. A complete report is not itself a passing threshold result; retain both receipts and the final baseline/diff/source snapshots.

Root commands below are a preparation recipe only. Run from the repository after the genuine twenty-one-package pack finishes and source/build edits settle. Set `feed` to that actual fresh pack and `evidence` to a new path outside it; do not use the old twenty-package feed. The root retains ownership of product builds and packing.

```bash
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
repo=/workspace/ReactivePresentationFoundation
h="$repo/validation/ManipulationsPackageIntegrationV388"
feed=/absolute/path/to/actual-new-21-package-feed
evidence=/absolute/path/to/new-v388-evidence

dotnet build "$h/Driver/Driver.csproj" -c Release
dotnet "$h/Driver/bin/Release/net11.0/Driver.dll" pin "$repo"
# Reconcile changed-lines.json and scope-pins.json against the final baseline diff.
dotnet build "$h/Actors/InspectPackages/InspectPackages.csproj" -c Release
dotnet build "$h/Actors/ReleaseCli/Release.csproj" -c Release
dotnet build "$h/Focused/Focused.csproj" -c Release
dotnet build "$repo/validation/ChangedCodeCoverage/ChangedCodeCoverage.csproj" -c Release
dotnet "$h/Driver/bin/Release/net11.0/Driver.dll" prepare "$repo" "$feed" \
  "$h/Actors/InspectPackages/bin/Release/net11.0/InspectPackages.dll" \
  "$h/Actors/ReleaseCli/bin/Release/net11.0/Release.dll" "$evidence"
bash "$h/run-collection.sh" "$evidence/inputs.json" \
  "$h/Focused/bin/Release/net11.0/Focused" "$evidence/results"
# Always run post after the collection process exits, including on collection failure.
dotnet "$h/Driver/bin/Release/net11.0/Driver.dll" post "$evidence/inputs.json"
dotnet "$h/Driver/bin/Release/net11.0/Driver.dll" coverage-proof \
  "$evidence/inputs.json" "$evidence/results/coverage.cobertura.xml" "$evidence/pdb-visible-lines.json"
dotnet "$repo/validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll" \
  --source-root "$repo" --manifest "$h/changed-lines.json" \
  --report "$evidence/results/coverage.cobertura.xml" --receipt "$evidence/changed-code-coverage.json"
```

Retain all failures and raw results. Any final result remains limited to this actual-CLI Linux partial-native integration profile (`--allow-partial-native`), public metadata negatives, selector behavior and command protocol. It does not replace the separate strict 14-row API gate, 17,088 genuine-oracle rows/whole-file Manipulator2D coverage, loader/SDK profiles, Windows coverage or full native completeness.
