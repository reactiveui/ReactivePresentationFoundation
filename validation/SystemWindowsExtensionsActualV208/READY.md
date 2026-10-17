# Actual Extensions boundary harness V208

**READY for root-owned compilation and first measurement. Actual acceptance and the >=98% gates remain unmeasured.** The V221 audit changed only this validation directory and read the current V214 loader and V218 task. It did not build or execute actual product code, Focused, or Launcher. Root has separately applied the task identity-first change. No draft binary is accepted as an actual actor.

The independent caller has no product or Microsoft Extensions reference. It uses public `AssemblyLoadContext` operations, public AccessLevel factories/properties, and ordinary native imports. Actual tests call only `WpfCompatibilityHost.Run` and the public `ValidateExtensionsOwner.Execute` API. A public `IBuildEngine` implementation captures real `RPF0011` errors. There is no private product reflection, direct internal helper call, Microsoft implementation inspection, synthetic owner, coverage exclusion, case filter, or coverage settings file.

The executable source is organized as follows:

- `Caller`: independent application, frozen by the fixture packager before actual execution.
- `Pack`: copies that caller and complete genuine Microsoft assets, validates all four reviewed physical hashes, and freezes a recursive manifest including original input/source hashes.
- `Focused`: one sequential public boundary matrix. Every case retains its real temporary deps/assets graph and actual result/error in external observations. No case receipt claims an actual NuGet restore, package build, or deployment acceptance.
- `Launcher`: independent parent; checks separate actor/runner/fixture trees, full recursive inventories, actor byte/SHA/MVID equality, PDB pairing and current product-source document SHA before execution; enforces a 180-second watchdog; checks in-flight actual assembly paths/MVIDs; requires recursive restoration and unchanged inputs/sources afterward.
- `Draft`: historical root-requested simplification proposal and static rationale. Root has separately applied its remaining task identity-first hunk; do not reapply it.

The caller and packager were compiled individually with SDK 11.0.100-rc.2.26504.105 targeting net10.0, each with zero warnings and errors. These are helper compilations, not actual product/harness acceptance.

## Root commands

Run from `/workspace/ReactivePresentationFoundation`. Root owns all following product/harness commands. Use a fresh suffix for every measurement; none of the commands below have been run by this task. `V208_COMPAT_BUILD` and `V208_TASK_BUILD` must identify root-built **actual main-source** outputs, with matching portable symbols. The recommended task target is its actual integration target (inspect the root build receipt; do not assume a draft task output).

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
export V208_ROOT=/workspace/ReactivePresentationFoundation/validation/SystemWindowsExtensionsActualV208
export V208_ARTIFACTS=/workspace/artifacts/extensions-v208-first
export V208_COMPAT_BUILD=/workspace/ReactivePresentationFoundation/src/RPF.Wpf.Compatibility/bin/Release/net10.0
export V208_TASK_BUILD=/workspace/ReactivePresentationFoundation/build/tasks/SystemWindowsExtensionsOwner/bin/Release/net8.0
export EXTENSIONS_V208_MSBUILD_RUNTIME=/workspace/toolchains/dotnet/sdk/10.0.401
test ! -e "$V208_ARTIFACTS"
mkdir -p "$V208_ARTIFACTS/actor"
cp -- "$V208_COMPAT_BUILD/RPF.Wpf.Compatibility.dll" "$V208_COMPAT_BUILD/RPF.Wpf.Compatibility.pdb" "$V208_ARTIFACTS/actor/"
cp -- "$V208_TASK_BUILD/RPF.System.Xaml.Build.dll" "$V208_TASK_BUILD/RPF.System.Xaml.Build.pdb" "$V208_ARTIFACTS/actor/"

dotnet build "$V208_ROOT/Caller/Caller.csproj" -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet build "$V208_ROOT/Pack/Pack.csproj" -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -o "$V208_ARTIFACTS/pack"
dotnet "$V208_ARTIFACTS/pack/ExtensionsPackV208.dll" "$V208_ROOT/Caller/bin/Release/net10.0" /workspace/toolchains/nuget/system.windows.extensions/10.0.13 "$V208_ROOT" "$V208_ARTIFACTS/fixture"

dotnet build "$V208_ROOT/Focused/Focused.csproj" -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -p:ActorDir="$V208_ARTIFACTS/actor" -p:MsBuildRuntimeDirectory="$EXTENSIONS_V208_MSBUILD_RUNTIME" -o "$V208_ARTIFACTS/runner"
dotnet build "$V208_ROOT/Launcher/Launcher.csproj" -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -o "$V208_ARTIFACTS/launcher"

COMPlus_ReadyToRun=0 dotnet "$V208_ARTIFACTS/launcher/ExtensionsLauncherV208.dll" "$V208_ARTIFACTS/actor" "$V208_ARTIFACTS/runner" "$V208_ARTIFACTS/fixture" "$V208_ROOT" "$V208_ARTIFACTS/results/coverage" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$V208_ARTIFACTS/results/tunit"
```

The actor tree intentionally contains only the two actual DLL/PDB pairs. The concrete paths above are root's V214 compatibility and V218 task outputs; launcher PDB/source pairing verifies their current-source provenance. The net10 harness references a coherent genuine SDK10 runtime closure: Microsoft.Build.Framework, Microsoft.Build.Utilities.Core, Microsoft.NET.StringTools, System.Configuration.ConfigurationManager, System.Diagnostics.EventLog and System.Security.Cryptography.ProtectedData. SDK11's runtime MSBuild assemblies target net11 despite its task reference contracts supporting the net8 actor. The launcher checks task/runtime public assembly-reference version/token compatibility from metadata, rejects runtime System.Runtime references above net10, compares each copied runtime DLL with its genuine SDK10 original, and freezes those originals for the full collection. These checks inspect metadata only and run before any actual actor executes.

The harness never copies DLLs over runner outputs after instrumentation begins. The temporary working tree is external to actor, runner and fixture, and remains available for review. A changed-SHA control appends one byte only to a disposable copy of a genuine DLL; it is explicitly a negative fixture and never a positive oracle. All original upstream files and immutable fixture files remain byte-preserved.

Use the single collected, unfiltered Cobertura artifact for every gate. Resolve its exact emitted path once; do not recollect with filters or a narrower case set. Root's existing gate accepts the following exact commands, after setting `V208_REPORT` to that file:

```sh
export V208_REPORT=/absolute/path/to/the/single/coverage.cobertura.xml
dotnet run --project validation/ChangedCodeCoverage/ChangedCodeCoverage.csproj -c Release -- --report "$V208_REPORT" --receipt "$V208_ARTIFACTS/results/policy-whole.json" --file src/RPF.Wpf.Compatibility/ExtensionsOwnerPolicy.cs
dotnet run --project validation/ChangedCodeCoverage/ChangedCodeCoverage.csproj -c Release -- --report "$V208_REPORT" --receipt "$V208_ARTIFACTS/results/task-whole.json" --file build/tasks/SystemWindowsExtensionsOwner/ValidateExtensionsOwner.cs
dotnet run --project validation/ChangedCodeCoverage/ChangedCodeCoverage.csproj -c Release -- --report "$V208_REPORT" --receipt "$V208_ARTIFACTS/results/global-new-code.json" --manifest "$V208_ROOT/coverage-selection.json"
```

The manifest selects both new files in full and all changed executable spans of `CompatibilityLoadContext` (the new case-insensitive name policy call and the explicit Extensions portable-name addition). It does not exclude cases or source from collection. The global gate and each whole-file gate require **both** line and branch coverage >=98%. Review actual integration diff/source line positions before using the manifest after any subsequent product refactor; its current V214 loader spans are lines 37–40 and 54–57. Preexisting null-name and no-directory defensive branches in the loader are outside these changed spans; the matrix still exercises ordinary framework resolution, ReactiveUI default dispatch, missing portable assemblies and native resolver/fallback behavior.

## Expected behavior and case origins

The complete V197 handoff and V202 independent review provided the ownership requirements and identified the source-reference/runtimeTargets regressions. Current actual source guided malformed-graph and error-path inputs. V197's metadata fixtures were consulted only as policy examples; none is treated as actual execution evidence. Pinned genuine bytes and their reviewed SHA values are retained data, not copied private implementation.

Positive host cases require public return 17, the genuine full owner at the temporary application's app-local path, the same ALC as the actual application and a different ALC from Default, its independently measured MVID, and the expected public AccessLevel factory/property result. Default is preloaded with the unchanged genuine generic full owner. There are net8/9/10/11 target cases (net11 uses the original net10 full asset), source-reference and package deps cases, RID-target selection and ignored unrelated deps rows. Lowercase and uppercase public assembly requests each require the same approved-owner success and generic/wrong-target SHA rejections; these source-guided regression cases require root's requested case-insensitive loader repair before they can pass. Net8/9 deps are deliberately executed under this net10 test process to verify that the selected hash follows the application deps target; this is not a separate runtime-version certification.

Host negative results:

- Requested version/culture/token mismatch, independently authored wrong physical identity, generic/wrong-target/changed-SHA assets, unsupported framework, null runtime target, competing provider, wrong package/reference metadata/path, zero/two owners and every selected Extensions runtimeTargets row require `FileLoadException` with a specific retained policy diagnostic fragment.
- Missing application owner or deps file, missing Portable dependencies, and a missing ReactiveUI default dependency require `FileNotFoundException`.
- The native missing-library case requires `DllNotFoundException`. The selected native case maps a byte-preserved system libc copy through the independent application's native deps asset and requires a positive `getpid` result (public return 23). This case is Linux x64 specific and intentionally tests the real loader override, with no custom native resolver.

Only the null-runtimeTarget case replaces the temporary application's deps **inside its public entry method**, after `CompatibilityLoadContext` has created its real `AssemblyDependencyResolver` and before public assembly loading. The before/changed fixture files remain reviewable. This avoids having the host reject malformed deps before reaching current-file corruption validation. No immutable actor or fixture input is changed.

Task positive cases require true with zero logged errors. Cases cover all four approved targets, actual host contract invocation, a RID target, normalized Windows platform target aliases with and without a RID including a null/unrelated framework row, moniker fallback with and without a RID, unrelated assets, reference path deduplication, publish app-local metadata, valid deps, and runtimeTargets entries that normalize to the same selected restored path. Package owner prefixes also have mixed-case positive cases in both public boundaries; uppercase asset filenames have negative cases because filename recognition ignores case while approved asset paths remain exact. The latter runtimeTargets case is only assets-file path deduplication; deps runtimeTargets owner acceptance is still rejected by the separate Deps phase.

Task negatives require false and exactly one actual `RPF0011` error containing the asserted fragment: mixed native backend/UseWPF, unreviewed target, missing exact target/targets/project/frameworks, zero/two compile/runtime providers, missing/non-package metadata, missing physical restored file/folders, wrong genuine/generic/independent-caller identity/hash, official competing provider, wrong selected asset, zero/two reference files, changed reference bytes, non-app-local publish destination, competing/wrong-path/runtimeTargets deps rows, zero/two deps owners, and an unknown phase.

## Source obligations and unapplied proposal

The originally integrated helper's redundant requested-name false outcome was unreachable through its sole actual call site. `rg -n 'ExtensionsOwnerPolicy.Verify' src build` found exactly one name-guarded call. Root's separately authorized V214 producer has now removed that duplicate check, made Extensions routing case-insensitive and split the helper while retaining its identity/graph/hash rules. V208 positive and negative lower/upper request cases cover that regression. Root has also applied the task identity-first check; independent-caller, genuine generic/wrong-target and approved files now exercise both distinct rejection alternatives without assembly rewriting. No claim is made that the unreachable original branches were executed.

Root requested the bounded draft retained in `Draft/public-boundary-simplification.patch`. Its helper hunk was superseded by V214 and removed; root has separately applied the remaining task hunk. The historical patch must not be applied again. A first actual measurement may reveal additional public-path gaps or native resolution fixture adjustments. Root should retain the failed first receipt, review any concrete fix, rebuild actual actors when product source changed and freeze a fresh fixture/runner before recollection. Do not report >=98%, product acceptance, package closure, macOS/Windows execution, or unrelated API portability until the corresponding actual gates pass.
