# Text control-run validation — 22 October 2026

TextEndOfLine, TextEndOfParagraph, TextEndOfSegment and TextHidden now provide
their canonical data contracts. Positive lengths are required. Line/paragraph
endings retain optional properties and validate a supplied Typeface after length;
segment/hidden runs have absent properties. Buffers are empty. Paragraph endings
inherit the sealed line-ending getters without introducing additional slots.
See [behavior and pinned sources](../../text-control-runs.md).

All 102 selected Linux net10.0 presentation cases pass with no failures/skips:
eight new control-run cases plus the 94-case baseline. Coverage includes every
constructor's nonpositive-length rejection, retained/null properties, empty
buffers, hierarchy and declared placement, sealed overrides and exception ordering.
Product and test builds have zero warnings/errors. Per-class raw logs and counts
accompany this receipt. No analyzer suppressions were added for these four types.

The [declaration comparison](declared-surface.json) has zero missing/extra rows
across the seven-type text-run cohort. It checks declared accessible signatures,
type/slot flags and ancestry, parameter names/defaults and explicit interfaces.
Most attributes and recursive annotations remain outside that gate. Inventory
counts and complete-type certification totals are unchanged.

The [unchanged binary proof](unchanged-binary-caller.json) executes all six public
control-run constructor forms through a library compiled against Microsoft's WPF
10.0.13 references. On Linux/RPF it verifies lengths, empty buffers, expected null
properties, retained identity across line/paragraph runs and the exact expected
PresentationCore assembly identity. The emitted DLL SHA-256 is recorded. Reproduce
with the adjacent auditor/host sources using the argument conventions in the
[text-contract receipt](../text-run-contracts-2026-10-22/README.md).

These are run data carriers. Formatting/layout, modifier-scope processing, shaping
and text rasterization require their own engine work. Desktop-DPI initialization
remains a separate gap in TextRunProperties; no native-scale equivalence or general
WPF-library compatibility is claimed by this scoped Linux gate.
