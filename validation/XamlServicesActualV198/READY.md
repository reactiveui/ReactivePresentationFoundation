# READY for root-owned build/execution — v198

## Latest accepted actual result — v289 (2026-10-17)

The final strict Release .NET 10 System.Xaml build passed with **0 warnings, 0 errors, 14.85 seconds**. The unchanged services corpus matched exactly: **151 unique ordered rows, 87 successes, 64 expected failures and zero stable differences** under its frozen projection. All five independently labeled source-guided probes passed separately. Whole `XamlServices.cs` coverage is **79/79 executable lines and 16/16 branches**; the complete changed `XamlWriter.WriteNode` unknown-node throw span is **1/1 line**, with branch coverage N/A because that span has zero branches.

All 85 selected writer/settings/factory/services metadata rows pass with no owner exemption. Actual actor/source/caller guards, paired PDB, parent-owned live kernel lineage and restoration pass. The coupled XML v292 run now passes 359 frozen cases and the final changed-scope coverage gate. See the [durable validation record](../../docs/validation/xaml-object-writer-services-2026-10-17/README.md) for raw observations, diagnostics, policies, identities, external unfiltered reports and source snapshot. Acceptance is bounded to this composed managed scope, without native Windows, all-TFM, package or whole-WPF claims.

## Historical results and preparation

The earlier v275 XML HOLD and preparation instructions below are retained as dated history and are superseded by the accepted results above.

## Root actual result — v275 (2026-10-17)

Root completed the actual frozen XamlServices run against the v275 product build. The unfiltered strict run completed with **0 warnings, 0 errors, 12.98 seconds** (`/workspace/scratch/writer-services-v275/build.log`). The unchanged frozen corpus matched exactly: **151 rows, 151 unique IDs, 87 successes, 64 expected failures, zero stable differences**. All five separate source-guided probes passed; they are not genuine corpus rows. Original source/fixture identities, actor SHA/MVID, paired PDB, kernel process-tree lineage, and restoration checks passed. See `/workspace/scratch/writer-services-v275/receipts/services-audit.json`, `services-audit.json.actual.json`, `services-audit.json.comparison.json`, `services-restoration.json`, and `services-process-tree.json`.

The unfiltered scoped coverage gate passed: whole `XamlServices.cs` **79/79 lines and 16/16 branches**; the changed `XamlWriter` unknown-node throw span **1/1 line**, with zero branches in that span. See `services-coverage-gate.json` and the retained raw report at `/workspace/scratch/writer-services-v275/results/services/coverage.cobertura.xml`.

This is a dated v275 result for source identities captured in those receipts. Three XML files were modified in the wider task; their old 265-row comparison passed, but the new 94-row comparison currently has 73 differences. Therefore combined XML acceptance remains **HOLD**. This XamlServices result does not establish acceptance of the coupled XML change or the full section. The preparation details below describe the historical handoff and its original pre-run state.

## Historical preparation and execution instructions (pre-v275)

Preparation only. **HOLD actual integration/execution until the separately owned real XamlObjectWriter/XamlObjectWriterSettings prerequisite is ready.** ProductDraft's 14 overloads remain untouched and held. No product, Focused, Launcher, Coverage, or product-test build/execution occurred. Only isolated Pack metadata/packaging was built/run. No frozen caller rebuild, Git operation, Python/JavaScript script, private product call, or method-body inspection occurred.

Validation-only readiness repair dated **2026-10-17 (v233)** refactors Launcher into private helpers, qualifies reflection Assembly uses against TUnit implicit HookType names, delegates the sole test to a private static helper, and adds independently parent-captured Linux process ownership. Original `records/harness-source.sha256` is retained unchanged as the original preparation snapshot; `records/harness-source-2026-10-17-v233.sha256` explicitly records the repaired validation sources. This repin applies only to validation source, never frozen caller/expected bytes or fixture pins. Root alone owns semantic builds, actual collection, tests and commits. **Fast HOLD:** do not promote the 14-overload Services draft before the actual writer prerequisites and root's hourly source freeze are complete.

The sole `[NotInParallel]` TUnit test invokes unchanged authored public `XamlServicesParityV178.Program.Collect(string)`. Public source inspection confirms that only Main/Genuine require Microsoft runtime hashes; Collect is the authored candidate entrypoint. Caller remains compiled against genuine references. Exact ordered **151 unique IDs**, **87 successes / 64 expected failures**, full results/state/trace and recursive error key sets/fields are required. Process exit alone is insufficient.

The stable projection is exactly canonical Oracle/Verifier.cs and DESIGN-HANDOFF.md: recursive Raw/StackTrace are diagnostic-only; Message is diagnostic-only for exactly XamlParseException, XamlObjectWriterException, XamlXmlWriterException and XamlObjectReaderException when types agree. Full diagnostics and every diagnostic difference remain retained. There is no broader error ignore. Five independent product assertions follow canonical comparison in the same test: empty Save filename, no line interfaces, no consumer interface, zero line number, and declining consumer. These meaningfully exercise held-draft branches and are never genuine corpus rows. Canonical unknown-enum rows exercise the existing XamlWriter.WriteNode unknown-node throw.

## Pinned fixture inputs

Frozen/manifest.json pins all **26 recursive fixture files** and every original source/build/generated-document/evidence path. Guard rejects additions/removals, checks every file SHA, original caller MVID, full CodeView GUID/age/path, portable PDB ID, PE deterministic PDB checksum and every original/capsule PDB source checksum. Do not refresh pins to accommodate edits. Frozen/expected-case-ids.json is the complete ordered ID list. `records/frozen-files.sha256` enumerates every retained input, including manifest; the manifest also enumerates every input except itself.

| Input | SHA-256 / identity |
|---|---|
| Fixture manifest | `f9f7c4252f53b4ce362d77774322eabc5449d138f8514db608bd7b432ddfd4d0` |
| Caller DLL | `b5ede649db96e5cf301f2e9c7b5f6a78c7467e3a2e59d9a457bf0907055c2469` |
| Caller PDB | `864e51452df482593e67f4aaa71f9327a51e812dd973a04b0b93696bdd2a4d84` |
| Caller MVID | `d8a55cb3-e3b9-4aec-9af8-193f5547ea8a` |
| CodeView GUID / age | `b73f0f59-a563-4c96-827a-a93fc6222a66` / 1 |
| Expanded expected.json | `ce84d53b96296c1693c914bcb835121825cfd668d31175957a3f6d843ff092a0` |
| Ordered case IDs | `57859f0ae8f4b16b9c247e7d3e2f7069f13168d4515f45737af93c34a51bdfa9` |
| Compressed genuine expectation | `a22e4d8aa32600a0448c8a2809d41923a90e58775c208a8edcb0026ca84f132f` |
| Original identity | `921460ca3e177fa519db78ff8ee209c3be3259c6b2d310238404d397c76ac1a8` |
| Original capsule | `28d11697cc19e6d589ad30ab24245c9b2329891278e0206e214aed83c4d4fa16` |
| MetadataLoadContext helper | `ae8ac235eb36ca5e9cf58fc846eef850bd443632e9f972698094ae146f93523c` |
| Original handoff | `cb0eb5c3f0e35f65dbb6793df2f224a02be97a9b110e3b843f32a6cd062d70a1` |

The authored caller replaces original validation/XamlServicesParity/records/work/load.xaml and save.xaml and reads fixed absent.xaml for canonical filename diagnostics. These working files are not frozen source/evidence pins. Keep absent.xaml absent; do not rewrite fixture paths.

## Root commands after prerequisite readiness

Prepare a **fresh independent actor** from the final isolated actual net10 product output closure, preserving every DLL/PDB/dependency file. At minimum System.Xaml, WindowsBase, RPF.WindowsBase and RPF.Core DLLs are required, with matching System.Xaml.pdb and exact actual source checksums. Every actor DLL receives an explicit private reference and must appear in Focused.deps.json. No official desktop implementation/frozen caller belongs in actor. Freeze actor before building Focused. Actor, runner, fixtures, launcher and results/receipts must be separate external trees. Never reuse old directories.

The commands assume root has prepared /workspace/scratch/xaml-services-v198-actor from its final actual build. Substitute /workspace/rpf-wb-stageb-v135 with the exact final product checkout whose XamlServices.cs/XamlWriter.cs paths appear in that actor's PDB. Root alone builds/runs these projects. There is no product ProjectReference or frozen source compilation.

```bash
mkdir -p /workspace/scratch/xaml-services-v198-fixtures
cp -a /workspace/ReactivePresentationFoundation/validation/XamlServicesActualV198/Frozen/. /workspace/scratch/xaml-services-v198-fixtures/
/workspace/toolchains/dotnet/dotnet build /workspace/ReactivePresentationFoundation/validation/XamlServicesActualV198/Focused/Focused.csproj -c Release -p:CandidateDir=/workspace/scratch/xaml-services-v198-actor -p:FixtureDir=/workspace/scratch/xaml-services-v198-fixtures -o /workspace/scratch/xaml-services-v198-runner
/workspace/toolchains/dotnet/dotnet build /workspace/ReactivePresentationFoundation/validation/XamlServicesActualV198/Launcher/Launcher.csproj -c Release -o /workspace/scratch/xaml-services-v198-launcher
/workspace/toolchains/dotnet/dotnet /workspace/scratch/xaml-services-v198-launcher/XamlServicesLauncherV198.dll /workspace/scratch/xaml-services-v198-actor /workspace/scratch/xaml-services-v198-runner /workspace/scratch/xaml-services-v198-fixtures /workspace/ReactivePresentationFoundation/validation/XamlServicesActualV198 /workspace/rpf-wb-stageb-v135 /workspace/scratch/xaml-services-v198-receipts/plain --results-directory /workspace/scratch/xaml-services-v198-results/plain
/workspace/toolchains/dotnet/dotnet /workspace/scratch/xaml-services-v198-launcher/XamlServicesLauncherV198.dll /workspace/scratch/xaml-services-v198-actor /workspace/scratch/xaml-services-v198-runner /workspace/scratch/xaml-services-v198-fixtures /workspace/ReactivePresentationFoundation/validation/XamlServicesActualV198 /workspace/rpf-wb-stageb-v135 /workspace/scratch/xaml-services-v198-receipts/coverage --results-directory /workspace/scratch/xaml-services-v198-results/coverage --coverage --coverage-output-format cobertura --coverage-output /workspace/scratch/xaml-services-v198-results/coverage/coverage.cobertura.xml
/workspace/toolchains/dotnet/dotnet build /workspace/ReactivePresentationFoundation/validation/XamlServicesActualV198/Coverage/Coverage.csproj -c Release -o /workspace/scratch/xaml-services-v198-coverage-gate
/workspace/toolchains/dotnet/dotnet /workspace/scratch/xaml-services-v198-coverage-gate/XamlServicesCoverageV198.dll /workspace/scratch/xaml-services-v198-results/coverage/coverage.cobertura.xml /workspace/scratch/xaml-services-v198-receipts/coverage-manifest.json /workspace/rpf-wb-stageb-v135 /workspace/scratch/xaml-services-v198-receipts/coverage-gates.json
```

Coverage tool uses net11 because existing repository ChangedCodeCoverage, which it references, targets net11. Focused/Launcher/Pack target net10. No new settings, filters or module/source/global exclusions. Launcher accepts only shown unfiltered coverage/results arguments. Existing global gates remain separate.

Each launch produces nine fresh artifacts: -manifest.json, -audit.json, -audit.json.actual.json, -audit.json.comparison.json, -audit.json.collector.stdout.txt, -restoration.json, -tunit.stdout.txt, -tunit.stderr.txt and -process-tree.json. Full observations, recursive errors and diagnostics remain in actual/comparison files. Comparison retains both caller/runtime identities and diagnostic differences. Audit contains exact ID/count proof, five separate labeled probes, its own process ID, loaded paths/MVIDs and failure details. Launcher independently rechecks exact IDs/counts and full observations. Its process-tree receipt captures live `/proc/<pid>/stat` PPID/start ticks/raw stat, arguments, executable and only the manifest/output environment bindings; it hashes all three observation artifacts. The own audit PID and identical replay/comparison proof PID must identify one captured runner, with an unbroken start-time chain to the launched process. Coverage may execute in a descendant process; equality with the initially launched PID is not assumed. Discovery enumerates `/proc` PPIDs directly, never task/children.

Before collection launcher proves actor/caller full bytes/SHA/MVID against runner, fixture pins, explicit private deps, actual DLL/PDB pairing and complete recursive actor/runner/fixture inventory. It snapshots every recursive managed runner DLL MVID and the recursive actual product `src`/harness source inventory (excluding bin/obj and harness records). During instrumentation adapter hashes **only immutable actor/fixture/source files** and checks loaded **runner paths/MVIDs only**; frozen Collect's in-flight runner hashes are retained evidence, never byte guards. The **180-second process-tree watchdog** kills the entire collector tree. Afterwards launcher checks complete recursive inventory including additions/removals, source/manifest equality, restored runtime complete bytes/SHA/MVID and full observation proof. Keep all results external.

Coverage uses **one unfiltered report** for two separate >=98% executable line **and** >=98% branch gates: **whole new XamlServices.cs**, and the final changed **existing XamlWriter.WriteNode unknown-node throw span**, located from its exact canonical message rather than a stale line number. Utility validates actor DLL/PDB pairing, PDB source checksums, launch source/actor pins and every whole-file PDB executable sequence-point start line against the report denominator. Comments/declarations are not executable denominators. No coverage result is claimed. If final source splits Services into additional files or expands the Writer patch, root must extend scope before collection.

Fresh metadata acceptance, real ObjectWriter completion, actual product/analyzer builds, full frozen comparison, focused/regression tests and coverage remain root-owned. Harness readiness does not establish candidate parity or authorize early draft activation.

Preparation receipts are `records/fixture-verification.txt`, `records/frozen-files-check.txt` and `records/syntax-only.txt`. The isolated Pack tool parsed all nine authored C# files for syntax only, with no binding/emission/execution of Focused, Launcher, Coverage or product. Semantic compilation and actual collection remain root's work.

The v233 syntax-only and frozen-file checksum rechecks are retained separately in `records/readiness-repair-2026-10-17-v233.txt`. No parity, analyzer or coverage pass is claimed by preparation. Root must use fresh actor/runner/fixture/launcher/results/receipt directories after its final product/source freeze; the command recipe above remains root-owned and held until writer prerequisite readiness.
