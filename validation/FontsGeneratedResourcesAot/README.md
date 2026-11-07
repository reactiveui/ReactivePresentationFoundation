# Generated-resource font directory boundary

This TUnit fixture embeds a generated resource and checks that application font-directory enumeration rejects the directory rather than silently omitting the resource. It does not implement generated-resource enumeration.

On Linux x64, the Native AOT executable passed with SDK `11.0.100-rc.3.26522.148` and the RPF runtime-registration generator disabled. Windows and macOS were not tested.

From the repository root:

```sh
artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-font-generated-aot.XXXXXX")
dotnet publish validation/FontsGeneratedResourcesAot/FontsGeneratedResourcesAot.csproj --artifacts-path "$artifact_dir" -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false
"$artifact_dir/publish/FontsGeneratedResourcesAot/release_linux-x64/FontsGeneratedResourcesAot" --progress off --minimum-expected-tests 1
```
