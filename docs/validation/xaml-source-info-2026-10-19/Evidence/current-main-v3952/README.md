# XamlSourceInfo current-main successor v3952

Decision: **ACCEPT** for admission on exact `origin/main` commit `9e6437862e2ccd993010d917df9a687dec515d72`.

This compact successor rechecks the base-sensitive gates after the full technical closure at `63f06619edad5abc203ed51082151bf80dc444f0`. It does not duplicate the retained mutation, resource, negative-control, or complete tool-coverage evidence in `../root-v3907/` and `../downstream-v3948/`.

## Exact base and independence

The detached private checkout began at exact local `origin/main` and `HEAD` `9e6437862e2ccd993010d917df9a687dec515d72`. Its parent chain is `9e643786` -> `24a49805` -> `63f06619`. The shared checkout remained dirty and separate: its complete porcelain path inventory has the same SHA-256 before and after this run, `4da352a15709c266a4b3351751d85e91fe0504aa4a76cc92d6a2d8f17f088b83`, and the three protected files have the same before/after receipt SHA-256, `bdc636b3f24d7146f5f25b19416a7b2efa5b980ff1d20ff8539002d744d354c8`.

The canonical cohort bytes remain:

| File | SHA-256 |
| --- | --- |
| `src/RPF.PresentationCore/Diagnostics/XamlSourceInfo.cs` | `2488aaf4d1f5ebc00d38dc51711920d1b02b3bdb922ae04333960d413f5704d8` |
| `tests/RPF.Presentation.Tests/XamlSourceInfoTests.cs` | `b15a5697ef2e5352bff0bc3c46b8d98d233bcf508695e1fc676bca2e4605252a` |

## Current-base matrix and coverage

Strict Release owner and focused-fixture builds pass with zero warnings and zero errors on `net8.0`, `net9.0`, `net10.0`, and `net11.0`. Each target discovers and passes exactly 7/7 focused cases with zero failed or skipped, for 28 current-base executions. The complete product file reaches 8/8 executable lines (100%) and has 0/0 branches, recorded as N/A.

| Target | Current actor SHA-256 |
| --- | --- |
| `net8.0` | `8eb23d8dd1c0a226860884d10c2502befceb3981200195be66bc197951a45792` |
| `net9.0` | `a733ad78abbd70fe6b8a830c9055f0c6f6879756a5f42fdca5028492ebffba73` |
| `net10.0` | `ca6f95b8f4fd68df2c47348b325ea1d9ee93efd4f1c0c6e9cf46c390e886eef1` |
| `net11.0` | `0cce983533fd86846491d30a26795f6419d8483ec2de46b086b60723f5b31f11` |

## Authority, metadata, and callers

The selected WPF 10.0.13 authority remains the reference actor SHA-256 `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` and runtime actor SHA-256 `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31`. A clean sequential metadata-tool build inspected both official actors and all four current actors without execution-loading them. Every current actor has the exact same 65-line emitted-order selected metadata and symbolic-IL block as the official runtime, SHA-256 `7899be105427fb120a4ecb0760b639a3259e532e4e5b75cabf5fe6cd9b3509f7`; all four diffs are empty. The official reference receipt separately retains its seven public declaration rows.

All four ordinary source callers compile with `BuildProjectReferences=false` against the already sealed current actors and exit zero. One fresh caller compiles against only the pinned WPF reference and exits zero against all four current actors; it uses a net10 host for the net8/net9/net10 actors and a net11 host for the net11 actor. The package callers restore from the current 52-package local feed, build, bind the expected package actor, and exit zero on all four targets.

## Current normal package

The normal no-build pack produces `RPF.PresentationCore.0.1.0-preview.0.834.nupkg`, 1,867,607 bytes, SHA-256 `bf95818331566f491c8e0e0ce643ea58dedae49ccaab0cf5db3e6e258d20cb54`. It has 67 entries and 60 `lib/` assets: four primary DLL/XML pairs and 52 satellite assemblies across 13 cultures per target. It contains no PDB. Each package `PresentationCore.dll` is byte-identical to the corresponding current actor above.

## Effect of the two upstream commits

Between the technical-closure base and the admission base, `24a49805` adds only a conditional CA1721 suppression to `src/RPF.PresentationCore/Media3D/Transform3D.cs` within the `PresentationCore` source set; `9e643786` adds collection-view/binding work and does not change `XamlSourceInfo.cs`, its test, its fixture, or its authority. The `Transform3D` source checksum and resulting deterministic debug identity change the complete owner/package actor bytes, so the four current actor hashes differ from the `63f06619` downstream actors. The selected `XamlSourceInfo` metadata and symbolic IL remain byte-for-byte exact, its behavior remains 7/7 per target, and product coverage remains 8/8.

The three retained tool sources are byte-identical to the sealed complete-tool-coverage inputs:

| Tool source | SHA-256 | Sealed coverage |
| --- | --- | --- |
| `CoverageMutatorProgram.cs` | `cbf71fa453246392ffefd82449ad49fb71d11435827e7a5d53637b799e87b002` | 88/88 lines, 60/60 branches |
| `MetadataInspectorProgram.cs` | `86879213fd8213f0e7a1cb3fb86d98828160ac12ef4239f78fb9374b9ae7fe9d` | 116/116 lines, 46/46 branches |
| `NegativeControlsProgram.cs` | `3806a8ddc8ce2949b9d4e57a7b35104a74cccd014f66e078bb232b4c7d308461` | 71/71 lines, 10/10 branches |

## Evidence disposition

Only accepted outputs are present here. The overlapping first metadata build and its `metadata`/`tool-artifacts` directories are excluded; the clean sequential rerun is retained as `metadata/`. The package-caller obj-path-collision attempt is excluded; the clean project-local-obj rerun is retained as `callers/package/`. Other superseded invocation, restore-shape, caller-host, and canceled-build diagnostics remain outside this component. Raw actor DLLs are omitted because the build, metadata, caller, and package receipts bind their hashes and the replayable package retains all four exact package actors.
