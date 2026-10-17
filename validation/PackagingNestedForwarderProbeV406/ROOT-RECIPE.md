# Root probe recipe and remaining gates

## Completed bounded desktop fixture (2026-10-17)

Root strictly rebuilt Reader and Carrier successfully after the first builds failed with
CA5350 and CA1016. The original logs are retained unchanged; fixed logs and exit codes are
in `artifacts/packaging-forward-probe-v406/`. `Carrier/Forwarders.cs` carries an explicit
AssemblyVersion attribute because `GenerateAssemblyInfo=false` prevents the project property
alone from emitting it.

The desktop fixture used `/workspace/ReactivePresentationFoundation/artifacts/resource-reference-exception/oracle/System.IO.Packaging.dll`
as the **compiler reference** and as the **runtime metadata input**. The retained
`desktop-result.json` records reader `Pass=true`, `Failures=[]`, `MigrationReceipt=false`.
This genuine desktop implementation is not a portable reference/runtime asset selection.
The Reader parsed PE metadata and did not load or execute the genuine DLL. The childless
reference-only negative was pending when this recipe was first written; root later ran and
preserved it as described under “Root-run outcomes recorded 2026-10-17” below. See
`docs/validation/packaging-nested-forwarder-probe-2026-10-17/README.md` for exact hashes,
commands and the four-row observation.

## Portable validation plan (historical; see root outcomes below)

1. Review the exact source chain in REPORT.md and verify retained source/input SHA-256.
   Independently verify installed csc version `5.12.0-1.26504.105` and full commit
   `820230c386db5b0106c5430b3e5aee92a7826bf5`. The local global.json selects SDK
   11.0.100-rc.2.26504.105 without SDK roll-forward. Do not use a different compiler silently.
2. Select genuine official Packaging and Permissions package archives separately. Freeze
   original URL/package/version, archive SHA-256/signature evidence, each extracted entry
   path and SHA-256, exact assembly identity, reference/runtime roles and dependency closure.
   Root alone downloads/extracts selected binary fixtures. The local desktop ref packages
   are genuine retained inputs but provide no portable runtime closure. Do not create a
   local substitute dependency or alter visibility to satisfy this probe.
3. Inspect the selected compiler and runtime Packaging inputs using the metadata reader.
   The positive compiler input must physically contain Package+PartOperation and
   PackUriHelper+ValidatedPartUri with raw NestedAssembly visibility. A normal reference
   assembly omitting them is an intentional negative case. If the official package has
   distinct ref and lib assets, use those exact roles in the record. An implementation
   used as compiler reference must be explicitly identified as such; do not call it a ref
   asset. Ordinary automatic NuGet reference selection may choose the childless ref asset.
4. Build the independent reader and carrier below. Retain full build logs/binlogs, actual
   compiler reference list and file hashes; the PackagingInput property alone is not proof
   of compiler selection. Keep outputs under this V406 directory, in separate folders for
   each input scenario. This is a bounded net10 validation, not a four-TFM product build.

Example commands for root, after fixture selection (replace the two selected paths):

```bash
cd /workspace/ReactivePresentationFoundation/validation/PackagingNestedForwarderProbeV406
probe_dotnet=/workspace/toolchains/dotnet/dotnet
probe_input=/absolute/path/to/selected/official/compiler-input/System.IO.Packaging.dll
probe_runtime=/absolute/path/to/selected/official/runtime/System.IO.Packaging.dll
probe_permissions=/absolute/path/to/selected/official/runtime/System.Security.Permissions.dll
probe_canonical=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/WindowsBase.dll
"$probe_dotnet" build Reader/Reader.csproj -c Release -bl:records/reader-build.binlog
"$probe_dotnet" build Carrier/Carrier.csproj -c Release "-p:PackagingInput=$probe_input" -bl:records/carrier-build.binlog
"$probe_dotnet" Reader/bin/Release/net10.0/RPF.Validation.PackagingForwardReader.dll \
  "$probe_canonical" Carrier/bin/Release/net10.0/RPF.Validation.PackagingForwardProbe.dll \
  "$probe_input" "$probe_runtime" "$probe_permissions" > records/selected-result.json
```

Root may first use the retained genuine desktop implementation at
`/workspace/ReactivePresentationFoundation/artifacts/resource-reference-exception/oracle/System.IO.Packaging.dll`
as **both compiler input and runtime metadata input** for a narrowly labeled desktop fixture.
That tests compiler mechanism against historical bytes only; it does not establish portable
shipping provenance. Hash before/after and retain its historical V178 evidence explicitly.

For the reference-only negative, rebuild in a separate output/intermediate directory with
`/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.IO.Packaging.dll`
as compiler input; keep the implementation as runtime input. Source predicts only the two
outer rows, with both child rows missing. Reader exits 1 and reports exact failures. Preserve
that original failure. Do not edit the reader or fixtures to turn this negative into a pass.

For a positive implementation-input result, expect exactly four rows, two top-level
AssemblyReference implementations with raw 0x00200000, two child ExportedType implementations
with raw zero, exact linked parent names and physical Packaging identity equal to canonical
v10. Absolute row numbers inside this four-row carrier will differ from canonical 10/11/19/20;
that difference is reported and never rewritten. Type names, attributes and identities are
not normalized. Extra automatic child exports fail the bounded exact-four check and must
be reviewed against their real compiler input; do not suppress them.

Build twice into independent output/intermediate roots with deterministic path mapping and
compare PE/PDB bytes if asserting reproducibility. Record complete input paths and actual
compiler command. If a selected input lacks either child, this route cannot emit its row;
select appropriate genuine compile bytes or retain HOLD. A custom metadata emitter is not
needed merely because C# cannot name an internal child; the native compiler already walks
it. Do not introduce a metadata editor as a fallback to make a failed case pass.

The reader's optional Permissions snapshot is observation only. Even a four-row PASS is
`MigrationReceipt=false` and does not pass all 25 remaining exports, the 63-row inventory,
per-TFM runtime closure, signing/PDB provenance, V325 receipt consumers, package gates,
caller gates, Windows isolation or full Stage B acceptance.

## Root-run outcomes recorded 2026-10-17

The official `System.IO.Packaging` 10.0.0 package `lib/net10.0` asset was used as both
compiler reference and runtime metadata input. `System.Security.Permissions` 10.0.0
`lib/net10.0` was also selected for observation. Root's raw portable JSON and compact input
receipts are preserved at
`docs/validation/packaging-nested-forwarder-probe-2026-10-17/evidence-v420/`. The selected
portable input passed the bounded four-row check. This result is specific to net10.0 and the
recorded inputs; it is not a four-TFM or shipping-closure result.

The reference-only negative has also run: canonical WindowsDesktop 10.0.13
`ref/net10.0/System.IO.Packaging.dll` as compiler input emitted two outer rows and no nested
rows. Reader exited 1, preserving the expected negative and its exact missing-child
failures. NuGet signature verification command exit was 0; the retained log reports
NU3018/NU3028 revocation checks as unknown because the CRL server could not be reached.
This records command outcome and warning, not a fully trusted signature conclusion. The
separate all-25-row probe remains Preparing, and Stage B migration receipt remains false.
