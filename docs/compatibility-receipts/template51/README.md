# Known template routing and Tag receipts

On Linux x64, 816 cases passed across 87 distinct selected groups, with zero
failures or skips. `tests.json` and adjacent logs record the final executions.
PresentationFramework and the test project both pass strict net10.0 builds with
zero warnings and zero errors. Final builds use all configured analyzers.

The [scope](../../../validation/TemplateKnownContentParityV51/README.md) describes
exact CLR known-content routing, deferred markup behavior, Tag metadata and
remaining limitations. Source excerpts identify the pinned upstream table.
`reference-frameworkelement.txt` records genuine Windows Desktop 10.0.13
reference metadata, including Tag; it is not a complete production API comparison.

These are scoped local runtime results, not full WPF parity, arbitrary SDK-only
migration, native Windows/macOS execution, BAML or prebuilt binary certification.
