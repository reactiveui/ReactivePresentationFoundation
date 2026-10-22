# TextEmbeddedObject validation — 22 October 2026

The canonical abstract extension contract now derives from TextRun with protected
construction, three abstract getters and three abstract measurement/bounds/draw
callbacks. No defaults, validation or formatter behavior are invented. No new
analyzer suppression is needed.

All 116 selected Linux net10.0 presentation cases pass with no failures/skips.
Two new cases check abstract construction/slots and a real application subclass
measuring, computing bounds and recording a rectangle through DrawingContext;
the previous 114-case gate also passes. The full product/test build has zero
warnings/errors. Per-class raw logs and the count summary accompany this receipt.

The declaration comparison has zero missing/extra rows across fourteen types:
twelve types added in the text-run sections plus the existing TextCollapsingStyle
and TextEmbeddedObjectMetrics types. This comparison covers declared accessible
signatures, hierarchy, flags, parameter names/defaults and explicit interfaces.
Most custom attributes, recursive nullability and full-type certification remain
outside its scope.

The unchanged WPF-reference binary creates an application-defined embedded object,
invokes measurement and drawing through canonical base slots, and records a real
rectangle in RPF DrawingVisual. The separate host verifies retained bounds,
metrics, break flags, and exact PresentationCore/WindowsBase identities. It uses
an isolated AssemblyLoadContext that prioritizes built RPF dependencies over
.NET's framework WindowsBase shim. A BCL-only host using its default loader
selected that shim and failed binding; this receipt therefore proves execution
with explicit RPF dependency loading, not general default-host deployment.
The caller DLL itself is unchanged, and its SHA-256 is recorded.

Adjacent C# auditor/host sources use the argument conventions documented in the
[text-run receipt](../text-run-contracts-2026-10-22/README.md); types.txt records
this cohort. Build these harnesses outside repository imports. The optional
emitted caller DLL is always compiled against genuine WPF 10.0.13 references.

Automatic formatter placement, text raster/font foundations, desktop text-DPI
initialization, native Windows/macOS behavior and broad WPF binary compatibility
remain outstanding. These checks do not certify arbitrary WPF libraries or 100%
WPF parity. See the [contract documentation](../../text-embedded-object-contract.md).
