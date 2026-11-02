# Client-side provider description validation — 2026-10-18

The managed `ClientSideProviderDescription` struct and `ClientSideProviderFactoryCallback` delegate pass the recorded build, public metadata, focused-test, coverage and typed-caller checks. Both belong physically to `UIAutomationClient`; the callback returns the genuine `System.Windows.Automation.Provider.IRawElementProviderSimple`, owned by `UIAutomationTypes`. The Client project references Types directly. See the [behavior guide](../../client-side-provider-description.md).

## Actual root results

| Gate | Actual result and retained evidence |
| --- | --- |
| Final Release build v3465 | **PASS**, net8.0/net9.0/net10.0/net11.0, exit 0, no warnings/errors. Receipt, stdout. The output directory retains the historical name `/tmp/provider-description-build-v3454`; this is the final four-target run. |
| Focused TUnit execution v3471 | **22 passed**, zero failed/skipped, net10.0 Linux x64. Receipt, stdout. |
| Whole struct coverage v3471 | **20/20 executable lines, 6/6 compiled branches (100% each)**, exceeding the 98% requirement. Whole-file measurement, raw Cobertura, scope, actor restoration. |
| Genuine 10.0.13 REF parity v3473 | **Exact public/protected raw metadata equality**, both types. Struct comparison, delegate comparison. |
| Genuine 10.0.13 runtime parity v3473 | **Exact public/protected raw metadata equality**, both types. Struct comparison, delegate comparison. |
| Callback executable-body proof v3473 | **PASS** for candidate, REF and runtime: delegate methods are runtime implemented with zero RVA. Candidate, REF, runtime. Each raw file also contains two unrelated delegates; only the named provider callback is claimed here. |
| Genuine-reference caller against RPF v3476 | **22/22 PASS**, eight callable MemberRefs resolved, two owners, one callback invocation. Report, observations, receipt. |
| Same caller against official Windows assemblies v3476 | **22/22 PASS** using actual official runtime DLLs on Linux CLR 10.0.13 with ReadyToRun disabled. Report, observations, receipt. Managed data/delegate execution only. |

The caller DLL has the same SHA-256 in both runs: `65df4ba3ee84109b9de484b66a423c6cb250d24007ae9486025ac5a079d56d36`. Each run retains input hashes, full identities/MVIDs, emitted callsite/signature records, runtime member bindings, raw observations and bounded-process receipts. Both report exactly three loaded closure assemblies, no Default WPF assemblies and zero native requests. The callback returns null; no provider method is exercised.

Coverage applies to the complete executable struct file, not selected ranges. The delegate has no instrumentable managed body, as separately proven above; its branch denominator is N/A. The 22 focused cases cover default/null/empty/whitespace values, independent class/image normalization, invariant casing under Turkish culture with restoration, unrestricted flags, callback identity and forwarding without eager invocation, and value copying. The independent typed caller exercises both constructors, all four getters and delegate construction/invocation across non-inlined probes.

Metadata extraction and comparisons retain separate candidate, REF and runtime JSON in the two named type directories. Their declared scope is all public/protected metadata with no attribute or nullability normalization. The struct comparisons each reject 250 leaf and 128 cardinality mutations; the delegate comparisons each reject 179 and 84. This does not assert exact private-field metadata parity. Private storage is visible in the retained implementation/source. Metadata run receipt, process exits, manifests and pre/post input hash records are retained unchanged.

The original net10.0 v3454 build **failed** PSH1005 before the genuine-struct analyzer suppression was corrected; its receipt and logs are retained as history. The subsequent v3465 build is the passing result. Caller and host build receipts (host) and the independent source review are retained separately from execution.

## Provenance and limits

Pinned WPF version: **10.0.13**, dotnet/wpf commit [`4726a1a94599e1c2aa090f5326e2ca930f016c7d`](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d). Full original implementation, reference source, and MIT license retain their headers. Canonical paths are `src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/ClientSideProviderDescription.cs` and `src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/ref/UIAutomationClient.cs`.

The `implementation/` directory snapshots measured product files and focused test source; `fixture/` retains genuine-caller/host source, projects, original preparation notes and licenses. Those original notes describe pre-execution responsibilities; the actual results above supersede pending-status language. The focused project snapshot preserves its original repository-relative project reference and must be used at its original path. Fixture projects preserve their original pinned toolchain paths. Raw receipts intentionally retain original absolute paths. External DLLs are identified by path, full identity and SHA-256 in retained manifests/reports, avoiding duplicate genuine binaries. Packet checksums identify retained bytes, not an execution seal.

The accepted [provider interface foundation](../uiautomation-provider-contracts-2026-10-18/README.md) and 33-owner SDK acceptance are separate results. This packet establishes managed contract behavior, not release/package-feed availability or a new SDK/package-consumer validation. Official Windows assemblies executed as managed data on Linux do not establish a Windows backend: no discovery, registration, native/COM activation, accessibility tree, event loop or Windows behavior is claimed.

The callback body guard also passes actual adversarial controls v3484: **two baselines accepted and five mutants rejected**, each rejection producing `accepted:false` JSON and exit 1. Mutants cover an extra runtime method, a renamed runtime method, IL with zero RVA, runtime unmanaged flags and P/Invoke flags. Actual verification links the per-case input and tool hashes; `evidence/delegate-controls-v3484/` retains source, build/producer/verifier receipts, per-case manifests, target lists, raw JSON and stderr. Synthetic control DLLs are omitted. The original source README's expected-result language predates these actual results.
