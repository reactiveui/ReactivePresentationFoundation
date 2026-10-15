# Independent Binding review — final addendum

**Scoped approval: no remaining correctness or supported-core metadata blocker identified in the frozen e9-controlled Binding slice.** Current-root composition, coherent rebuild and root admission gates remain required before publication. This reviewer performed no builds, runtime reruns, product edits or Browser/Servo work. Style review artifacts remain unchanged.

## Final identity and source correspondence

Final PresentationFramework SHA-256: `b5c633e8033af9aa7da66c1459a6b3156fa6779211bd5842bae6a60a32d67a2b`; RPF.WindowsBase: `5581cb267a4e971d7a71f77bab9ce12fb9494b199097bdab05e0a9a1564a26d8`; System.Xaml: `74114331bcd58f60f37c9f5de9a50d599b679d597998cd258c59fa63c7da493f`. The immutable changed-sources.tar SHA is `2bd9c6ee3afb8b7ef05b6d78a306968b108bbf6abee816c76a8d8f8b403e229e`. All 55 archived source/test/validation files were independently compared byte-for-byte by hash with the reviewed current source and still matched at final review. Documentation was finalized separately and has its final hash recorded.

The worker's 1,090 materialized input guard manifests are byte-identical before and after final validation. The final test/runtime closures and audits identify the same b5c633 product. `immutable-source-archive-comparison.json`, `reviewed-final-source-product-hashes.json` and `final-reviewed-evidence-hashes.json` preserve correspondence and 48 receipt hashes. Earlier draft snapshots/initial adapter metadata and failures remain distinct; the draft source was never mislabeled as that earlier built DLL.

Compared with the prior source-only review, final source adds the immediate Refresh retirement check, prevents disposed source-writing expressions from retaining ordinary target assignments, preserves DoNothing after TargetNullValue substitution, and replaces the always-allocated refresh snapshot with the bounded local reference buffer. Its corresponding real tests and documentation were reviewed.

## Exact supported public core

Independently executed the already-built metadata-only audit against actual pinned Microsoft.WindowsDesktop.App.Ref 10.0.13 DLLs and the three final candidate assemblies. `reviewed-core-metadata-comparison.json` reports allSupportedCoreContractsMatch=true. It checks supported candidate public/protected call signatures, names, flags, parameter names, type kind/base and the exact public static readonly DoNothing field. FrameworkElement SetBinding overloads and GetBindingExpression(dp) match ordinary WPF source resolution; no legacy typed DP overload bridge diverts that resolution. MarkupExtension's protected constructor/abstract ProvideValue, BindingBase's sealed override, inaccessible base/expression public constructors, concrete expression overrides and interface callback signatures match the selected reference contract.

This is not complete metadata/API parity: broader missing Binding/group/validation/provider APIs and attributes remain gaps; IDisposable/Refresh are RPF extensions; BindingExpression inherits IWeakEventListener rather than redundantly declaring the same InterfaceImpl row. Nullable/custom metadata and existing FrameworkElement extension interfaces differ. The actual hierarchy, base definition options, target identities and listener/lifetime dispatch are used by the real engine; no fake public facade or no-op sealing/lifetime substitute was found. No Microsoft implementation method bodies were read.

## Ownership, retirement and markup findings closed

The originally reproduced cleanup leak is fixed: retirement precedes application removal callbacks, targetSubscription is captured and nulled, source/target/focus releases are all attempted, and the first error identity is preserved. Deferred INPC registration removal handles producers that store before or after reentry and preserves add error over deferred remove error. The DP subscription channel is not acquired after retirement.

Getter and converter continuations no longer reacquire subscriptions or publish obsolete values after retirement. Refresh now stops before stale OneWayToSource UpdateSource dispatch; direct public updates still reject detached expressions. A disposed source-writing expression no longer intercepts an ordinary literal assignment. The registered DoNothing null replacement remains a transfer directive when StringFormat is present.

Per-property null reservations precede producer retirement/construction. Same-property later clear/literal/replacement callbacks win; other-key operations do not cancel attachment. Failed constructor cleanup removes only its pending null slot. Failed initial Refresh removes only its exact candidate entry, retires it while preserving the original exception, and does not remove a legitimate newer replacement. Lost constructed candidates are retired; pre-construction supersession rejects before acquiring a new producer. These are explicit bounded current-owner guarantees, not assertions about undocumented Microsoft callback winner timing.

Generic ProvideValue → DependencyObject.SetValue round trips now recognize only the exact matching target/property/current/non-detached expression. Foreign, wrong-property and retired expressions reject without becoming object literals or removing the legitimate owner. Usable services eagerly attach the real expression; its precise eager side-effect timing is not claimed as Microsoft parity. Deferred/unsupported context and non-FrameworkElement limits remain documented.

## Inline reference snapshot boundary

RefreshBindings completes capture before application callbacks, filters null unpublished slots, and refreshes only the initialized prefix. Maps of at most eight entries use a GC-tracked local InlineArray of expression references; larger maps use a managed array sized to the map. Capacity is bounded by the initial map count; null filtering cannot overflow it. No persistent per-element buffer, unsafe reference storage, pool or speculative cache was introduced. Later callbacks may mutate the map while retired captured expressions reject continuation; a newly attached expression receives its own normal attachment refresh.

The boundary regression uses actual template-owner refresh callbacks with eight and nine initial bindings, clears the captured last binding and adds a new binding, then checks the surviving/current values and identities and detachment. Both branches pass; source inspection found no boundary or GC-lifetime error.

## Independently read final gates

Strict final product/test/portable host and source SDK portable/Windows-reference builds report zero warnings/errors. Full presentation receipt is **1,102 passed, zero failed/skipped**. The two old template-cleanup fixtures now commit a real intermediate opacity and obtain their secondary cleanup error from actual default-restoration notification, preserving original failure identity, owner/current-tree and retry assertions.

The identical final test assembly ran against the API-shaped intermediate with old behavior and the final adapter: **22/28 focused cases fail on the intermediate, 28/28 pass on final**, across cleanup, converter/getter retirement, registration, admission, generic markup rejection and 8/9 snapshots. Guarded runtime manifests record only PresentationFramework.dll changing (cb000… → b5c633…). This intermediate is not mislabeled as the original e9 product. The earlier negative receipts remain preserved.

Seven Microsoft-reference binding probes plus the actual portable SDK probe each return marker31, including typed and object generic markup round trips. The unchanged genuine Name fixture passes the previously missing base SetBinding signature; the unchanged DoNothing fixture records the original MissingField failure and a final pass. Fixture hashes are retained; source compilation and portable loader execution are not native Windows execution. Final test/host closure audits cover 101/14 managed assemblies, report the exact sentinel field and zero obsolete getter/removed typed-overload references.

## Bounded resource observations and limits

Five alternating pairs use one identical BCL-only observer with 5,000 warmups and 100,000 operations per case. Default Binding allocation104 →128 B/op; bind/clear1488 →approximately1528.026 B/op; local DataContext replacement128 →136 B/op. Source notifications, explicit UpdateTarget and retained/template-context refresh each measure0 allocated bytes/op. Transfers and zero remaining producer subscribers are checked. This admits small definition/registration ownership costs while avoiding a per-refresh small-array allocation.

Timing samples vary widely under other active workers. Observed baseline/final medians (ns) include source notification1223/1560 (**+27.6%**), retained context refresh875/936 (+6.9%) and DataContext replacement4652/5201 (+11.8%); creation/bind-clear/explicit-update medians are lower in this sample. These mixed noisy observations are retained, not a speed improvement or stable performance-regression conclusion. Further performance work should repeat current-root measurements under quieter conditions.

Remaining explicit gaps include malformed StringFormat and invalid converter/validation-result fallback recovery, missing/throwing CLR path recovery, definition mutation after use, unsupported binding families and arbitrary target engines, generic new-option XAML parsing, the separate DataContext effective getter/foundation work, and broader event ABI work. The next DataContextChanged signature plan is a separate read-only artifact at /dev/shm/rpf-datacontext-event-plan/plan.md; it is not part of this approval.
