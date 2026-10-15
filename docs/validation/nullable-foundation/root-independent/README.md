# Independent review of the composed root runtime

This review checks the eleven nullable declaration corrections after integration over commit `b4a7c07f4d38c0ba2547a74a67a43179566e292f`. That baseline already includes NameScope, shared binding transfer, resource hooks, the canonical merged-dictionary getter, dispatcher lifetime protection, and the AngleSharp 1.8.5 dependency update. The isolated worker's earlier **460-type** comparison is historical evidence. This fresh root comparison covers **464 accessible candidate type records** across all six managed product families.

The baseline DLLs are the actual `artifacts/name-scopes-dependency-root/products` closure, including PresentationFramework `30bf1fd28c276a52ac6a3e3180cd54f7134c8e5c9b86d8c2926b25372ba102f3`. The corrected closure is `artifacts/nullable-foundation-root/products`:

| Assembly | Corrected SHA-256 |
| --- | --- |
| PresentationFramework | `684aa2b1434bbed402e86ec7f56d970e0f419aeac8df8429a9a431d7ebb2b58d` |
| PresentationCore | `6ff3730a16a216df44f8c46f0843913901752c43c0c7ba99e795331196bb1e5a` |
| RPF.WindowsBase | `24d5e0ae8989c5b9e3529eb8fc7eec7d12d49dcedb7c119f118cffdaeee7a105` |
| System.Xaml | `c300e8ecbb1773de36b09d2e6ff1cd9659f153af91ff8a2b88dba0f0fb6af8a9` |
| WindowsBase facade | `3063e414393c4e827dae87b89e06125999344bf96cc1a69c461540ca358a3125` |
| RPF.Core, unchanged | `438dc104a83607bf616e1b14647711f5348d7c66775979fe35c4090ba68c445a` |

## Independent checks

- The selected public-reference metadata inspection matches all **17 nullable declaration rows**, with **zero differing positions**. Inherited slots are allowed; this is not a claim about declaration placement or every nullable API. Microsoft reference assemblies are inspected through metadata only, without reading or executing implementation bodies.
- The own-source Roslyn check compares **268 method/accessor body and initializer token entries** in the eleven edited files against files extracted directly from the baseline Git commit. All match, ignoring trivia and directives. This proves the bounded source-body comparison, not byte-identical generated IL.
- Fresh accessible CLR declaration scans of the baseline and corrected six-family closures produce **464 type records each** and byte-identical projections: SHA-256 `f5e5ee28158e582274303e200ba4abba41d1a74be75438237dc981547f2c9ffd`. These include public/protected members and candidate extensions. This scanner excludes nullable/custom attributes; the selected nullable check above addresses the changed contracts separately. The four pinned core WPF reference inputs and all six candidate DLL identities are recorded in the input manifests.
- Static TypeRef assembly-owner sets remain identical. The complete TypeRef lists have one expected difference: the corrected System.Xaml no longer references `System.Runtime.CompilerServices.NullableAttribute`. The raw difference and comparison exit **1** are retained deliberately. This is not an assertion that all TypeRef rows are byte-identical or a separate exhaustive AssemblyRef-table audit. No Rust source changes are part of the eleven-file correction.

## Unchanged caller execution

The original genuine WPF-reference NameScope fixture `d1bd90b0721fb80c6f703954ec7574b17529215d6c7ed40bdfb2f16347fd579a` returns **31** for both `Dictionary` and `Attached`. The original genuine binding fixture `40712e57a07403a23b89047fbd1d9c30449c80fd0a5ae8fe73dd36fe3903f4ed` returns **31** for `LatestSource`. All three fresh processes exit **0**, and each caller's before/after bytes match.

These probes use a private candidate load context. Their receipts record loaded DLL paths and hashes and explicitly confirm that the actual `FrameworkElement` inheritance chain resolves `DependencyObject` to the corrected private RPF.WindowsBase implementation. This avoids certifying a result obtained through a host WindowsBase assembly. AngleSharp 1.8.5 is present and guarded in the runtime; these three callers do not exercise HTML parsing.

After execution, the **18** DLL/PDB/XML products, **516** frozen producer source inputs and **56** complete private-runtime files pass their hash checks. The observer binary identities are recorded separately. The root orchestrator owns the full regression suites, fresh strict nullable-caller builds and rendering checks; those results are not duplicated or counted here.

## Evidence and limits

The JSON results, numeric exits, exact input manifests, projection hashes/counts, before/after guards and expected TypeRef difference are retained here. Original absolute execution paths remain forensic identities; runtime binaries, full multi-megabyte declaration dumps and test-runtime copies remain in ignored `artifacts/foundation-independent-review/root-nullable`. Full declaration dumps can be regenerated with the existing [supporting metadata scanner](../../../wpf-supporting-api-inventory/tool/SupportingAudit.cs) and these input manifests when the matching binaries are available. The [nullable fixtures and inspection tool](../../../../validation/NullableFoundationContracts/README.md) document the bounded source checks.

This is local Linux managed validation of the composed nullable correction. It does not certify complete WPF API/behavior coverage, native WPF performance, or Windows/macOS execution. It uses no GitHub Actions credits.

`files.sha256` hashes every published payload in this directory except itself. Historical guards refer to their original input locations; the separate payload manifest verifies these curated copies.
