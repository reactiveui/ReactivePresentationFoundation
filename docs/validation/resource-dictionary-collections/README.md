# Merged collection ABI evidence

This package records the isolated getter-only correction based on parent `28ae2aa` and its root integration over `e6d6bb0`. The canonical public property/getter now exactly matches the pinned Microsoft WPF 10.0.13 public declaration metadata. The internal observable collection, snapshots and mutation logic are unchanged. Root results below use the coherent runtime containing the previously committed resource hooks.

The unchanged genuine-reference actor `51a6da563c7652eacbc6e15615c417137689bdc48094b2015bc6ca6a751ed17e` passes its unrelated base control on both runtimes. Its canonical collection and dynamic-resource entries fail on the preserved baseline with `MissingMethodException` and pass with marker 31 on the candidate. Every positive observation also requires the actual private-context RPF framework identity. This is Linux execution of RPF, not native Microsoft WPF execution.

The original resource-hook observer `de7cf6963ac31821fb79598cf4f178e0359713e85460adcd21403ebe9202cad0`, whose first ordinary entry exposed the getter ABI blocker, is preserved separately and also passes unchanged after this correction. During authoring, an initial new collection fixture included an unrelated `ResourceDictionary.Remove(object)` return-signature difference. That call was removed before the product edit and before freezing the compared actor; initial source and DLL remain under `artifacts/resource-collection-api/genuine-initial*`. No compared actor or its shared source was corrected after the product edit.

The old RPF-compiled actor `140d9bd6ab9000099f57ae9dbdf4f0c47413f0e82521eff23c5f4290d2e4f338` passes on the old runtime and intentionally fails on the new runtime requesting the earlier ObservableCollection getter. Recompiling the same shared source against the corrected products yields `d66f8c230d4186bfc1a5df2185c73847d7cef0325f83377a53e4ec08b021310a`, which passes. This is the documented preview-RPF binary rebuild requirement, separate from unchanged WPF source/binary compatibility.

The fixed observer `364de8e213f5ceaee3a774b178c2085e8c811aa724c3439eb354e86669b4ad32` uses 256 warmups and 16,384 iterations per workload. Getter delegate, collection read, local lookup and merged lookup remain 0 B/op; add/remove pairs remain 216 B/pair. Setup reflection obtains a covariant getter delegate outside measured loops. Timings were recorded during concurrent compilation and do not establish a speed ranking. No native WPF performance comparison is claimed.

`candidate-audit-inputs.json` binds exact assembly guards; `candidate-audit-execution.json` records the manifest hash and public-metadata-only scanner execution. Getter snapshots compare exact selected public declaration rows; they are not full dictionary parity certification. Product manifests cover the six actual assembly families (DLL/PDB/XML). First actor/source hashes are retained. Raw validation results include failures intentionally; inspect their purpose rather than counting every false status as a regression.

Build/replay commands: [fixture README](../../../validation/ResourceDictionaryCollections/README.md), [measurement README](../../../benchmarks/ResourceDictionaryCollections.Measurements/README.md). Remaining API work and desktop-platform limitations remain in [the feature guide](../../resource-dictionary-collections.md).

## Managed regression checks

The isolated complete Presentation test actor002 compiled strictly (0 warnings/errors) and passed **1,446/1,446**, zero skipped, in 20.356 s over getter-only candidate PF `e7e28ecf99127d47c6dc1b51422292bd9d57e92dae9b5bf96fdf169812a695c9`. Its seven new cases are the earlier source variant before bounding the foreign thread join; they are not seven additional unique scenarios.

The final seven-case source adds a bounded five-second join/background test thread and naming/formatting corrections. A separate focused actor007 compiled strictly (0 warnings/errors, 8.59 s) and passed **7/7**, zero skipped, in 458 ms. It retains the same TUnit project, references and analyzers while excluding unrelated default source files. The final source and four actor identities are recorded separately. Earlier build attempts and diagnostics remain in `artifacts/resource-collection-api`; no diagnostic suppression was added to production code. Two narrow test-only suppressions deliberately preserve generic-interface dispatch and deterministic collection for weak-consumer lifetime verification, following existing test conventions.

Reproduce the bounded focused compile without cascading product builds after staging the tested product references:

```sh
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -c Release -f net10.0 --no-restore -p:BuildProjectReferences=false -p:UseSharedCompilation=false -p:EnableDefaultCompileItems=false -p:RPFTestProbeSource=/absolute/repository/tests/RPF.Presentation.Tests/ResourceDictionaryCollectionApiTests.cs -p:RPFTestProbeProject=/absolute/repository/tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -p:OutputPath=/new/focused-output/ -m:1 -nr:false -warnaserror
dotnet /new/focused-output/RPF.Presentation.Tests.dll --treenode-filter '/*/*/ResourceDictionaryCollectionApiTests/*' --results-directory /new/results
```

## Root integration

The strict combined PresentationFramework build has zero warnings/errors. Its actual DLL is `852134c0f5cc341fadd2afc4039da43044e20d19f9ac0f736d4307b8b93648a2`. The complete freshly compiled Presentation suite passes **1,464/1,464** cases, with zero failures/skips. A freshly compiled SDK actor `c7e7a7278c5bd5840460ef156bd6391bd11b65008077f4044b146fb568645eba` passes **390/390**, with zero failures/skips. Build servers were disabled and test parallelism limited to two. Source guards cover all 233 PresentationFramework inputs; product and private runtime guards cover the actual files exercised.

Independent verification replays six unchanged entries against this root closure: the three canonical collection entries, two original resource-hook entries and the fixed measurement observer. Each caller validates the actual private-context framework identity and exits successfully. Ordinary read/lookup operations remain 0 B/op and add/remove pairs remain 216 B/pair.

The sample, dashboard and observation probe were rebuilt against the corrected getter, all with zero warnings/errors. Their software-Skia checks pass: sample eight hook requests and 1,436 changed accent pixels; dashboard 12 requests and 1,792 changed pixels. Dashboard binding edits still change 934 pixels in each focused frame on owner thread 1. All four theme captures are byte-identical to the previous resource-hook integration; its inspected images are reused. The unchanged shared application sources had already compiled against genuine WPF references in that integration. This getter-only integration repeats rendering and consumer checks, without repeating native-window lifecycle verification.

The `root/` receipts retain process exits, counters, source/runtime guards, independent observations, allocation results and consumer JSON. No browser implementation or signing Python was changed. Native Windows and macOS validation remains outstanding.
