# Seventeen-enum contract rejection sources v3224

Three explicit test-only mutant projects. Each compiles sixteen actual product enum files plus one complete copied product file with exactly one deliberate contract change. These are negative fixtures, not shipping product stubs. All copied C# headers are preserved. The seventeen TypeDef names, namespaces, enum shapes and public owner identity stay intact. No wrong-namespace mutant is included because the selected-type frontend would reject that earlier than the requested exact runtime-contract comparison.

| Project directory | Sole source mutation | Expected raw contract difference |
| --- | --- | --- |
| `changed-textunit-literal` | `TextUnit.Document` changes from 6 to 7 | Constant bytes |
| `removed-treescope-flags` | Remove `[System.Flags]` from `TreeScope` | Missing type custom attribute |
| `added-synchronizedinputtype-flags` | Add `[System.Flags]` to `SynchronizedInputType` | Extra type custom attribute |

`Mutant.props` explicitly includes all seventeen actual product enum source paths, excludes only the focused original, and includes the variant's copied replacement. Assembly info and target framework attributes are disabled, avoiding extra generated TypeDefs. The actual WPF public key is referenced directly at `/workspace/ReactivePresentationFoundation/build/keys/microsoft-wpf-public.snk`, SHA256 `6fe03f0bbe162b4b24d9f9ba0b07204d8325f15533f9b276b58a4e0db0b24cd1`. Expected owner identity is `UIAutomationTypes, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. Root must independently verify the full key and identity in each built DLL.

The source snapshot manifest records all actual product enum files, replacement files, projects, shared props and key. Root must independently check and retain it before compilation. Projects reference live read-only product paths; a later source edit invalidates this snapshot. Existing style suppression attributes are copied as-is and are not normalized. Do not define CODE_ANALYSIS during these builds: conditional suppression attributes are not part of the passing runtime contract.

## Root-only execution recipe (all commands below UNEXECUTED)

Use the same compiler, reference resolution and bounded build runner as the passing `/workspace/scratch/uia-runtime-replay-v3212` candidate. For each of the three `Mutant.csproj` files, allocate a distinct new build directory and pass external `BaseIntermediateOutputPath`, `MSBuildProjectExtensionsPath`, `OutputPath` and `RestorePackagesPath` as appropriate to root's environment. A build argument template, for root's reviewed runner, is:

```text
dotnet build PROJECT -c Release -p:BaseIntermediateOutputPath=NEW_BUILD/obj/ -p:MSBuildProjectExtensionsPath=NEW_BUILD/obj/ -p:OutputPath=NEW_BUILD/bin/ -p:AppendTargetFrameworkToOutputPath=false -p:AppendRuntimeIdentifierToOutputPath=false
```

1. Retain independent build receipts, exact command/environment, source/project/key hashes and compiler inputs. Check exactly seventeen owned enums, no methods/forwarders, canonical identity/full public key, and only the stated changed raw contract component relative to the passing product candidate.
2. Copy only each final `UIAutomationTypes.dll` into its own distinct fresh private isolated directory. Do not copy PDBs, deps files or any other entry into that directory. Retain the existing genuine-reference-compiled caller unchanged, in its own single-DLL directory. Host and genuine authorities stay outside both isolated directories.
3. Create a new inputs JSON for each variant by preserving every authority/caller/source pin from `/workspace/scratch/uia-runtime-replay-v3212/inputs.json` and replacing only Candidate.Path and Candidate.Sha256 with the actual isolated mutant DLL and its independently measured SHA256. Independently hash this completed inputs JSON for the host argument. The host's SourcePins must remain exactly its five compiled caller/host sources; retain mutant build source pins separately, since extra host SourcePins intentionally reject before metadata comparison.
4. Invoke the existing pinned v3184 host under root's bounded runner and exactly runtime 10.0.13 with COMPlus_ReadyToRun=0, giving each run a nonexistent fresh result directory. Invocation argument template:

```text
/tmp/recovery-v1201-runtime13/dotnet exec --fx-version 10.0.13 PINNED_HOST_DLL NEW_INPUTS_JSON INDEPENDENT_JSON_SHA256 NEW_RESULTS_DIRECTORY
```

5. For each run require exit 2 without timeout/launcher failure, and stderr identifying `Selected enum runtime metadata differs; inspect preserved raw contracts.` Require `runtime-contract-comparison.json` with `passed=false`, `expectedPassed=true`, plus all three preserved full raw contract files and the decoded caller-signature artifact. The reference expected-failure artifact must show `passed=false`, `expectedPassed=false`, `expectedFailure=true`. No successful report or runtime observation artifact should exist because the exact runtime gate precedes guarded caller execution. Compare the raw contracts to confirm only the intended constant/attribute delta. Independently recheck all source and binary pins after the run.

A wrong hash, owner identity, directory shape, missing selected enum, source pin, reference parity surprise or any earlier failure is not acceptance of these controls. The passing baseline establishes seventeen-enum metadata/binding evidence only; these unexecuted proposals establish no negative runtime result, native provider behavior or Windows behavior.

## Licensing and status

`DOTNET-WPF-LICENSE.txt` is copied unchanged from the actual product enum owner. Upstream source provenance is WPF commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, archive SHA256 `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`; see the product NOTICE and v3184 fixture authority notes. Original Chris Pulman/contributor and .NET Foundation headers remain intact in all three copied C# files.

Author performed read-only source inspection, shell file preparation, textual diffs and SHA256 snapshots only. No managed commands, builds, tests, authored-script execution, syntax checks, Git, live product writes or Python were performed. Root review/build/pinning/execution pending.
