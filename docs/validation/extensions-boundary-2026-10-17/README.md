# Extensions owner boundary: bounded source acceptance

This record accepts the actual `ExtensionsOwnerPolicy.cs`, `ValidateExtensionsOwner.cs` and changed `CompatibilityLoadContext.cs` routing against a source-guided public-boundary matrix. The [guide](../../extensions-owner-boundary.md) describes the behavior. This is independent of the ambient declaration/metadata receipt and of pending package-consumer integration. No shippable composition, exhaustive package graph, native Windows feature or security-enforcement claim follows from this record.

## Executed scope and provenance

One unfiltered TUnit coverage run on Linux .NET 10.0.12 completed successfully with 97 observations: one default-context preload, 45 public `WpfCompatibilityHost.Run` cases and 51 actual public `ValidateExtensionsOwner.Execute` cases. `records/coverage-deps-repaired-observations.json.gz` retains all original rows, returns, expected and actual exception types, messages, owner identities, paths, SHA values and MVIDs. Expected negative cases are assertions of rejection, not failed tests.

The fixture uses complete genuine official Windows runtime DLLs for four consumer target labels. Its dependency graphs are deliberately authored, source-guided test inputs. Names such as `package-net8.0` describe fixture graph shapes; they do not mean a real package consumer ran under that target's runtime. The runner executes on net10 only. The pinned physical assets are:

| Fixture target | SHA-256 |
| --- | --- |
| net8.0 | `234216D125B119D4B83C8FEDF76B9B766C74FC4F185BEEB0A7DE1D49DC54ACCE` |
| net9.0 | `17AFA41D3FDE99F68302FCA083D26F37C072892A93F885A5165C912A27C5DCCE` |
| net10.0, net11.0 | `54163AEF0B78412550C50FFE0826E53B6F39DD3CC718D1EB9D16B73C27FD75F9` |

The loader matrix includes package/reference owner shapes, RID target names, full and partial requests, lowercase and uppercase requests, requested and physical identity failures, wrong genuine target bytes, missing inputs, competing runtime/runtimeTargets owners, duplicate owners and malformed graph content. The task matrix covers its four phases, target-alias and moniker fallback, four target mappings, native backend rejection, missing/duplicate/competing inputs, wrong identity/bytes, resolved references, deps and publish-relative-path checks. Full rows remain authoritative.

The first attempt aborted in native dependency resolution after a genuinely malformed deps fixture reached the resolver (`std::logic_error`, `basic_string::_M_construct null not valid`). It did not pass: the launcher recorded exit 7 and the application reported exit 134. Its stdout/stderr and restoration receipt are retained under their original `coverage-*` names. The repaired fixture supplies a resolver-valid graph and tests the intended missing-target policy condition after resolver construction. Only the distinct `coverage-deps-repaired-*` run supplies accepted observations and coverage. No result from the aborted attempt is substituted into that run.

## Coverage and restoration

| Selected source | Executable lines | Executable branches | Result |
| --- | --- | --- | --- |
| Whole `ExtensionsOwnerPolicy.cs` | 54/54 (100%) | 50/50 (100%) | PASS |
| Whole `ValidateExtensionsOwner.cs` | 99/99 (100%) | 96/96 (100%) | PASS |
| Both new files plus changed loader routing | 158/158 (100%) | 160/160 (100%) | PASS |

All three gates use the same original unfiltered `records/coverage.cobertura.xml.gz`, SHA-256 `9CBFCEC0CAB48A4290A89AC8AE7CC2EC03B3D666B9B402EC48E89E316B3B0F04`. The aggregate gate selects complete new files and loader routing ranges 37–40 and 54–57. Its 98% threshold passes for both lines and branches. Whole-assembly percentages reported by TUnit have broader denominators and are not substituted for these source gates. Upstream DLL execution receives no RPF own-source coverage credit.

The original manifest pins sources, full recursive actor/runner/fixture inventories, PE/PDB bindings and MVIDs. Its audit pins the manifest hash and loaded modules/contexts. The repaired restoration receipt records exit 0, no timeout, unchanged complete inventories, unchanged sources and manifest, and restored bindings. Instrumented in-flight modules are recorded as loaded, while the restored PE/PDB bytes match their originals. The original absolute paths are provenance; they are not portable reproduction defaults.

The compatibility actor was built strictly with zero warnings and zero errors (`records/extensions-loader-v214/compatibility-build.log`). The actual private net8 task was independently built with zero warnings and zero errors (`records/extensions-task-v218/build.log`). Matrix source identities are:

| Source | SHA-256 |
| --- | --- |
| `ExtensionsOwnerPolicy.cs` | `3A99610B5B848413ADCC2854D775725699551706A098F4453CE677C87EC68863` |
| `CompatibilityLoadContext.cs` | `808DD52D2C67472D91B4E6D6ACF89CE3DDBA799BA2DE3383E7644AC49F8182A8` |
| `ValidateExtensionsOwner.cs` | `83E6B418F855290A1ABDABE3CA7B226E0D9F03377B7E0DD8F4F5EC17D31ED0F3` |

## MSBuild runtime and separate integration inputs

The task targets net8 and was compiled against SDK11's MSBuild reference assemblies. Its emitted Microsoft.Build references have assembly version `15.1.0.0`; the retained original manifest records their identities. Execution uses the genuine SDK10.0.401 MSBuild runtime closure in the net10 runner. `records/sdk10-msbuild-runtime-closure.json` is an explicitly derived extraction of that manifest's closure, including identities, references and exact hashes. No patched SDK11 runtime assembly or retargeted substitute is asserted. SDK8, SDK9 and full-framework MSBuild hosts have no execution claim here.

A separate strict four-target System.Xaml build and pack completed with zero warnings and zero errors. Its original logs and before/after source/input guards are retained under `records/extensions-four-tfm-v222/`. The first package was written to `/workspace/scratch/extensions-v222/single-feed`; it has different provenance from the matrix fixture and was not used for the coverage result. Fresh full-feed and consumer integration are pending independent acceptance.

`source/` snapshots the two new executable files, existing loader/host, private task project and props, official input props/targets, System.Xaml project, central package inputs and transitive package targets as observed while preparing this record. The three executable source hashes above match the coverage manifest. Other integration snapshots are pending inputs, not measured package evidence. `source/product-inputs-versus-head.patch` records the observed diff against HEAD at curation time.

The official whole-owner/forwarder and raw metadata distinctions remain in the [ambient receipt](../xaml-ambient-contracts-2026-10-17/README.md): one physical external owner and one forwarder; original raw metadata comparison **FAIL**; a separate narrowly pinned net10 policy with 21 rejection controls. This boundary receipt does not convert that raw failure into a pass.

## Retained evidence and reproduction

`archive-manifest.json` lists each original file's absolute source path, exact original bytes/length/SHA-256 and stored bytes/length/SHA-256. Gzip compression is deterministic (`mtime=0`) and preserves the complete original payload. `SHA256SUMS` covers every curated file except itself, including this README, derived closure and source diff. No DLL/PDB, bin/obj tree, nupkg, binlog or binary coverage payload is copied here.

```sh
sha256sum --check SHA256SUMS
gzip -dc records/coverage-deps-repaired-observations.json.gz > /absolute/fresh/observations.json
gzip -dc records/coverage.cobertura.xml.gz > /absolute/fresh/coverage.cobertura.xml
```

Reproduction requires the genuine pinned official inputs and canonical/reference packs, actual product actors, and the retained harness under `validation/SystemWindowsExtensionsActualV208/{Caller,Pack,Focused,Launcher,Shared}`. Use isolated build outputs and capture new hashes rather than overwriting this receipt. Configure the runner with a complete genuine SDK10 MSBuild runtime closure and use the graph fixture described by the repaired fixture manifest; running arbitrary package graphs is a separate integration check. The original manifest and restoration inventory identify every file needed to recreate the measured composition. A new execution needs its own source guards, bindings, complete observations, single unfiltered report and byte/MVID restoration receipts.
