# TextCharacters validation — 22 October 2026

TextCharacters adds the canonical array, whole-string, string-segment and borrowed
pointer constructors. It retains buffers/properties, preserves buffer-first
validation and exposes sealed getter overrides on an inheritable public class.
No buffer-fit or hinting-size validation is added. NaN and positive infinity pass
the rendering-size comparison. See [behavior and source](../../text-characters.md).

All 94 selected Linux net10.0 presentation cases pass: twelve new cases plus the
82-case text-contract/drawing baseline. New cases cover no-copy backing storage,
offsets, retained getter identity, constructor ordering/parameter names, size
edge values, inheritance/sealing and native pointer validation within the borrowed
stack lifetime. Reflection observes internal buffer ownership without exposing
additional public members. Product and test builds have zero warnings/errors.
The narrow SST1456 suppression preserves immutable storage of the canonical
nonreadonly CharacterBufferReference type; no readonly modifier is added to that
public struct.
Raw logs/counts and successful build receipts accompany this file.

The [declaration comparison](declared-surface.json) has zero missing/extra rows
for TextCharacters and the two prerequisite text-run contracts. The same ordinary
caller compiles against both RPF and WPF 10.0.13 references. The adjacent auditor
compares declared accessible symbols, hierarchy/flags, parameter names/defaults
and explicit interfaces. Most attributes and recursive annotations remain outside
that check; frozen inventory counts and type certifications are unchanged.

The [binary runtime receipt](unchanged-binary-caller.json) constructs TextCharacters
through a library compiled against the genuine WPF references, then runs that
DLL unchanged against RPF on Linux. It verifies data/property callbacks and the
matching PresentationCore version/public-key identity. The emitted DLL hash is
recorded. Reproduce using SourceAudit and BinaryCallerHost as described in the
[previous receipt](../text-run-contracts-2026-10-22/README.md), selecting all three
types and the adjacent updated sources. The binary proof assigns pixel scale
explicitly, so it is independent of the remaining desktop-DPI initialization gap.

These runs provide data contracts; TextFormatter layout, shaping, glyph/font
foundations and native text raster equivalence remain separate work. The current
pixel-scale default is a 96-DPI fallback, not a verified desktop-DPI query. This
Linux gate does not certify all prebuilt WPF libraries or Windows/macOS behavior.
