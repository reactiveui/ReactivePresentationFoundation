# Root-only selection and probe recipe

The worker has prepared source only. Root performs every command below and owns
archive extraction, metadata inspection, builds, controls and result interpretation.
Do not copy results into a migration receipt or overwrite V403/V406/V420 evidence.

## Freeze genuine inputs

1. Verify [records/INPUT-SHA256.txt](records/INPUT-SHA256.txt) and
   [records/V325-REUSE.md](records/V325-REUSE.md), then retain a new source hash set.
   `global.json` selects SDK 11.0.100-rc.2.26504.105 without roll-forward. Independently
   record the compiler version/full commit and hash csc.dll, its dependencies/config,
   selected SDK/host and this helper's actual compiler references. No analyzer or
   warning bypass switches belong in the strict helper build.
2. Authenticate the two original official archives already under
   `artifacts/foundation-portable-inputs-v420/`; preserve their known hashes from
   `selection-plan.json`, signed-package evidence and exact official URLs. Extract
   only actual selected entries into a fresh root-owned input directory. Enumerate
   archive entries first. For Packaging/Permissions 10.0.0, choose `lib/net8.0`,
   `lib/net9.0`, `lib/net10.0`; net11 explicitly reuses `lib/net10.0`. These are
   implementation inputs used for both compile and runtime, not `ref` assets. Verify
   each selected DLL and its nested TypeDefs; do not infer net8/9 content from net10.
3. Reuse the actual Extensions 10.0.13 archive and nuspec already available at
   `/workspace/toolchains/nuget/system.windows.extensions/10.0.13/`. The current
   approved entries are `runtimes/win/lib/net8.0`, `net9.0`, `net10.0`, with net11
   reusing net10. Preserve their hashes in the plan/current Official.targets. This
   explicitly records the existing Windows implementation role. Do not silently
   substitute generic `lib` bytes. If a generic portability experiment is needed,
   give it a separate reviewed source version and label; it is not the current owner.
4. Select the real framework compiler and runtime inputs independently for all four
   TFMs, including ObjectModel in each role. The plan lists available candidate
   directories; root must choose actual bytes and record package/pack versions, entry,
   physical identity, SHA256 and MVID. Compiler pins follow actual resolved references,
   not whichever installed directory is newest. Runtime pins follow the intended
   runtime closure, not reference assemblies. Old V325 reference hashes cannot stand
   in for current runtime pins. Include the whole transitive metadata closure needed
   by selected inputs, not just four external DLLs: System.Runtime, CoreLib runtime
   forwarders, AccessControl, Cryptography, ObjectModel, Collections, XML, IO, etc.
   `inspect` below exposes every exact AssemblyRef and every raw export for review.
5. Framework directories also contain a WindowsBase compatibility stub. Do not
   blindly glob a whole pack into the graph alongside the source WindowsBase:
   duplicate same-name images are rejected intentionally. Use the explicitly selected
   source owner, retain the selection/exclusion evidence, and include exactly one
   physical image for each simple name in a role. If the actual compiler/restore
   selected competing owners, retain that failure and fix source selection; do not
   edit a pin list to hide it. A canonical-oracle graph is a diagnostic selection,
   not proof that a product compiler or loader chose it.

## Build and observe (root only)

From this directory, retaining logs, exit codes and binlogs in fresh root-owned paths:

```bash
probe_dotnet=/workspace/toolchains/dotnet/dotnet
"$probe_dotnet" build Probe/Probe.csproj -c Release -bl:records/root-probe-build.binlog
"$probe_dotnet" Probe/bin/Release/net10.0/RPF.Validation.FoundationExternalRoutesV425.dll \
  controls records/root-controls.json
"$probe_dotnet" Probe/bin/Release/net10.0/RPF.Validation.FoundationExternalRoutesV425.dll \
  inspect records/root-observed-inputs.json /absolute/selected/input1.dll /absolute/selected/input2.dll
```

The second command writes both the unchanged V325 control report and V425's raw
nested controls. No actual fixture result follows merely from synthetic controls.
`inspect` reads PE metadata only and emits path/hash/MVID/full identity, all TypeDefs,
all raw exports and AssemblyRefs; it never loads a target assembly or inspects IL.
Supply each selected image explicitly or expand only a reviewed file list. Snapshot
both compiler and runtime inputs; a file may legitimately occur in both roles but
those roles remain independent in the manifest/report.

Construct a **new** `reviewed-pins.json` conforming to [pins.schema.json](pins.schema.json),
using inspected values. The plan is not that manifest and its nulls must not be replaced
with invented data. All paths in pins must be absolute; digests lowercase SHA256.
`Identity` has `Name`, four-component `Version`, raw `Culture` (`""` means neutral,
as in the unchanged V325 engine), and `Token`. Every image has `PackageId`,
`PackageVersion`, `Entry`; non-package source/tool entries use empty strings and
retain their build/provenance elsewhere. All three package archives and nuspecs are
mandatory. The canonical input is the separately selected genuine WindowsBase
10.0.0.0/31bf... whose raw row numbers match the retained V403 inventory. Its V420
observation is SHA256 `f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c`.
The inventory pin must be `03e5a4d6954b5f503948edb25be1680235c003daf7270ad17353cf44f302a8dc`.

Each of the four target entries must supply:

- `Tfm`, explicit `PackageAssetTfm` (net11 → net10), `SourceKind` and `ObservedSource`.
- `CompilerInvocation`: a hashed retained selection/invocation record. In oracle mode
  this is an explicitly labeled selection record; it must not claim a product build.
  In candidate/carrier mode root checks the actual compiler reference command against
  each `Compiler` file. The probe freezes this evidence but does not parse binlogs.
- Independent `Compiler` and `Runtime` arrays containing Packaging, Permissions,
  approved Extensions, ObjectModel and the complete selected framework dependency
  graph. Do not combine ref and runtime variants in a single graph.

Start with `SourceKind="canonical-oracle"`, using genuine canonical WindowsBase as
ObservedSource for every target. This directly answers whether its actual 25 routes
resolve against the actual selected portable inputs. A subsequent real candidate can
use `candidate-windowsbase`; a deliberately nonshipping 25-row carrier can use
`carrier25` and must have assembly name `RPF.Validation.FoundationExternalCarrierV425`.
Only candidate/carrier reports establish emitted source rows, and neither establishes
full Stage B acceptance. The four-row V406 carrier cannot pass the 25-row mode.

```bash
"$probe_dotnet" Probe/bin/Release/net10.0/RPF.Validation.FoundationExternalRoutesV425.dll \
  probe /absolute/path/reviewed-pins.json records/root-routes25.json
```

Every output is create-only. Preserve initial failures; fix source or independently
review new inputs and use a new report path. Review all eight role reports, each of
25 raw rows, destination definitions and parent flags, plus dependency failures.
Overall PASS requires both Routes25Pass and ExactDependencyClosurePass. net11's
compatible net10 implementations may resolve the 25 fixed-v10 owners while exact
v10 framework edges fail against v11 framework images. Record both results. Do not
add duplicate lower-version framework images, relabel identities or change the
resolver to turn a legitimate mismatch into a strict PASS. Runtime loading/compatibility
requires its own root evidence and cannot rewrite the metadata result.

## Required negative evidence and remaining scope

Root runs the synthetic suite, then separately retains genuine/mutated-PE negatives
for missing internal child, raw child flag/parent corruption, wrong owner/version/key,
changed file hash, duplicate exact or same-name image, missing transitive image and
unexpected Packaging/Permissions export. A childless Packaging reference compiler
input remains the emission negative established by V406's recipe. Use fresh outputs;
record the designated rejection, not any unrelated earlier failure.

This helper does not verify every remaining 38 export, full WPF API surface, method
behavior, real loader binding, deterministic PE/PDB/signature provenance, unchanged
caller binaries, package assets/dependency ownership, SDK behavior or native Windows
isolation. `MigrationReceipt=false` is unconditional. Follow [NEXT-PATCH.md](NEXT-PATCH.md)
for the next atomic source change and its separate root acceptance gates.
