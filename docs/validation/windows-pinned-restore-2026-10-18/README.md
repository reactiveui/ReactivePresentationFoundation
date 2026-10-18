# Pinned WindowsDesktop restore — 2026-10-18

Fresh Linux restores of the actual `RPF.PresentationCore` project materialized all three reviewed WindowsDesktop compiler inputs. Separate empty-cache runs covered default host evaluation and `EnableWindowsTargeting=true`. Both restore graphs contain exactly versions 8.0.32, 9.0.21 and 10.0.13 in every net8.0/net9.0/net10.0/net11.0 evaluation; the C# validator checked the graph's isolated package root and the actual downloaded `PresentationFramework.dll` SHA256 values. These are restore and static input checks. Windows build, pack, dashboard and clipboard acceptance remain pending.

The external report publication `d44973f60bc64513087c1cf36c6e0c9f9c7769ae` tested older source `eaaa28d5f037798663a4f90a01b07ed118dde0cd`. Its outer-only download declaration omitted the requirements from NuGet's per-framework graph. Main already contains the correction and download deduplication at `5d8de9ec`; this follow-up proposes no additional production change. The local run records identify source base `ef6c06ab9bd25466048b8aa1ddcb1573ea686718` and pin the relevant public project inputs with SHA256. They do not certify an otherwise clean working tree or a full product build.

## Retained observations

| Record | Result and boundary |
| --- | --- |
| `evidence/default-host/` | Actual default-host restore into `/dev/shm/windows-restore-v2121-native/packages`; all three graph pins in all four frameworks, restore and C# DLL hashes passed. The four `verify-normal-env-*.log` checks passed using `RestorePackagesPath` and `NUGET_PACKAGES`, without a `NuGetPackageRoot` override. Original override-check logs remain historical diagnostics. |
| `evidence/windows-targeting/` | Independent actual restore into `/dev/shm/windows-restore-v2125-targeting/packages` with `EnableWindowsTargeting=true`; graph, restore, C# hashes and all four production input/hash targets passed. Production checks used `RestorePackagesPath` and `NUGET_PACKAGES`, without a `NuGetPackageRoot` override. |
| `evidence/failed-temp-space/restore.log` | Earlier independent v2123 Windows-targeting attempt failed because `/tmp` ran out of space during NuGet extraction. It remains a failed attempt. v2125 used a new empty cache and separate `TMPDIR`/`NUGET_SCRATCH` under shared memory, with no package copying from other runs. |

Root confirmed each successful run's package cache was absent or empty immediately before Restore. Both successful command loops used `set -e` and completed all four target checks with zero exit status: eight production checks across the two scenarios. Their terse logs contain only the MSBuild banner; `evidence/root-execution-observations.md` transcribes root's exit-status confirmation. The successful Restore logs contain no warning/error diagnostics. Installed SDK was `11.0.100-rc.2.26504.105`; the graphs record `https://api.nuget.org/v3/index.json` as the source. The prior report does not preserve enough original host evidence to establish why only its 9.0.21 input was available.

The production props SHA256 is `3b76db785ec6f45cfc07bec31d8a4ccdbf3002d78b188d2d4fdca51b7df33571`. `source/` retains those props, the public project file and SDK selection. Each successful run retains its own source hashes, full restore graph and small actual text logs. `VerifyPinnedRestore.cs` is the executed C# verifier source. No packages, DLLs, PDBs, binlogs or package caches are included. The graph's absolute paths identify the original execution locations; they are not portable replay paths.

## Linux reproduction

Use the repository's pinned SDK and a new external run directory on a filesystem with enough space. Run this Bash block from outside the source checkout after setting the three paths. It runs an actual restore and static verification targets, without compiling the product. Do not prepopulate its cache. Choose another new `run` and set `windows_targeting=true` for the independent Windows-targeting case; keep it `false` for default host evaluation.

```bash
set -euo pipefail
repo=/absolute/path/to/ReactivePresentationFoundation
run=/absolute/path/to/new-restore-run
helper=/absolute/path/to/VerifyPinnedRestore.cs
windows_targeting=false

test ! -e "$run"
mkdir -p "$run" "$run/tmp" "$run/scratch" "$run/validator"
export NUGET_PACKAGES="$run/packages"
export NUGET_HTTP_CACHE_PATH="$run/http-cache"
export NUGET_SCRATCH="$run/scratch"
export TMPDIR="$run/tmp"
project="$repo/src/RPF.PresentationCore/RPF.PresentationCore.csproj"
common=(-nologo -p:Configuration=Release -p:UseArtifactsOutput=true
  "-p:ArtifactsPath=$run/artifacts" "-p:RestorePackagesPath=$NUGET_PACKAGES")
if [ "$windows_targeting" = true ]; then
  common+=(-p:EnableWindowsTargeting=true)
fi
cp "$helper" "$run/validator/VerifyPinnedRestore.cs"
cp "$repo/global.json" "$run/validator/global.json"
cd "$repo"
dotnet --info > "$run/sdk.log" 2>&1
sha256sum build/PresentationCore.GenericForwarders.props \
  src/RPF.PresentationCore/RPF.PresentationCore.csproj global.json \
  > "$run/source-inputs.sha256"
dotnet msbuild "$project" -t:GenerateRestoreGraphFile \
  "-p:RestoreGraphOutputPath=$run/restore.graph.json" "${common[@]}" \
  > "$run/graph.log" 2>&1
if [ -d "$NUGET_PACKAGES" ]; then
  test -z "$(find "$NUGET_PACKAGES" -mindepth 1 -maxdepth 1 -print -quit)"
fi
printf '%s\n' 'Confirmed absent or empty immediately before Restore.' \
  > "$run/cache-empty-before-restore.txt"
dotnet msbuild "$project" -t:Restore -p:RestoreForce=true -p:RestoreNoCache=true \
  "${common[@]}" > "$run/restore.log" 2>&1
(
  cd "$run/validator"
  dotnet run --file VerifyPinnedRestore.cs -- "$run/restore.graph.json" "$NUGET_PACKAGES"
) > "$run/validator.log" 2>&1
for tfm in net8.0 net9.0 net10.0 net11.0; do
  dotnet msbuild "$project" -t:RPFVerifyGenericForwarderInput \
    "-p:TargetFramework=$tfm" "${common[@]}" \
    > "$run/verify-$tfm.log" 2>&1
  printf '0\n' > "$run/verify-$tfm.exit-code.txt"
done
printf '%s\n' 'PASS: fresh restore, exact graph pins and four production input/hash checks.' \
  > "$run/result.txt"
```

Keep the run directory outside the repository so that the file-based C# helper does not inherit repository build settings. Use a frozen checkout and record its source identity alongside the input hashes. A failure ends the block immediately; preserve that run's logs and use a different new directory for any later attempt. Diagnostic binlogs can be collected locally on failure but are not part of this source/text dossier.

## Windows reproduction arguments

A Windows run has not been performed here. Use the same helper outside repository ancestry with a copy of the repository's `global.json`. Set `NUGET_PACKAGES` to `C:\validation\new-run\packages`, `NUGET_HTTP_CACHE_PATH` to its `http-cache`, and `NUGET_SCRATCH`, `TMP` and `TEMP` to new writable directories within that run. Confirm the package directory is absent or empty immediately before Restore. Run MSBuild from the repository root so `global.json` selects its SDK; run the C# helper from its external validator directory. Record stdout/stderr and each exit code for the following commands; replace the example paths with your fresh checkout and new run directory.

```text
dotnet --info
dotnet msbuild C:\validation\rpf\src\RPF.PresentationCore\RPF.PresentationCore.csproj -t:GenerateRestoreGraphFile -p:RestoreGraphOutputPath=C:\validation\new-run\restore.graph.json -p:Configuration=Release -p:UseArtifactsOutput=true -p:ArtifactsPath=C:\validation\new-run\artifacts -p:RestorePackagesPath=C:\validation\new-run\packages
dotnet msbuild C:\validation\rpf\src\RPF.PresentationCore\RPF.PresentationCore.csproj -t:Restore -p:RestoreForce=true -p:RestoreNoCache=true -p:Configuration=Release -p:UseArtifactsOutput=true -p:ArtifactsPath=C:\validation\new-run\artifacts -p:RestorePackagesPath=C:\validation\new-run\packages
dotnet run --file C:\validation\new-run\validator\VerifyPinnedRestore.cs -- C:\validation\new-run\restore.graph.json C:\validation\new-run\packages
dotnet msbuild C:\validation\rpf\src\RPF.PresentationCore\RPF.PresentationCore.csproj -t:RPFVerifyGenericForwarderInput -p:TargetFramework=net8.0 -p:Configuration=Release -p:UseArtifactsOutput=true -p:ArtifactsPath=C:\validation\new-run\artifacts -p:RestorePackagesPath=C:\validation\new-run\packages
```

Run the last command separately for `net9.0`, `net10.0` and `net11.0` as well. Invoke the C# command with `C:\validation\new-run\validator` as its working directory. For a second independent case, select another new run directory and add `-p:EnableWindowsTargeting=true` to every MSBuild command. Do not set `NuGetPackageRoot` explicitly: the production check must resolve the inputs from the normal isolated-cache configuration.

After these gates pass on Windows, use a separate fresh cache for the original native, Servo, full Release solution, complete 21-package pack and fresh SDK/dashboard/TUnit workflow. Its source and package identities, warnings/errors and runtime/coverage results must be retained before claiming Windows acceptance. A Linux restore success cannot close those gates.

The Windows clipboard incident remains **OPEN / runtime acceptance HOLD**, cause **UNKNOWN**. Open / Win32 5 / native status -6 is unresolved. AnyDesk was a sampled content owner, not an identified opener or established cause. This work executed no clipboard or dashboard code and establishes no full solution, package or WPF runtime parity result.
