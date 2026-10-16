# Declared public runtime attribute reader

Program.cs, Inventory.csproj, global.json, NuGet.Config and ALLOWLIST.json are BYTE-IDENTICAL to the reviewed and compiled SOURCE002 witness. The allowlist mirrors hardcoded source constants; it is not a path-remapping input consumed by the program. Do not silently edit these files and claim the frozen tool produced new-path results.

The SHM package path, four reference paths, compiler SDK pin and original absolute input/output ledgers are **audit-witness inputs, not turnkey portable defaults**. A machine without those already verified inputs must stop. A separately reviewed version may parameterize paths and rerun provenance gates; copying/renaming this tool alone does not recreate the original environment or constitute admitted metadata execution. NuGet.Config clears feeds and there are no PackageReference/product references. An ordinary restore still needs the pinned installed SDK/framework packs; no download fallback is provided.

Original roots:

- Source: `/dev/shm/rpf-public-runtime-attribute-inventory-plan/source002`.
- Pilot compiler and SX preflight/scan: `/dev/shm/rpf-public-runtime-attribute-inventory-run001`.
- Remaining sequential preflight/scans: `/dev/shm/rpf-public-runtime-attribute-inventory-remaining001`.
- Existing package/signature receipts: `/dev/shm/rpf-namespace-oracle-feasibility/acquisition`.

The historical `records/source/SOURCE-READY.sha256` references its ORIGINAL source root's files.sha256 and prior PLAN. That source files manifest is retained here as `records/source/original-files.sha256`. The pilot/remaining historical READY/files ledgers likewise use their original roots. They are not payload manifests to check from this new directory. Current publication payload bytes are covered by `docs/validation/public-runtime-attributes/files.sha256` (repository-root relative); external original raw/build/compiler/tool inputs use the original CWD/absolute entries described below.

Original compiler command/normal zero-warning log, actual182Csc paths/hashes, extra config/restore/compiler hashes and tool output identities are in records/pilot. It used SDK11.0.100-rc.2.26504.105 with targetnet10/installed public NETCore refs10.0.13. This reader is BCL metadata tooling, not a product build and not Microsoft implementation execution. Existing code uses SHA1 only for the CLR public-key-token derivation; package/asset/input guards use SHA256.

After separate execution admission, the original environment's bounded reproduction was:

```sh
cd /dev/shm/rpf-public-runtime-attribute-inventory-plan/source002
dotnet build Inventory.csproj -c Release -p:UseSharedCompilation=false -m:1 -nr:false
dotnet bin/Release/net10.0/Inventory.dll preflight /new/unused/SX-preflight System.Xaml
# Inspect actual preflight identity/hash/length/reference facts BEFORE admitting scan.
dotnet bin/Release/net10.0/Inventory.dll scan /new/unused/SX-scan System.Xaml
```

The same unchanged compiled tool then ran WindowsBase, PresentationCore and PresentationFramework in that order, each separate new preflight/scan directories, stopping on failure. Exact allowed names are case-sensitive/unique. No arbitrary asset path, dependency resolution, fallback package, extraction or output overwrite is accepted. Every scan repeats selected preflight before traversal. No runtime/private Microsoft API is called. Selecting one asset does not inspect the other three ZIP members; package hashing itself reads the signed container bytes.

To check original witness outputs while they remain retained, use `sha256sum -c raw-output.sha256` in the pilot root and `sha256sum -c raw-outputs.sha256` in the remaining root. For the copied maps provide the absolute copied map path while retaining that original CWD. The corresponding source READY/files and original pilot/remaining README describe the original scopes. Absolute compiler/config/tool and original dependency source-presence ledgers are frozen historical identities; after future archival/path retirement they remain historical, not automatically valid current-path proofs.

No full raw inventories are shipped. The selected known-declaration JSONL is only three public classes per side, not the complete raw dataset. Future readers must distinguish attribute absence from unresolved decoding, a missing declaration/return row from empty attributes, raw scoped signature mismatch from a named pairing, and active class work from an already published repair. Enum/nonpublic schemas remain intentionally unresolved. No new product implementation, converter algorithm, worklist mutation, native parity or optimization claim is granted by this source.
