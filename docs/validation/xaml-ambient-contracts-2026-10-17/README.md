# XAML ambient contracts: root V224 evidence

The accepted own-source scope consists of `AmbientPropertyValue.cs` and `IAmbientProvider.cs`. The [summary](summary.json) distinguishes their accepted contract evidence from pending official-owner/package integration. The [guide](../../xaml-ambient-contracts.md) describes the public behavior. No broad parity baseline is changed.

The recorded 41-case execution is a **composed candidate**, using uncommitted `XamlAccessLevel` forwarding, official Extensions owner selection, loader and MSBuild/package inputs. Boundary acceptance remains pending. A two-file source commit plus these receipts would not turn that composition into a committed 41-case closure or establish package shipment. The forwarder snapshot is retained as a pending input, not included in the accepted two-file scope.

| Check | Recorded result |
| --- | --- |
| Full own-type metadata | PASS: both complete rows exactly equal their canonical rows; no source-owner exemption |
| Exact composed observations | PASS: 41 ordered unique IDs, 26 returns, 15 throws; complete ordered rows compared |
| Whole new AmbientPropertyValue file | PASS: 6/6 executable lines, 100%; branches 0/0, N/A |
| IAmbientProvider declaration proof | Five abstract MethodDefs, each RVA=0 and zero sequence points; coverage N/A |
| Pending AccessLevel forwarder | One external owner, zero declaration sequence points; upstream execution coverage N/A |
| Raw three-type reference metadata | **FAIL**, retained unchanged: three paths for one foreign getter attribute |
| Explicit official net10 getter policy | PASS; 21 narrow negative controls rejected |
| V224 process and restoration | PASS: launched process 413271 → collector 413338; full parent lineage and inventory restored |
| External owner/package boundary | **PENDING**; no shipment or committed composition claim |

`records/coverage-gates.json` records all six PDB executable start lines (20, 22, 23, 24, 30, 37), paired PE/PDB hashes, MVID and source checksums. Its denominator is the whole new implementation in the same single unfiltered Cobertura report, without exclusions. The report's SHA-256 is `a241091fe76793e45ce0c1a82aa02bfd632b4a8c019d6d1aff4d929484c08f34`. Zero branches are not reported as 100%. Existing global gates remain separate requirements.

`records/coverage-audit.json.gz`, `coverage-audit.json.actual.json.gz` and `coverage-audit.json.comparison.json.gz` retain full rows, exceptions, messages, nested values, loaded owners and contexts. No error field or message normalization is used. The genuine observations are the original full Desktop .12 results; the candidate loads the full official .13 net10 Extensions runtime asset. This is a public managed behavior corpus, with no native or security-enforcement conclusion.

`records/coverage-manifest.json.gz` pins source/build/harness inputs and recursive actor/runner/fixture inventories. `coverage-process-tree.json.gz` and `process.trace.gz` retain the independently observed parent/child lineage. `coverage-restoration.json.gz` records zero exit, no timeout, source/manifest equality, binding/runner restoration, full bytes/SHA/MVID and recursive inventory equality, including additions/removals. A zero test exit alone did not establish acceptance. Earlier attempts failed launcher acceptance; their concise preserved details are in `records/historical-failures.json`. V224 independently supplies the corrected full-lineage proof.

The tested actor was produced by the strict net10 V216 System.Xaml build (`records/producer-v216-sx-build.log`): zero warnings and zero errors. Its exact input/source before-and-after guards are retained alongside the log. Later four-target builds and packages are separate artifacts; they are not substituted for this tested actor.

The own runtime assembly MVID is `b6452a04-b4b6-42f0-b840-12b83cdf5ce3`. Instrumentation temporarily changes runner DLL bytes; in-flight actual-byte observations are retained rather than mistaken for immutable actor hashes. The restored own DLL SHA is `4592fad411f3dc3e4f9bcfde55a76950a81b8f39a4ae7c46de9cedc1afdbe2d8` and paired PDB SHA is `55f0abcb7f039ebabc404fb831533e182401b282a64002837df830f22c047124`.

## Raw metadata failure and explicit policy

`records/metadata-actual.json.gz` retains the original full three-type extraction. `records/own-two-metadata-proof.json` reports exact complete-row equality for the two own types. `records/metadata-comparison.json` retains the original raw **FAIL**. All three differences concern `XamlAccessLevel.get_PrivateAccessToTypeName`: the method attribute list, the property/getter method projection, and raw attribute-constructor metadata. They represent one upstream zero-argument `CompilerGeneratedAttribute`.

`records/policy-receipt.json` records the explicit `ambient-access-official-net10-getter-compiler-generated-v218` policy. It pins canonical bytes, serializer engine and scope, official owner full identity, runtime SHA/MVID and the runtime receipt, then admits only that exact getter attribute at those three paths. It grants no owner, nullable, raw-assembly-reference, signature, flag, layout, execution or behavior exemption. `records/policy-strict-original-comparison.json` still says FAIL; `records/policy-policy-comparison.json` records the separate adjusted PASS. `records/policy-controls.json` retains all 21 rejection controls. Policy success does not mean raw SDK metadata passed.

The pinned upstream owner is `System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51`, SHA-256 `54163aef0b78412550c50ffe0826e53b6f39dd3cc718d1eb9d16b73c27fd75f9`, MVID `3715c380-7019-49f0-9ea5-9d5f13dd2b79`. It is external code. No DLL/PDB, bin/obj tree or raw binary coverage payload is copied here.

## Reproduction and retained files

`archive-manifest.json` records the original absolute evidence path, original SHA-256/length and stored SHA-256/length for each copied artifact. Gzip members preserve original bytes and are deterministic. `SHA256SUMS` covers the entire curated directory except itself. From this directory:

```sh
sha256sum --check SHA256SUMS
gzip -dc records/coverage.cobertura.xml.gz > /absolute/fresh/coverage.cobertura.xml
gzip -dc records/coverage-audit.json.actual.json.gz > /absolute/fresh/actual.json
gzip -dc records/policy-canonical-copy.json.gz > /absolute/fresh/canonical.json
gzip -dc records/metadata-actual.json.gz > /absolute/fresh/metadata-actual.json
```

The retained utility sources are under `validation/XamlAmbientAccessParity/{Metadata,Evidence}`, `validation/XamlAmbientAccessActualV208/{Pack,Focused,Launcher,Coverage,Shared}` and `validation/XamlAmbientOfficialRuntimePolicyV218`. Build them in isolation with `DOTNET_PROCESSOR_COUNT=2`, `-c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers`. The metadata project pins the installed SDK10 MetadataLoadContext path; another installation must provide the equivalent reference. The canonical reference packs are WindowsDesktop/Core 10.0.13. Existing reference and actor paths in historical receipts are provenance, not portable defaults.

From the repository root, after building Metadata and Evidence:

```sh
/workspace/toolchains/dotnet/dotnet validation/XamlAmbientAccessParity/Metadata/bin/Release/net10.0/XamlAmbientAccessParity.MetadataV188.dll --compare /absolute/fresh/canonical.json /absolute/fresh/metadata-actual.json
```

The expected result is the retained three-difference FAIL. For a fresh actor, extract its actual `System.Xaml.dll` with the same metadata executable and compare without `--compare-source`. The own-two proof compares each complete own-type row, not a member-name subset. For the separately explicit policy, build `validation/XamlAmbientOfficialRuntimePolicyV218/Policy.csproj` and invoke its executable with canonical JSON, candidate JSON, `records/official-runtime-receipt.json`, pinned official runtime DLL and a fresh output directory. Its `--controls` mode additionally accepts the wrong-net8 candidate fixture; retain all failures and control receipts.

Full execution reproduction requires the externally retained frozen caller DLL/PDB and exact fixture manifest, matching actual product PE/PDB and the complete independent actor closure. These binaries are deliberately not vendored in this documentation. `records/frozen-caller.json` and the V224 launch manifest pin them. Do not rebuild the frozen caller to satisfy its pins. Use the actual harness `Pack references` mode to generate explicit full-identity references for every managed actor DLL, then build Focused with `CandidateDir`, `FixtureDir` and `ActorReferencesFile`; its project requires those independent inputs. The launcher positional arguments are actor directory, runner directory, fixture directory, actual harness source directory, product source directory, actor reference-props file, fresh receipt prefix and fresh result directory. Append `--coverage --coverage-output-format cobertura --coverage-output /absolute/fresh/results/coverage.cobertura.xml` for one unfiltered run. Coverage then accepts that report, the launch manifest, repository path and a fresh gate output JSON. `validation/XamlAmbientAccessActualV208/READY.md` contains expanded command forms; its preparation-era status is historical, while this directory records root V224 acceptance of the bounded composition.

Filters, list-only modes and custom settings are rejected. Keep the original frozen bytes and expected 41 complete rows. Never refresh pins to fit a changed actor/caller, copy genuine System.Xaml into the actor, or claim native Windows/macOS validation from this Linux run. Package/consumer boundary review must complete separately before extending this receipt's status.
