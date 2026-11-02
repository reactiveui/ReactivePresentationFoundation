# Ready delegate contracts: measured evidence

The two new declarations are `System.Windows.Interop.ThreadMessageEventHandler` in WindowsBase and `System.Windows.Controls.InitializingNewItemEventHandler` in PresentationFramework. Their existing `MSG` and `InitializingNewItemEventArgs` payload types are dependencies, not new implementations. The [guide](../../ready-delegate-contracts.md) describes direct managed callback use.

Root execution has established the following results. Root confirmed PASS acceptance for these two delegate declarations after the recorded gates; documentation review and commit follow separately.

| Gate | Actual result | Retained raw record |
| --- | --- | --- |
| Actual product builds | PASS on net8.0, net9.0, net10.0 and net11.0; all exits 0 | Build/run receipts and logs |
| Full delegate metadata | PASS: six full extracts and four raw-exact comparisons against genuine 10.0.13 REF/runtime; both types | Metadata and process exits |
| Generated body proof | PASS for candidate, genuine REF and genuine runtime: two types and eight methods per actor | Candidate, REF, runtime |
| Fixture builds | Caller, host, preparer and negative fixture build exits 0 | Build records |
| Typed caller replay | PASS on .NET 10.0.13, ReadyToRun disabled: 34 entered callbacks, 34 selected typed callsites, 20 distinct selected MemberRefs | Report, caller inspection, raw process receipt |
| Genuine runtime data-only replay | PASS: unchanged caller; 34 callbacks, 34 selected callsites, 20 MemberRefs on Linux CLR 10.0.13 | Official report, raw receipt |
| Physical binding | Four selected types, two selected physical owners, zero support DLLs, zero Default WPF assemblies | Bindings, observations, global loads |
| New product coverage | N/A: zero authored executable methods, zero line and branch denominators | Three actor-specific body proofs above |
| Negative controls | PASS: eight intended rejection gates, each exit 2 | Results and raw receipts |
| Managed global-load controls | PASS: five intended audit rejections; one earlier WindowsBase setup failure retained separately | Raw controls and injected source |
| Root scoped acceptance | PASS for the two declarations | Root confirmed the measured gates; final documentation review and commit are separate |

Each delegate has exactly `.ctor`, `Invoke`, `BeginInvoke` and `EndInvoke`, all Runtime+Managed, RVA 0, without IL bodies or PInvoke. The four comparisons include attributes, nullable metadata, names, ref forms, flags and signatures without normalization. The obsolete CA1045 suppression was removed before the successful net10.0 build; its conditional source attribute was not emitted. `builds/ready-delegate-product-net10-v3507` retains the earlier analyzer failure. `v3508` retains a generator launch failure caused by the dotnet PATH (exit 127 inside the failed build). Neither failed attempt is counted as passing.

The caller was compiled against genuine REF owners and retained unchanged for this candidate replay. Its six scenario methods cover 16 ref-message cases and 12 sender/argument/item identity cases, plus invocation order and exception identity/short circuit for each delegate. These are actual measured callback counts; the six historical focused-test wrappers were not separately run and are not six passing tests. All 34 selected emitted typed callsites, including lowered lambdas, passed caller admission. The 20 selected callable MemberRefs cover fourteen MSG accessors, the existing event-args constructor/getter, and both delegate constructor/Invoke pairs.

The host captures SHA-pinned immutable byte snapshots before metadata inspection or stream loading, checks exact isolated directories and input paths, validates owner identity/MVID/full keys, resolves every selected member and records before/after global assembly inventories. Manifest/source/host/caller/candidate pins are retained in root-inputs.json. The runtime and running host are trusted bootstrap inputs; the report does not reconstruct their pre-process execution bytes. The assembly-load audit is an observation gate, not an execution sandbox. The retained fixture source is the v3505 hardening proposal used by the passing builds/replay; its original readiness notes and negative plans are historical preparation text, superseded only by actual records here.

The report's `guardedAlcNativeRequestsObserved=0` counts only requests reaching the guarded ALC override. It does not measure direct P/Invoke, `NativeLibrary.Load`, another ALC, or process/runtime native activity. Full metadata and body proofs are independent of replay; the report correctly marks those independent gates unevaluated within the host itself. Both actual candidate owners and official genuine 10.0.13 runtime owners passed the retained typed managed caller on Linux CLR 10.0.13; this is a data-only runtime comparison, not Windows WPF backend execution.

The new declarations contain no authored executable bodies. This bounded coverage decision does not certify the full existing MSG or event-args implementation, the host, dependencies, or the entire product. The four TFM builds establish compilation; candidate behavioral and full metadata evidence here is for the recorded net10.0 candidate, with a separate genuine-runtime data-only replay.

This evidence establishes managed typed delegate invocation in the recorded Linux environment. It does not establish ComponentDispatcher integration, message pumping, native Windows messages, DataGrid item creation/event production, Windows execution or asynchronous delegate execution. Generated BeginInvoke/EndInvoke signatures were compared, not exercised. See provenance and licenses.

## Actual rejection controls

Eight root-run controls exited 2 for their intended gates: wrong supplied manifest SHA, altered candidate SHA, wrong MVID, wrong full identity, extra candidate file, extra candidate directory, an emitted caller `get_BadItem` MemberRef replacing `get_NewItem`, and a valid unused support assembly. The first seven rejected the corresponding input/admission condition; unused support rejected the mismatch in the actually demanded support closure. Their mutated manifests, supplied hashes, raw stderr/stdout and process receipts are retained under negatives. These are eight observed rejections, not eight passing product callback tests. Five managed load-audit rejection controls passed separately as recorded below. Replace/restore race, symlink, NoInlining and direct-native probes remain source plans only. With zero real support dependencies, a missing-support rejection cannot be demonstrated by this base replay.

## Genuine runtime data-only replay

The official-owner report records a second successful exit-0 run on Linux CLR 10.0.13, with ReadyToRun disabled, using real genuine WindowsBase and PresentationFramework runtime owners. It entered 34 callbacks through 34 selected typed callsites and 20 distinct selected MemberRefs, with four selected types/two physical owners, zero support assemblies and zero Default WPF assemblies. The caller ledger, actual member bindings, observations, global inventory, manifest and raw process receipt retain the separate actor evidence. Its caller SHA-256 and MVID exactly match the candidate replay (`8d10e94ff7fa9581c2709a068597fd6fc8d5a8292673271d0366dcf9bb399d77`, `33389922-06fc-4729-96ca-35d785f36dd5`).

This measures only managed delegate and existing payload data behavior in the recorded Linux process. It does not establish Windows execution, native message/filter/pump behavior, DataGrid production or asynchronous delegate execution.

## Actual managed load-audit controls

The global-controls packet retains the separately built, source-injected caller, its build receipt, manifest pins, procedure, actual caller inspection and per-attempt raw process/failure evidence. This adversarial caller differs from the unchanged positive candidate/official caller. It retains the original selected exercise and inserts each extra load attempt at the start of Run, before callback execution.

Five intended global-audit gates passed with exit 2 and an actual `Global assembly load audit rejected` reason: an unknown Default-context assembly, `Assembly.LoadFile`, another custom ALC requested for unloading, an unknown/non-snapshot stream load directly into the guarded ALC, and PresentationFramework loaded outside the guarded ALC in the v3535 Default-context retry. The first four are v3532 attempts; the successful WPF audit control is no-default-pf-v3535. Its failure evidence names PresentationFramework outside the guarded ALC/exact Default inventory.

The initial v3532 no-default-wpf attempt used WindowsBase and failed early with a CLR FileLoad identity mismatch before the desired guard demonstration. That setup failure is retained and is **not** counted among the five passing audit controls. The original results.tsv records exits only; exit 2 alone does not distinguish an intended guard from failed setup. No native or replace/restore race control was executed or claimed. The audit observes loads and rejects the run; it is not a sandbox preventing arbitrary code from running before rejection.
