# Generated-resource font directory

This TUnit fixture embeds generated resource names and checks that application font-directory enumeration resolves a matching registered font part, ignores nested resources, and rejects a multi-font directory. Separate builds cover a neutral language stored in the main assembly and rejection of satellite fallback. Satellite resources and multi-font directories remain incomplete.

On Linux x64, the Native AOT executable passed with SDK `11.0.100-rc.3.26522.148` and the RPF runtime-registration generator disabled. Windows and macOS were not tested.

From the repository root:

```sh
artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-font-generated-aot.XXXXXX")
dotnet publish validation/FontsGeneratedResourcesAot/FontsGeneratedResourcesAot.csproj --artifacts-path "$artifact_dir" -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false
"$artifact_dir/publish/FontsGeneratedResourcesAot/release_linux-x64/FontsGeneratedResourcesAot" --progress off --minimum-expected-tests 1

main_neutral_artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-font-main-neutral-aot.XXXXXX")
dotnet publish validation/FontsGeneratedResourcesAot/FontsGeneratedResourcesAot.csproj --artifacts-path "$main_neutral_artifact_dir" -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false -p:RPFTestMainNeutralResources=true
"$main_neutral_artifact_dir/publish/FontsGeneratedResourcesAot/release_linux-x64/FontsGeneratedResourcesAot" --progress off --minimum-expected-tests 1

neutral_artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-font-neutral-aot.XXXXXX")
dotnet publish validation/FontsGeneratedResourcesAot/FontsGeneratedResourcesAot.csproj --artifacts-path "$neutral_artifact_dir" -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false -p:RPFTestNeutralResources=true
"$neutral_artifact_dir/publish/FontsGeneratedResourcesAot/release_linux-x64/FontsGeneratedResourcesAot" --progress off --minimum-expected-tests 1
```
