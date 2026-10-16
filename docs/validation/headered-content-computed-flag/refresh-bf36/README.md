# Current bf36 refresh of computed HasHeader

The upstream pull advanced to `bf36f356abc516ae2751b4cd78f95550d93110ed` before HCC publication. It moves CurrentChanging/Sort declarations and Control/ContentControl layout bridges to generated templates, adds generation for a WB test EventSource, and rewrites WB/PF tests. The accepted 058 packet and its 2,687-test run remain immutable historical evidence. This addendum replaces their current-source and current-suite claims. It adds no product policy or assertion changes: all seven authored source files match the previously accepted hashes.

Fresh normal products were built in separate owned Git clones: baseline WB/PF without the change, then candidate WB/PF. Builds used the ordinary project imports/analyzers/generator, net10.0, BuildProjectReferences=false, UseSharedCompilation=false, both copy-local properties false, and no version override. All four builds and both fresh actors passed with zero warnings/errors; observed native-copy items were empty. SourceLink transport was empty in the shared clones; generated AssemblyInfo and exact Csc inputs are pinned rather than claimed byte-identical to the historical build.

| Fresh build | Actual elapsed |
| --- | --- |
| Baseline WB | 9.10s |
| Baseline PF | 26.47s |
| Candidate WB | 9.32s |
| Candidate PF | 26.10s |
| WB actor (Array owner) | 26.79s |
| PF actor | 40.52s |

`relocated-public-contracts001.json` compares all six moved own declaration types against the accepted old058 implementations: rich public/protected callable/property/event metadata, raw nullable/default/custom attributes and all fields match. Actual method orders are retained separately; no token, reflection-order, PDB or whole-PE identity is asserted. The complete candidate-versus-current-baseline audits pass without mappings or exclusions: WB retains 82 types/966 methods/891 bodies/281 fields and adds only the two reviewed helper methods; PF retains 347 types/4,015 methods/3,904 bodies/1,543 fields and changes only HCC.OnPropertyChanged plus the exact reviewed zero-instance-field compiler singleton/delegate cache. DO instance fields and existing publication machinery remain unchanged.

Both original AppGuard routes were replayed with the exact frozen physical actor. The new current baseline still yields Header=null/HasHeader=true; the candidate yields raw/effective Header=null/HasHeader=false before and after a separately requested layout. Each guard runs once, Header notifications/hooks twice, HasHeader Begin/End zero, and no unexpected errors. The private host reports actual .NET 10.0.12, exact CoreLib SHA26304a… and five actual implementation owners, with no native load.

Fresh focused tests pass 12 helper + 2 PF cases. One current combined regression passes **2,688 = 638 WB + 1,875 PF + 175 Skia**, no failed/skipped results and actual process exits0. The XML classifier checks every UnitTestResult and every counter. The count is read from current TRX, not inherited from old637 WB. WB and PF actors compile the upstream rewrites and the new generated EventSource; the unchanged Skia actor is rerun on this whole closure. The WB worker's initial outer shell returned1 despite its persisted test exit0; the explicit subsequent runtime postcheck passed, without a test rerun. Its raw receipts remain frozen.

The shared closure includes unchanged **unpublished Array27/SX74114f0c** and the helper/HCC changes. HCC and Array commits remain separate. Array's actual old/current/compiled SX generated-output equality and this refresh's PC equality justify retained SX/PC products; Core/facade inputs have no selected changes. No Browser, native, Skia product, or unaffected dependency rebuild occurred. Existing Group helper72B/warm/lifetime and first-use HCC cache limitations remain historical scoped measurements; this refresh makes no new cold-allocation/performance claim. Representation/selector/formatter/tree reentry fences remain outside this repair.

Raw source/build/test/runtime artifacts stay ignored at `/dev/shm/rpf-hcc-bf36-refresh`; the Array WB actor/run is at `/dev/shm/rpf-array-wb-current-bf36`. Root owns an independent four-host/current2688 proof. The published guide's behavioral scope is unchanged; root adapts its links to the new `docs/consumer` structure.

Guard bases: copied Csc/product/actor/generated ledgers and `frozen-input-ledgers.sha256` contain absolute paths. `authored-source.sha256` is checked from `/dev/shm/rpf-hcc-bf36-refresh/candidate`. Referenced `baseline-producer-source.sha256` and `candidate-producer-source.sha256` are checked from their corresponding baseline/candidate clone. The borrowed Array generator-bf36 `files.sha256` is checked from its directory. All other referenced input ledgers contain absolute paths. Full raw logs/TRX remain ignored and pinned; no duplicate report tree is published.

Historical setup failures are preserved: existing-main clone checkout, an initial capture script permission invocation, a nonexistent assumed old PC output path, and two metadata-tool setup/syntax builds (final tool build003 passed0W/E). No product/test analyzer failures or assertion changes occurred in this refresh.
