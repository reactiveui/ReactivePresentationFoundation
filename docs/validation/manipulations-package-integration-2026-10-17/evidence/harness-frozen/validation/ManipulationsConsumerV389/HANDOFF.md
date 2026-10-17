# Manipulations actual-package consumer V389 — source preparation; acceptance HOLD

This profile is source-only preparation. No Driver build, consumer restore/build/run/publish, SDK evaluation, native Windows, signer trust or release result is claimed here. Root alone executes the commands after producing the new complete twenty-one-package cohort. Do not use version `0.1.0-preview.0.515` or mutate any historical validation profile.

The separate root-verified genuine comparison has 17,088 behavior cases and scoped 100% coverage for the fourteen declared `Manipulator2D` rows. That evidence is not V389 consumer coverage. V389 performs a small independent actual-package public-call smoke check and preserves product acceptance HOLD.

Before the next pack deletes/recreates `artifacts/packages`, root must retain a complete byte-for-byte versioned snapshot of the old twenty-package version-515 feed and its hashes. Its historical mutable `artifacts/packages` path is then retired as a replay location; preserved archive bytes and original evidence stay unchanged. V389 does not rewrite old contexts, pin manifests, source profiles or receipts to point at a new feed.

The required matrix has exactly **60 named cases**:

| Scope | Cases | Actual evidence |
| --- | ---: | --- |
| `direct` PackageReference | 4 | restore, compile, run, publish, published run |
| `sdk-version` actual RPF.Sdk and RPFPortablePackageReference Version | 4 | restore, compile, run, publish, published run |
| `sdk-cpm` actual RPF.Sdk and RPFPortablePackageReference VersionOverride under real CPM | 4 | restore, compile, run, publish, published run |
| SDK UseWPF=true Portable app/library × Version/CPM | 16 | evaluation only, Compiled=false, Executed=false |
| SDK UseWPF=true WindowsWpf app/library × Version/CPM | 16 | evaluation only, Compiled=false, Executed=false |
| SDK command-line global Windows-TFM/UseWPF=true/Portable app/library × Version/CPM | 16 | normalization evaluation only, Compiled=false, Executed=false |

Every row covers `net8.0`, `net9.0`, `net10.0` and `net11.0`. The twelve positive projects set UseWPF=false and explicitly select only RPF.Input.Manipulations; they contain neither local ProjectReference nor a fake SDK. Headless SDK cases exercise both ordinary Version and actual CPM VersionOverride restore. SDK evaluation projects deliberately have no explicit Manipulations item, so presence must come from the real portable autoselection list. They also include one portable-only Ribbon item and one Windows-only Core item. Exact expected item lists verify app/library conditions, metadata and WindowsWpf absence. Actual package imports, archive origin and hash are independently checked. Bootstrap inclusion is observed only for portable WPF apps; those bootstrap graphs are expressly uncompiled and unexecuted.

Preparation requires an independently enumerated exact twenty-one-ID set at one version, not twenty-one arbitrary archives. It pins every actual feed archive SHA256. The new package must have four normal lib assets, no package dependencies, canonical name/version/neutral culture/full ECMA key, an actual per-TFM TargetFrameworkAttribute, exactly one public type and the current fourteen declared public member rows (one constructor, ten methods including accessors, three properties). Across all twenty-one packages there must be exactly one public Manipulator2D owner for each TFM and no competing forwarder. Its assembly references are limited to an explicit BCL allow-list and no PInvoke is permitted. No unrelated genuine Extensions or alias integration is needed for this BCL-only leaf.

Every actual positive requires the package assets selection, compiler reference path/ID/version/bytes, copied output DLL, deps runtime package ownership, public runtime metadata and runtime path/SHA256/MVID/TFM to agree with the corresponding actual nupkg entry. Both compiled and published consumer DLLs need independently paired portable PDBs and SHA256 source-document proof. Runtime smoke checks construct/mutate values, check equality/XOR hash/default/signed zero, and require NaN/infinity constructor/setter exceptions with complete state retention after rejected setters. The consumer never copies an implementation source into its project.

NuGet raw archive SHA512 is distinct from signed-package content hash. This driver uses the SDK-local public `PackageArchiveReader.GetContentHash(CancellationToken.None)` with no cached callback, checks metadata/assets against independently recomputed content hash, separately verifies raw archive/cache SHA512 and archive SHA256, checks approved source receipts and exact extracted archive assets, and pins all copied NuGet/hash-tool dependency DLLs. The Driver targets net11.0. This carries forward V350's final public hash API correction without copying its unrelated alias/conflict history.

Root must supply an absolute producer manifest after actual packing. Its exact JSON property names are:

```json
{
  "Source": "/workspace/ReactivePresentationFoundation/src/RPF.Input.Manipulations/Manipulator2D.cs",
  "SourceSha256": "16c1adc7b9d3405280bf98cb6bb05dac907643cbe4ab61b6be197bad1e381326",
  "Artifacts": [
    { "TargetFramework": "net8.0", "AssemblyPath": "/absolute/actual/net8.0/System.Windows.Input.Manipulations.dll", "AssemblySha256": "ROOT_MEASURED_DLL_SHA256", "PdbSha256": "ROOT_MEASURED_PDB_SHA256" },
    { "TargetFramework": "net9.0", "AssemblyPath": "/absolute/actual/net9.0/System.Windows.Input.Manipulations.dll", "AssemblySha256": "ROOT_MEASURED_DLL_SHA256", "PdbSha256": "ROOT_MEASURED_PDB_SHA256" },
    { "TargetFramework": "net10.0", "AssemblyPath": "/absolute/actual/net10.0/System.Windows.Input.Manipulations.dll", "AssemblySha256": "ROOT_MEASURED_DLL_SHA256", "PdbSha256": "ROOT_MEASURED_PDB_SHA256" },
    { "TargetFramework": "net11.0", "AssemblyPath": "/absolute/actual/net11.0/System.Windows.Input.Manipulations.dll", "AssemblySha256": "ROOT_MEASURED_DLL_SHA256", "PdbSha256": "ROOT_MEASURED_PDB_SHA256" }
  ]
}
```

Each PDB must be adjacent to its DLL with the same filename stem. The source checksum is independently fixed in this Driver from root's reviewed source; manifest hashes of actual producer DLL/PDB pairs come from root. Prepare verifies the CodeView/portable-PDB pair, every source-document SHA256 against local bytes, the independently reviewed Manipulator2D checksum, actual target/identity/public API and producer DLL equality with each actual nupkg entry. It freezes the manifest content and full four-pair proof as `producer-proof.json`. This is deliberately narrow producer provenance; it does not claim the entire observed repository produced the feed. Root's separate before/after whole-source or pack receipts remain separate evidence. Later commands guard the frozen proof, actual package bytes, driver, consumer fixture and isolated cache inputs; mutable unrelated product sources are not later consumer inputs.

Run from the repository root only after packing completes and root supplies these four absolute inputs: FEED, FEEDVERSION, WORK and PRODUCER_MANIFEST. WORK must be fresh and outside the repository. The fallback directory is optional and must be an approved local toolchain source.

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
v389_repo=/workspace/ReactivePresentationFoundation
: "${FEED:?Set FEED to the completed exact twenty-one-package actual feed}"
: "${FEEDVERSION:?Set FEEDVERSION to its new common actual package version}"
: "${WORK:?Set WORK to a fresh absolute external evidence directory}"
: "${PRODUCER_MANIFEST:?Set PRODUCER_MANIFEST to root's actual four-TFM producer JSON}"
v389_fallback=/workspace/toolchains/nuget
dotnet build "$v389_repo/validation/ManipulationsConsumerV389/Driver/Driver.csproj" \
  -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers
v389_driver="$v389_repo/validation/ManipulationsConsumerV389/Driver/bin/Release/net11.0/V389.Driver.dll"
dotnet "$v389_driver" prepare "$v389_repo" "$FEED" "$FEEDVERSION" "$WORK" "$PRODUCER_MANIFEST" "$v389_fallback"
dotnet "$v389_driver" positive "$WORK"
dotnet "$v389_driver" evaluate "$WORK"
dotnet "$v389_driver" post "$WORK"
```

For bounded execution, `positive WORK net8.0 direct,sdk-version,sdk-cpm` chooses one TFM; `evaluate WORK net8.0 portable,windows,globals` executes that TFM's twelve evaluation cases. Selectors are checked for unknown/duplicate/empty values. Resume only unexecuted explicit cases; a repeated case is rejected. Any failed case requires a fresh work directory, retaining the failure unchanged. Missing actual runtimes fail; the harness does not inject major-version roll-forward. Optional `hash-probe ARCHIVE_OR_DIRECTORY` prints independently recomputed package hashes and tool pins.

Keep context, producer proof, raw commands/exits/logs/binlogs, generated projects and consumer source, actual package origin and resolved-input manifests, compiler references, compiled DLL/PDB/source proofs, runtime receipts and post-inputs.json together. Completed case evidence is frozen with per-file SHA256. Post verifies all completed evidence and immutable inputs, rejects extra uncounted receipts, records all sixty required names and missing cases, and exits nonzero unless the entire matrix is present. Twelve positive cases must each retain both build and published output proofs. Evaluation receipts cannot be counted as compiled or executed. Product acceptance stays HOLD for whole SDK suite, native Windows/design-time, signing and release obligations.
