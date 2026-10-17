# READY for root-owned actual acceptance — V208

Preparation is complete. Only the isolated Pack helper was compiled/run (zero warnings/errors); it packaged unchanged frozen artifacts, verified their pins and parsed eight authored C# files for syntax. No product, Focused, Launcher, Coverage or product-test compilation/execution occurred. Actual parity, coverage, analyzer/build and regression acceptance remain root-owned. Files outside this new directory were read only.

The sole `[NotInParallel]` TUnit test invokes the unchanged frozen caller's authored **public `XamlAmbientAccessParityV188.Program.Collect(string)`** in the actual test process. Only genuine Main/Genuine guards are bypassed, as explicitly allowed in original REPRODUCE. No frozen rebuild, Microsoft private call, product private call, method-body inspection, replacement assembly, Python or JavaScript is used. The original Evidence/Program.cs verifier compares `Rows` with `JsonNode.DeepEquals`; the new comparison does exactly that. No recursive error field or message is excluded. Every complete actual row and expected row remains retained. Required counts are **41 ordered unique IDs, 26 returns and 15 throws**. The launcher independently repeats exact comparison and checks collection occurred in its sole child process.

## Immutable pins

Frozen/manifest.json seals all 22 other recursive fixture files and the exact original source/build/generated-PDB-document/evidence paths; additions/removals fail. Source copies preserve every original PDB document checksum. Guard verifies original caller full PE/PDB hashes, MVID, CodeView GUID/age/path/stamp, portable PDB ID and source-checksum set. Actual PE/PDB pairing checks GUID, age and stamp. Never refresh pins to accommodate an edit.

| Input | SHA-256 / identity |
|---|---|
| Fixture manifest | `c9ce1b21f0b19c61f14e49c70fd3193598f35ebe70c2dddd22c31227f734b0ec` |
| Expanded expected.json | `87414c3452e5fd367563e8e23b5c3f0f21a92a5b600dce996f30dfb46906ace5` |
| Complete ordered IDs | `e3ce0eeb911baa557c4503dafa094b6987dfa6479706633a17e661f237059130` |
| Caller DLL | `d1a4c9af7e9ad6889be8689257697fd1c529e94af38e0386b50c69c2ab352f1e` |
| Caller PDB | `6cfbacffabceebab5036c0dc25e666c619c6a6d9d7599cb93390154c374af19f` |
| Caller MVID | `44121ad3-1d3e-44a5-8a59-cf761edc659b` |
| Caller CodeView GUID / age | `cd89be6f-976f-488e-a3c1-2769325ae854` / `1` |
| Original identity JSON | `ac1aeb94c9892bfe9bdc7cdad2fdbb8d164fcc574c10ce8a36fbbc79c0416193` |
| Original genuine.json.gz | `2a3ab8a12bc9cab69c549f7bb720a1497eadd81695e9b60a822c19f3b40082ed` |
| Original exact verifier source | `51b73b0dd73cca98b4cd3b5bd9fa39854f7e759652f4b7406c0d0699ab756507` |
| Full genuine net10 Extensions asset | `54163aef0b78412550c50ffe0826e53b6f39dd3cc718d1eb9d16b73c27fd75f9` |

Extensions must retain `System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51`. This harness targets the actual **net10** actor and the reviewed full official .13 Windows runtime asset, without modifying it. The 41 genuine observations remain the original full official Desktop .12 results. AccessLevel is upstream external executable code, with no new RPF implementation or RPF own-coverage claim. Native/security enforcement remains outside this managed corpus.

## Root commands

Root first builds the actual product with the reviewed Extensions boundary and promotes the two actual declarations. Prepare a fresh independent actor at `/workspace/scratch/ambient-v208-actor` from the final complete net10 actual product output, preserving all closure files and matching System.Xaml.pdb. At least System.Xaml, WindowsBase, RPF.WindowsBase, RPF.Core and System.Windows.Extensions are required. Never place genuine System.Xaml/WindowsBase or the frozen caller in actor. Product source path must be the exact checkout in the actor PDB; commands below use `/workspace/ReactivePresentationFoundation`.

Actor, runner, fixtures, launcher, reference-props, results and receipts use separate fresh external trees. `Pack references` enumerates **every managed actor DLL** into explicit full-identity `Private=true` references, plus independently checked identity/SHA/MVID JSON. Native helper DLLs are copied and byte guarded without requesting managed MVIDs. Every managed actor and caller must also appear in generated Focused.deps runtime assets. There is no product ProjectReference or frozen source compilation.

```bash
export DOTNET_PROCESSOR_COUNT=2
mkdir -p /workspace/scratch/ambient-v208-fixtures /workspace/scratch/ambient-v208-references
cp -a /workspace/ReactivePresentationFoundation/validation/XamlAmbientAccessActualV208/Frozen/. /workspace/scratch/ambient-v208-fixtures/
/workspace/toolchains/dotnet/dotnet /workspace/ReactivePresentationFoundation/validation/XamlAmbientAccessActualV208/Pack/bin/Release/net10.0/XamlAmbientAccessPackV208.dll references /workspace/scratch/ambient-v208-actor /workspace/scratch/ambient-v208-references/actor.props
/workspace/toolchains/dotnet/dotnet build /workspace/ReactivePresentationFoundation/validation/XamlAmbientAccessActualV208/Focused/Focused.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -p:CandidateDir=/workspace/scratch/ambient-v208-actor -p:FixtureDir=/workspace/scratch/ambient-v208-fixtures -p:ActorReferencesFile=/workspace/scratch/ambient-v208-references/actor.props -o /workspace/scratch/ambient-v208-runner
/workspace/toolchains/dotnet/dotnet build /workspace/ReactivePresentationFoundation/validation/XamlAmbientAccessActualV208/Launcher/Launcher.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -o /workspace/scratch/ambient-v208-launcher
/workspace/toolchains/dotnet/dotnet /workspace/scratch/ambient-v208-launcher/XamlAmbientAccessLauncherV208.dll /workspace/scratch/ambient-v208-actor /workspace/scratch/ambient-v208-runner /workspace/scratch/ambient-v208-fixtures /workspace/ReactivePresentationFoundation/validation/XamlAmbientAccessActualV208 /workspace/ReactivePresentationFoundation /workspace/scratch/ambient-v208-references/actor.props /workspace/scratch/ambient-v208-receipts/plain /workspace/scratch/ambient-v208-results/plain
/workspace/toolchains/dotnet/dotnet /workspace/scratch/ambient-v208-launcher/XamlAmbientAccessLauncherV208.dll /workspace/scratch/ambient-v208-actor /workspace/scratch/ambient-v208-runner /workspace/scratch/ambient-v208-fixtures /workspace/ReactivePresentationFoundation/validation/XamlAmbientAccessActualV208 /workspace/ReactivePresentationFoundation /workspace/scratch/ambient-v208-references/actor.props /workspace/scratch/ambient-v208-receipts/coverage /workspace/scratch/ambient-v208-results/coverage --coverage --coverage-output-format cobertura --coverage-output /workspace/scratch/ambient-v208-results/coverage/coverage.cobertura.xml
/workspace/toolchains/dotnet/dotnet build /workspace/ReactivePresentationFoundation/validation/XamlAmbientAccessActualV208/Coverage/Coverage.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -o /workspace/scratch/ambient-v208-coverage-gate
/workspace/toolchains/dotnet/dotnet /workspace/scratch/ambient-v208-coverage-gate/XamlAmbientAccessCoverageV208.dll /workspace/scratch/ambient-v208-results/coverage/coverage.cobertura.xml /workspace/scratch/ambient-v208-receipts/coverage-manifest.json /workspace/ReactivePresentationFoundation /workspace/scratch/ambient-v208-receipts/coverage-gates.json
```

The launcher owns the results option and accepts only the shown optional coverage arguments. Filters, settings and list-only modes reject. Candidate execution removes COMPlus_ReadyToRun instead of inheriting the genuine-only override. Each results directory must be fresh. Root alone executes the above actual builds/tests.

Before collection, the launcher checks complete actor/caller source-to-runner bytes/SHA/MVID, full explicit managed reference/deps closure, Extensions owner/hash, actual DLL/PDB pairing, all runner managed MVIDs, source hashes and full recursive actor/runner/fixture inventories. During instrumentation the test hashes **immutable actor/fixture/product/harness/reference source only** and checks **loaded runner paths/MVIDs only**. Frozen Collect's in-flight SHA observations are retained evidence, never instrumentation byte guards. Before/after owner paths, full names, MVIDs and ALCs remain in audit. A **180-second process-tree watchdog** kills the entire collector tree. After collection the launcher proves source/manifest equality, complete recursive inventory equality including additions/removals, complete restored bytes/SHA/MVIDs and exact full rows. Process exit alone never suffices.

Artifacts: `-manifest.json`, `-audit.json`, `-audit.json.actual.json`, `-audit.json.comparison.json`, `-restoration.json`, `-tunit.stdout.txt`, `-tunit.stderr.txt`, and external TUnit results/coverage. Failures retain observation errors in restoration when possible.

## Coverage and metadata are separate gates

Coverage uses one unfiltered report and requires **whole new AmbientPropertyValue.cs >=98% executable lines AND >=98% branches**, with actual paired PE/PDB/source checksum proof and every PDB executable sequence-point start line included in the denominator. No exclusions or filtered reports. Keep all existing global gates separately. If final code expands/splits executable implementation, expand coverage scope before collecting.

The same root-owned gate records actual paired PE/PDB declaration N/A proof: IAmbientProvider has exactly **FIVE abstract MethodDefs**, each RVA=0 and zero PDB sequence points (not zero methods). The actual PE has exactly one AccessLevel forwarder to the full genuine owner and no local AccessLevel TypeDef. The forwarder source has zero executable sequence points and declaration-only N/A. PDB may omit a purely declarative document; that absence is reported while its immutable source hash is retained. Upstream AccessLevel is external and receives no invented RPF own-coverage denominator.

Strong metadata remains the existing, unchanged V188 exact engine; this harness does not replace its serializer/comparator/raw signatures. Root must separately compare actual output: exactly 3 scoped types and 18 rows (5 IAmbientProvider, 5 AmbientPropertyValue, 8 physically forwarded AccessLevel), without `--compare-source` owner exemption. Engine/source/profile pins are in `records/strong-metadata-inputs.sha256`.

```bash
/workspace/toolchains/dotnet/dotnet /workspace/ReactivePresentationFoundation/validation/XamlAmbientAccessParity/Evidence/bin/Release/net10.0/XamlAmbientAccessParity.EvidenceV188.dll restore /workspace/ReactivePresentationFoundation/validation/XamlAmbientAccessParity/records/archive-manifest.json /workspace/scratch/ambient-v208-metadata-restore
/workspace/toolchains/dotnet/dotnet /workspace/ReactivePresentationFoundation/validation/XamlAmbientAccessParity/Metadata/bin/Release/net10.0/XamlAmbientAccessParity.MetadataV188.dll /workspace/scratch/ambient-v208-actor/System.Xaml.dll > /workspace/scratch/ambient-v208-receipts/actual-metadata.json
/workspace/toolchains/dotnet/dotnet /workspace/ReactivePresentationFoundation/validation/XamlAmbientAccessParity/Metadata/bin/Release/net10.0/XamlAmbientAccessParity.MetadataV188.dll --compare /workspace/scratch/ambient-v208-metadata-restore/records/canonical.json /workspace/scratch/ambient-v208-receipts/actual-metadata.json > /workspace/scratch/ambient-v208-receipts/metadata-comparison.json
```

Preparation reproduction is limited to building Pack.csproj with the isolated settings above, then its `verify Frozen` and `syntax HARNESS` modes. Preparation receipts: `records/isolated-pack-build.txt`, `records/fixture-verification.txt`, `records/syntax-only.txt`, `records/frozen-files.sha256`, `records/harness-source.sha256`. No actual product parity or coverage result is claimed here.
