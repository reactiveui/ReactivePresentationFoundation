# Priority binding validation

Validated the integrated C# implementation on Linux x64, targeting `net10.0`, after merging upstream through `a28c9a6744099ab76d32dd8c808994249b6eddc4`.

- Presentation regression cohort: 1,479 passed, zero failed/skipped.
- SDK/compiler cohort: 250 passed, zero failed/skipped, including actual generated consumers and upstream compiled-binding integration.
- Core, PresentationCore, PresentationFramework, compiler and both test projects: zero warnings/errors with repository analyzers enabled.

`tests.json` records the final nonoverlapping cohort totals and copied logs. Build logs use installed SDK 11 RC to target .NET 10. Restored the newly integrated namespace fixture and compiler dependencies before these checks. Earlier exploratory failures are not counted as passing evidence: tests were corrected to configure sealed policies before attachment and to supply a valid MultiBinding child/format.

Reference declarations come from Windows Desktop 10.0.13; behavior was checked against WPF source commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Candidate metadata retains existing RPF base-expression extensions such as IDisposable; the declared canonical public Priority members and their reference nullability metadata are covered by tests. These receipts do not establish complete inherited API equivalence, nonvisual Priority support, Windows/macOS execution, or full Native AOT compatibility.
