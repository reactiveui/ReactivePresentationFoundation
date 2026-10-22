# Text bounds validation — 22 October 2026

TextBounds and TextRunBounds now provide canonical sealed, internally constructed
result carriers with read-only, nullable-oblivious getters. Lists and runs are
retained directly; no validation, wrapping or index normalization is invented.
Source-span subtraction retains unchecked integer wraparound. Private readonly
storage prevents unintended replacement. The two SST2241 suppressions preserve
internal construction rather than exposing primary constructors publicly.

All 121 selected Linux net10.0 presentation cases pass without failures/skips,
including five new cases covering reference/list ownership, reversed/overflowing
indices, null/unknown values and constructor/getter metadata. The complete
product/test build has zero warnings/errors; raw logs and summary are adjacent.
The sixteen-type text cohort has zero missing/extra declaration rows. This covers
declared accessible signatures, flags, ancestry and parameter names/defaults;
most custom attributes, recursive annotations and full-type certification remain
outside scope.

An unchanged library compiled against genuine WPF 10.0.13 references consumes
both result types through public getters. The RPF host uses reflection solely to
exercise their internal construction, rather than creating a public factory.
The runtime receipt verifies source index, length, rectangle, direction, retained
list element and run, and exact PresentationCore/WindowsBase identities. The host
uses explicit RPF dependency loading in an isolated context to avoid .NET's
framework WindowsBase shim. It does not certify ordinary default-host deployment
or arbitrary prebuilt libraries. The emitted DLL hash is recorded.

Adjacent audit/host C# sources follow reproduction arguments in the
[text-run receipt](../text-run-contracts-2026-10-22/README.md); types.txt records
the selected cohort. Build harnesses outside repository imports.

TextFormatter/TextLine result production, font/glyph foundations, desktop text-DPI
and native Windows/macOS equivalence remain outstanding. See the
[contract documentation](../../text-bounds-contracts.md); this section does not
claim complete text formatting or 100% WPF parity.
