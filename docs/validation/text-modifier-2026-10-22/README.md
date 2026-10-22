# TextModifier validation — 22 October 2026

TextModifier now has the canonical TextRun ancestry, protected construction,
sealed empty-buffer getter, abstract ModifyProperties callback and abstract
directional-embedding/flow-direction getters. Length and Properties remain
inherited abstract slots. No direction defaults or base argument validation are
invented. See [contract and source](../../text-modifier-contracts.md).

All 106 selected Linux net10.0 presentation tests pass with no failures/skips.
Four new cases exercise user-defined modifiers, inherited run data, direct null
forwarding, nested property-result composition and abstract/sealed metadata.
The 102-case prior baseline also passes. The full product/test build has zero
warnings/errors, with no new analyzer suppressions for TextModifier. Counts and
per-class raw logs accompany this receipt.

The [declaration report](declared-surface.json) has zero missing or extra rows
across all eight types added in these text-run sections. It compares declared
accessible signatures, type/slot flags, ancestry, parameter names/defaults and
explicit interfaces. Most attributes and recursive annotations remain outside
the comparison; frozen inventory counts and complete-type certifications remain
unchanged.

The [unchanged-library receipt](unchanged-binary-caller.json) loads an application
modifier compiled against genuine WPF 10.0.13 references. A caller compiled in
that library invokes the abstract ModifyProperties slot and returns the same
properties object on Linux/RPF. The host also checks empty-buffer behavior,
direction getters, inherited data callbacks and the exact PresentationCore
version/public-key identity. The emitted DLL hash is recorded. Reproduce using
the adjacent sources and the argument conventions in the
[text-run contract receipt](../text-run-contracts-2026-10-22/README.md).

These are application-extensible data contracts. An engine that automatically
consumes modifier scopes, full TextFormatter behavior, glyph/font foundations,
desktop text-DPI initialization and native text raster equivalence remain work.
See [desktop-DPI prerequisites](../../text-source-dpi-prerequisites.md) for the
verified source dependency and existing Rust backend seams. This Linux gate does
not certify arbitrary WPF libraries, native Windows/macOS output or 100% parity.
