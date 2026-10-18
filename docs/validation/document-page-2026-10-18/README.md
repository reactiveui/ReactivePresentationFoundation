# DocumentPage validation — 18 October 2026

**Exact genuine-runtime metadata, whole-file coverage and integrated focused tests PASS. Genuine REF comparison FAIL on two retained attributes. Genuine behavior unobserved; archive packet review 3073 PASS; commit/push PENDING.** See the [guide](../../document-page.md) and [shared actual evidence record](../managed-api-cohort-2026-10-18/README.md).

`System.Windows.Documents.DocumentPage` belongs to PresentationCore. Product: `src/RPF.PresentationCore/Documents/DocumentPage.cs`. Twenty public/protected member rows exclude the type and count accessors separately: two constructors, four virtual getters, five nonvirtual protected helpers, virtual Dispose, PageDestroyed and static readonly Missing. No supporting public stubs are required.

## Exact metadata distinction

Fresh 3040 runtime comparison PASS exact raw equality, rejecting 529 leaf/261 cardinality mutations. Genuine REF comparison FAIL (exit 1), rejecting 521 leaf/249 cardinality mutations. The only REF differences are CompilerGeneratedAttribute on add_PageDestroyed/remove_PageDestroyed: two physical attributes shown in method/event-accessor views, four JSON differences. Runtime and candidate contain them; genuine REF omits them. Signatures agree; exact REF equality does not. Preserve the canonical field-like event/runtime attributes without normalization or rewritten accessors.

Historical compiler-emitted RPF reference comparison also failed these two attributes, disproving the earlier hypothesis that reference/reference would match. That old artifact is lost. No fresh compiler-reference-kind comparison or artifact is asserted.

## Portable tests and limits

All14 candidate cases passed pre-integration 3048 and integrated 3063 using actual DrawingVisual, RenderOpen/DrawRectangle content and VisualTreeHelper, without replacement Visual implementations or hooks. Cases cover null/real visuals, explicit/Empty geometry and independent fallbacks, zero/non-finite values, changing content, virtual dispatch, protected helpers, event sender/arguments/order/removal, repeated direct/interface disposal, exceptions/repopulation and Missing identity/no-op disposal.

Whole-file 3038 coverage includes Missing:35/35 executable lines and 10/10 branches,100% each, null ranges/no exclusions. Generated event accessors have no reported source points; subscription/removal/multiplicity behavior is tested. Coverage is reported executable source, not exhaustive behavior. Fresh 3037 binds actor/source, review 3051 checks recovered/pre-integration evidence; integrated 3060 passes strict zero-warning/error build and 3063 passes14 cases.

Genuine3043/candidate 3050 explicitly skips DocumentPage: visual/native initialization is outside the pure-value execution boundary. **No genuine DocumentPage behavioral execution is established.** Portable candidate tests/source/metadata establish no Windows execution, native/font/rendering parity, printing, pagination or full WPF equivalence. Bounds depend on existing VisualTreeHelper.

## Original authority

Authority: dotnet/wpf 10.0.13 commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Retained [source](authority/DocumentPage.cs), [complete MIT license](authority/LICENSE.TXT) and full raw [reference](authority/reference.json), [runtime](authority/runtime.json), [candidate](authority/candidate.json) metadata replace lost older excerpts explicitly.

| File | SHA-256 |
| --- | --- |
| Original source | f34be641003d952980df3e230987e3359ea0a1dbcad06a758d20c4cf5961242e |
| REF JSON | 56cfdcc8b813fa171ea6c6db40fe33c11bd9f9713ee36b226d35cea49ce3366e |
| Runtime JSON | b5da2193673d346d6728f86e68fd4dfa473d668390cebe29abf6dcedcd342e5b |
| Candidate JSON | 17f66ed3ec68de386b3b15aaf85263aa34c332fd5e598b3574c7b84747b73415 |
| Recovered actor product | d6260c4b657131c9c3139d13e04cb47bd8bd97bac4b6681b1a3a43472d27de8e |

Shared archive pin/seal and independent extraction review 3073 PASS; Publication is recorded in Git history. The shared dossier records exact planned archive path and distinguishes historical/recovered/integrated receipts.
