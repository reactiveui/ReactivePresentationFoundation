# Unified pipeline parity harness v76

This is preparation for the root-owned actual producer and collector run. Only
Pack4 has been built and executed. No actual producer, focused test assembly,
launcher, metadata comparison or coverage run was built or executed by this task.

The immutable `artifacts/pipeline-fixtures-v76` package contains four distinct
frozen genuine caller DLL/PDB pairs, matching portable PDB debug identities,
119 node observations and 47 background observations. `receipt.json` records
original independent SHA256/MVID/PDB anchors, every compressed input and oracle
JSON before/after hash, all extracted payload hashes, and unchanged source guards.
`callers.zip` archives all four caller capsules. Package files are read-only
(0444 on Unix) and directories are 0555. Pack4 refuses any existing output path.
The original node 93-case caller is not copied: all 93 cases already occur in the
119-case OracleV2 capsule. No genuine caller is rebuilt against the product.

`FocusedTests` links the existing background Contracts.cs read-only, retaining
its five test methods, all 25+10+12 behavioral scenarios, metadata assertions and
runtime binding assertions. The additional TestRoot test depends on the entire
background Contracts class with ProceedOnFailure=true, and all classes are
NotInParallel. Its NodeContracts helper calls the two public Run methods inside
the frozen OracleV2 assembly and merges the supplemental rows using the original
`supplemental.v2.` prefix. It checks every name/value against all 119 expected
rows, rejects extras/missing rows and records every exact JSON difference.
Loaded actor and all four caller paths/MVIDs and original source hashes are
independently audited before and after node execution.

The launcher independently repeats the four original caller DLL/PDB SHA256,
MVID and matching portable PDB anchors. It recursively compares actor/caller
DLL/PDB bytes, SHA256, MVID and runtime paths before launch; independently checks
all four copied oracle JSON files; records full recursive actor/caller/oracle and
runner inventories; and verifies inventory, every hash, and unchanged manifest
after collection/restoration. The background-compatible manifest binding fields
are `source`, `runtime`, `sha256`, `mvid`, supplied through
`XAML_BACKGROUND_MANIFEST`. Runtime receipt and all four observation destinations
are set by the launcher. Runner instrumentation may change bytes temporarily;
source hashes and loaded paths/MVIDs remain enforced and post-run bytes must be
restored. Do not put collector results inside actor, callers, or runner trees.

Root-owned next commands (replace ACTOR, RUNNER and RECEIPTS with absolute paths;
use a clean independent RUNNER directory). These are instructions, not results:

```sh
/workspace/toolchains/dotnet/dotnet build validation/XamlPipelineParity/Launcher/Launcher.csproj -c Release --nologo
/workspace/toolchains/dotnet/dotnet build validation/XamlPipelineParity/FocusedTests/FocusedTests.csproj -c Release --nologo -p:CandidateDir=ACTOR -p:CanonicalCallerDir=/workspace/ReactivePresentationFoundation/artifacts/pipeline-fixtures-v76/callers -p:FixtureDir=/workspace/ReactivePresentationFoundation/artifacts/pipeline-fixtures-v76 -o RUNNER
```

Before launch, copy every actor DLL/PDB recursively into RUNNER, retaining paths,
and ensure all four caller DLL/PDB files and their runtimeconfig/deps JSON files
are there. The project copies all caller JSON/PDB files and four oracle JSON
files. No ProjectReference exists to any caller, producer or product source.

Invoke the launcher using the dotnet host and pass the normal collector options
after its four positional arguments, with one unfiltered test assembly, one
Cobertura output, and results paths outside all guarded trees:

```sh
/workspace/toolchains/dotnet/dotnet validation/XamlPipelineParity/Launcher/bin/Release/net10.0/Launcher.dll ACTOR RUNNER /workspace/ReactivePresentationFoundation/artifacts/pipeline-fixtures-v76/callers RECEIPTS/pipeline-v76 --coverage --coverage-output-format cobertura --results-directory RECEIPTS/results
```

No collection include/exclude filters belong in this harness. Root must assess
all seven complete product files independently for >=98% line and branch
coverage and assess global coverage from that same unfiltered actual-DLL run.
The separate four-type/57-row metadata tool remains unchanged at
`validation/XamlPipelineMetadata`; its canonical records and scope were not
modified. Root owns its actual-DLL extraction/comparison and negative checks.
No 6,296-test foundation rerun is requested by this harness.

To reproduce packaging into a NEW path only:

```sh
/workspace/toolchains/dotnet/dotnet build validation/XamlPipelineParity/Pack4/Pack4.csproj -c Release --nologo
/workspace/toolchains/dotnet/dotnet validation/XamlPipelineParity/Pack4/bin/Release/net10.0/Pack4.dll /workspace/ReactivePresentationFoundation /absolute/new/fixture-path
```
