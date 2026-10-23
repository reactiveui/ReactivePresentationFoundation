# Template owner resolution receipts

Linux x64: all 828 selected cases pass across 88 distinct groups, including 12
new owner-resolution cases, with zero failures or skips. `tests.json` and adjacent
logs record the final executions. PresentationFramework and the test project pass
strict net10.0 builds with zero warnings and errors and all configured analyzers.

The [scope](../../../validation/TemplateOwnerResolutionParityV58/README.md)
documents owner-aware node parsing, name-map boundaries, converter ordering and
remaining gaps. `pinned-source.md` records canonical source evidence.

These scoped Linux results do not certify complete WPF API/runtime parity,
arbitrary SDK-only migration, Windows/macOS execution, BAML or prebuilt binaries.
Typed Trigger conditions and named-source execution remain unfinished.
