This source-only helper prepares an actual local package contract check. The author did not build, pack or execute it. Root owns all execution.

Run with an explicit current composed source tree, fresh execution output, and optionally the genuine current-source core native root:

```
dotnet build /workspace/ReactivePresentationFoundation/artifacts/sdk-provider-package-contract-stage/PackageContract.csproj -c Release --disable-build-servers
dotnet /workspace/ReactivePresentationFoundation/artifacts/sdk-provider-package-contract-stage/bin/Release/net10.0/PackageContract.dll run /workspace/ReactivePresentationFoundation/artifacts/viewport-controls-gate/source /workspace/ReactivePresentationFoundation/artifacts/sdk-provider-package-contract-execution /workspace/ReactivePresentationFoundation/artifacts/native
```

The helper publishes the actual compiler to the source tree's previously absent `artifacts/compiler` output, as required by the unchanged SDK project. It packs all 17 explicit projects with actual `dotnet pack`, net10.0 only, into the fresh execution output. Every package uses `0.0.0-sdk-validation`. It preserves actual child argv, exit codes, complete stdout/stderr log files and their hashes, package hashes, ZIP payload inventories, nuspec dependency declarations, CLR names/versions/public keys, before/after source hashes and final status. It stops on an actual failed child process or inspection. Source/project/config bytes are guarded and are not edited by the helper.

The optional core native root must have only linux-x64, a genuine manifest matching the current source fingerprint, actual matching binary hashes, and ELF64 x86_64 headers. The existing core artifacts currently satisfy this read-only provenance check: source fingerprint `0C0B74DA574B134EF0368E87FE83E2FCE6DBCE3BC33148DCF7E9B5C6A2234D65`, native module `e1f5d7bb93aaa4e0599216811b4dab4aee8c29938482eff15824a56a0dc94c8e`, window module `6bf1ad9f22387cfe607e14def96f8c4d41fff6111690d44cc5ad47415e8c0764`. Root must repeat the real checks during execution. These inputs establish one actual core RID. Optional media/viewport native roots and notice roots are explicitly empty; those adapters are managed-only packages. No fabricated engines or notices are supplied.

The inspector requires exactly17 IDs with the same validation version, exact repository license/icon bytes, one actual net10.0 runtime DLL per non-SDK package, and exact CLR identities. The SDK contains actual final b701 bootstrap, desktop native targets, version-baked SDK props and all actual compiler publication files. The SDK contains no runtime lib assets. First-party dependencies must use the shared validation version; all dependency declarations and ZIP payload hashes remain in the receipt.

These are scoped local validation packages. Passing this helper does not pass the product's full four-framework / Windows Reactive framework / six-native-RID `InspectPackages` distribution gate, and does not publish or sign anything. The product packing requirements remain unchanged.

If packages have already been created with the same commands, `inspect SOURCE OUTPUT [CORE_NATIVE_ROOT]` writes a separate `inspection-receipt.json` and leaves the process execution receipt intact. An inspect-only receipt proves package contents and current-source comparisons, not historical process execution. Existing compiler output prevents `run`; preserve it separately first under root's ownership. The helper does not delete historical output.
