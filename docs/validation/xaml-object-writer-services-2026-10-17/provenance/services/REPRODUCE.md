# Replaying frozen v178

Do not rebuild the canonical caller for acceptance. Verify `records/final-evidence.sha256` from this folder. `records/frozen-caller/canonical-v178.tar.gz` contains original source/build/generated documents and exact caller artifacts; desktop Microsoft DLLs are excluded. Existing isolated runner remains under `Oracle/bin/Release/net10.0`.

```sh
task_root=/workspace/ReactivePresentationFoundation/validation/XamlServicesParity
dotnet_bin=/workspace/toolchains/dotnet/dotnet
cd "$task_root"
sha256sum --check records/final-evidence.sha256
sha256sum --check records/loaded-runtime-pre.sha256
COMPlus_ReadyToRun=0 timeout 45s "$dotnet_bin" Oracle/bin/Release/net10.0/XamlServicesParity.CanonicalV178.dll genuine records/genuine-new.json records/frozen-caller-identity.json
sha256sum --check records/loaded-runtime-pre.sha256
gzip -dc records/genuine-final.json.gz > records/expected-new.json
"$dotnet_bin" Oracle/bin/Release/net10.0/XamlServicesParity.CanonicalV178.dll verify records/expected-new.json records/genuine-new.json records/comparison-new.json
```

All output paths must be new (FileMode.CreateNew). Collect replaces only its two fixture files under this folder's `records/work`; do not point them at user data.

Fresh staging requires full genuine System.Xaml/WindowsBase from `artifacts/reference-extension-oracle` plus System.Windows.Extensions from entry `runtimes/win-x64/lib/net10.0/System.Windows.Extensions.dll` of the same pinned package. Verify package/entry hashes against genuine-provenance.json. Main checks its own DLL and all three desktop hashes/full names. Set COMPlus_ReadyToRun=0 only for genuine execution. No native/API patching is supported.

Metadata mode reads 10.0.13 declarations via MetadataLoadContext; freeze mode validates source/PDB checksums; verify/controls modes need no desktop API execution. Original helper build command and zero warnings/errors are in caller-build.log. Environment selected an installed preview SDK targeting net10.0; execution used .NET 10.0.12. These isolated helper settings do not alter product analyzer policy.

A candidate must use a root-owned provenance-guarded public Collect launcher and unchanged DLL/PDB. Do not use genuine Main or COMPlus_ReadyToRun=0 for candidate execution. Verifier inputs are decompressed JSON paths. Keep candidate manifests/metadata/coverage evidence separate from canonical genuine snapshots.
