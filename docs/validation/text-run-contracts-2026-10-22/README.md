# Text run contract validation — 22 October 2026

TextRun and TextRunProperties now expose their canonical abstract classes,
protected construction, abstract getters, optional virtual properties and mutable
PixelsPerDip. The latter uses explicit accessors so compiler-generated accessor
attributes are not added. A narrow SST2323 suppression preserves TextRun's required
abstract-class API; an SST1420 suppression preserves the explicit accessor metadata.
See [behavior and pinned sources](../../text-run-contracts.md).

All 82 selected Linux net10.0 presentation cases pass with no failures/skips.
Eight new cases exercise application subclasses, retained buffer/property identity,
default optional values, virtual dispatch, oblivious annotations, explicit accessor
metadata and unrestricted pixel-scale storage, including NaN and infinity. Existing
drawing/state/mask/legacy-effect and retained-resource tests also pass. The product
and test build passes with zero warnings/errors. Raw logs/counts accompany this file.

The [before report](before-declared-surface.json) records both types absent and the
ordinary derived caller failing against RPF while compiling against WPF references.
The [after report](declared-surface.json) has no missing or extra declared rows for
either type, and that same caller compiles against both reference sets. This checks
declared accessible signatures, hierarchy/flags, parameter names/defaults and
explicit interfaces. Most attributes and recursive annotations remain outside the
comparison. No frozen inventory counts or complete-type certifications are changed.

## Unchanged WPF-reference library

The auditor emits the embedded ordinary caller against Microsoft's genuine
Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies. The separate C# BinaryCallerHost
loads that emitted DLL unchanged against the built RPF assemblies on Linux and
invokes its derived run, buffer and property getters. The
[runtime receipt](unchanged-binary-caller.json) passes and records identical expected
and actual PresentationCore assembly identities, including version and public key
token. It also verifies length, font family, pixel scale and optional defaults.
The DLL's SHA-256 accompanies the receipt. This is a scoped prebuilt-library proof,
not a guarantee for every WPF library or its dependency closure.

Copy the auditor sources and host sources into separate temporary directories
outside repository build imports. Build each project there. Auditor arguments are
framework reference directory, candidate assembly-path list, WPF reference-path
list, selected type-name list, and optionally an output DLL path. The optional DLL
always uses the WPF reference set. Run BinaryCallerHost with the absolute RPF test
output directory and that unchanged emitted DLL. Neither harness requires Windows.

TextFormatter layout, GlyphTypeface/GlyphRun foundations and full text rendering
remain separate work. These are real application-extensible data contracts; this
section does not implement an absent formatting engine. Native Windows/macOS
behavior and broader WPF binary compatibility are not certified by this Linux gate.

Subsequent source review confirmed that WPF's initial PixelsPerDip comes from
cached desktop DPI, whereas RPF currently uses a 96-DPI fallback. The default-value
test verifies that fallback on this machine; it does not certify high-DPI startup
equivalence. Native-scale initialization remains an explicit parity gap. The
unchanged-library proof assigns pixel scale explicitly and is unaffected by it.
