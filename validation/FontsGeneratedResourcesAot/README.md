# Generated-resource font directory

This TUnit fixture embeds generated font streams and checks that application font-directory enumeration works without a registered package, handles supported escaped and UTF-8 names, ignores nested resources, and rejects a multi-font directory. It also checks missing resources, loading of content files including literal escaped paths, content-file precedence and registered-package precedence. Separate builds cover a neutral language stored in the main assembly, unlocalizable resources, and rejection of satellite fallback. Satellite resources and multi-font directories remain incomplete.

On Linux x64, the Native AOT executable passed with SDK `11.0.100-rc.3.26522.148` and the RPF runtime-registration generator disabled. Windows and macOS were not tested.

From the repository root:

```sh
artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-font-generated-aot.XXXXXX")
dotnet publish validation/FontsGeneratedResourcesAot/FontsGeneratedResourcesAot.csproj --artifacts-path "$artifact_dir" -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false
"$artifact_dir/publish/FontsGeneratedResourcesAot/release_linux-x64/FontsGeneratedResourcesAot" --progress off --minimum-expected-tests 9

main_neutral_artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-font-main-neutral-aot.XXXXXX")
dotnet publish validation/FontsGeneratedResourcesAot/FontsGeneratedResourcesAot.csproj --artifacts-path "$main_neutral_artifact_dir" -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false -p:RPFTestMainNeutralResources=true
"$main_neutral_artifact_dir/publish/FontsGeneratedResourcesAot/release_linux-x64/FontsGeneratedResourcesAot" --progress off --minimum-expected-tests 9

unlocalizable_artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-font-unlocalizable-aot.XXXXXX")
dotnet publish validation/FontsGeneratedResourcesAot/FontsGeneratedResourcesAot.csproj --artifacts-path "$unlocalizable_artifact_dir" -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false -p:RPFTestUnlocalizableResources=true
"$unlocalizable_artifact_dir/publish/FontsGeneratedResourcesAot/release_linux-x64/FontsGeneratedResourcesAot" --progress off --minimum-expected-tests 9

neutral_artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-font-neutral-aot.XXXXXX")
dotnet publish validation/FontsGeneratedResourcesAot/FontsGeneratedResourcesAot.csproj --artifacts-path "$neutral_artifact_dir" -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false -p:RPFTestNeutralResources=true
"$neutral_artifact_dir/publish/FontsGeneratedResourcesAot/release_linux-x64/FontsGeneratedResourcesAot" --progress off --minimum-expected-tests 1
```

Regenerate the deterministic embedded resource with `dotnet run --project validation/FontsResourceGenerator/FontsResourceGenerator.csproj -c Release -- validation/FontsGeneratedResourcesAot/Generated.g.resources`.
