# Text collapsing properties validation — 22 October 2026

This section adds the canonical TextCollapsingProperties abstract base and the
open TextTrailingCharacterEllipsis/TextTrailingWordEllipsis implementations,
with sealed getters, retained width and a retained single-character U+2026
TextCharacters symbol. No width normalization or formatter behavior is invented.
The existing TextCollapsingStyle enum is reused without modification.

All 114 selected Linux net10.0 presentation cases pass with zero failures/skips,
including eight new collapsing-property cases and the previous 106-case gate.
Product and test builds have zero warnings/errors. The sole new suppression is
SST2323: WPF requires an abstract class rather than the suggested interface.
Raw build and per-class logs and the count summary accompany this receipt.

The declaration report has zero missing or extra rows across twelve types:
eleven types added in these text-run sections and the existing style enum.
It checks declared accessible signatures, inheritance, type/slot flags and
parameter names/defaults. Most custom attributes, recursive annotations and
complete-type certification remain outside this comparison.

The unchanged binary caller was compiled against genuine WPF 10.0.13 reference
assemblies and executes both ellipsis constructors against RPF on this Linux
machine. Its checks cover width, styles, symbol length, retained symbol and
shared formatting properties, and exact PresentationCore version/public-key
identity. The emitted DLL hash is recorded. Adjacent C# audit/host sources follow
the reproduction arguments in the earlier
[text-run receipt](../text-run-contracts-2026-10-22/README.md); types.txt records
this section's cohort.

These are functional property carriers, not an ellipsis fitting engine.
TextFormatter/TextLine layout, glyph/font foundations, native desktop text-DPI
initialization and full platform behavior remain outstanding. This gate does
not certify arbitrary prebuilt WPF libraries or 100% WPF parity.
