# Reproduction and independent review

Use a fresh output root outside the source, actor, frozen fixture and runner trees. Recorded absolute paths identify the accepted run; substitute new paths for a fresh replay. Never rebuild or edit a frozen caller or expectation. A changed product source requires a new product build and actor/PDB/source proof; an expanded XML change requires a reviewed scope pin before coverage collection.

## Verify retained evidence without executing products

From this record directory:

```bash
sha256sum -c SHA256SUMS
sha256sum -c external-coverage-reports.sha256
```

The second command requires the three original external reports to remain available. From the repository root:

```bash
sha256sum -c docs/validation/xaml-object-writer-services-2026-10-17/inputs/scoped-sources.sha256
```

For a compressed receipt, `gzip -dc path/to/receipt.json.gz` recovers its original bytes. Compare the expanded hash with `evidence/uncompressed-originals.sha256`; `provenance/retention-index.json` identifies the original file path and hash without depending on archive timestamps. The source archive contains repository-relative paths and can be extracted into a new review directory.

## Rebuild and replay actual products

Root's strict product build and source guards are retained in `evidence/build/writer-services-v289/`. Build the real Release net10 System.Xaml product with warnings as errors and the repository analyzer settings, then stage independent complete actual actor directories including matching DLL/PDB and dependencies. Use the PDB's exact source owners. Keep actual runtime dependencies separate from official oracle assemblies. Each runner must reference only its independent actor's explicit dependency closure.

The exact accepted product build invocation was:

```bash
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
dotnet build src/RPF.System.Xaml/RPF.System.Xaml.csproj -c Release -f net10.0 \
  -p:TargetFramework=net10.0 -p:BuildProjectReferences=false -m:1 \
  -p:UseSharedCompilation=false --disable-build-servers
```

Capture combined stdout/stderr in a fresh log and preserve the complete pre-build source SHA inventory and post-build `sha256sum -c` output. Repository build policy supplies warnings-as-errors and analyzers; do not override it. The separate v295 net8/net9/net11 build-only checks use the same command with both framework values substituted and retain their own source guards. Actual metadata/runtime/coverage still use the net10 actor.

Use the existing concrete build/launch/gate recipes in the [writer READY](../../../validation/XamlObjectWriterActualV198/READY.md), [services READY](../../../validation/XamlServicesActualV198/READY.md) and [XML READY](../../../validation/XamlXmlMarkupActualV270/READY.md). Their historical example paths are templates; use unused directories and the final source checkout. The accepted runs used independent writer/services runners under `/workspace/scratch/writer-services-v289`, XML runner `/workspace/scratch/xml-markup-v292/runner`, writer/services receipt prefix under `/workspace/scratch/writer-services-v289/receipts`, and XML prefix `/workspace/scratch/xml-markup-v292/results/coverage`.

Collect one complete unfiltered Cobertura per independent harness, with no filters, exclusions or coverage settings files. Each sole test runs its frozen public caller unchanged plus separately labeled source-guided assertions. Preserve the entire candidate observations, full diagnostics, comparisons, TUnit stdout/stderr/JSON, source/actor/fixture manifests, parent-owned live process-tree proof and restoration receipts. The gate must use the actual paired PE/PDB and exact report bytes. A zero process exit without row/count/identity proof is insufficient.

Writer requires exactly 200 ordered unique cases (110/90); services exactly 151 (87/64); XML requires old265 plus immutable94 in one actual process, for exactly359. Run each existing coverage gate with the same declared scope: 15 whole executable writer/settings files and complete `SetLineInfo`; whole Services and the changed Writer throw; XML's current pinned diff plus all eleven entire new private helpers. Global/per-area line and branch minimums remain 98%, including every executable start point in the paired PDB. Record zero-branch scopes as N/A for percentage. The accepted counts are in the README, and the original full gate receipts remain authoritative.

Strict metadata reproduction uses [the existing helper](../../../validation/XamlWriterServicesStrongMetadataV197/README.md) and its immutable canonical scope. Extract the actual System.Xaml DLL from the staged actor and run `--compare` against the unchanged canonical JSON. Require PASS, empty differences and `sourceDeclaredOwnerExempt: false`; preserve physical `AccessLevel` ownership. Independent helper canonical extraction, self-comparison and all 15 negative controls in both modes are retained in `evidence/metadata-helper/`.

## Genuine oracle confirmation

The [writer canonical handoff](../../../validation/XamlObjectWriterParity/HANDOFF.md), [services frozen reproduction](../../../validation/XamlServicesParity/REPRODUCE.md) and XML READY preserve original genuine commands, immutable caller identities and official closure requirements. Verify official/package/caller/source hashes before and after. Genuine runs use the original frozen entrypoints and genuine 10.0.12 closure; candidate replay uses the authored public collector entrypoints and product actors. The original services recipe reserves `COMPlus_ReadyToRun=0` for genuine execution; use each candidate harness's own documented invocation.

For XML94, use the exact unchanged frozen CallerHost/caller recipe in XML READY and compare the entire fresh public result array with the immutable expectation under its Stack-only typed-error policy. Retain the outer genuine identity/loaded records separately. Preserve the old265 fixture and generic supplement unchanged. Retain fresh genuine outputs externally; do not replace the accepted capture or infer new expected behavior from a candidate.
