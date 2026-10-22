# Paragraph/source contracts and native DPI — 22 October 2026

TextParagraphProperties, TextMarkerProperties and TextSource now match the genuine
WPF 10.0.13 declared-accessible signature cohort with no missing/extra rows. All
twelve declared top-level reference-annotation rows match. The ordinary derived
caller previously failed against RPF while compiling against WPF; it now compiles
against both. Most attributes, recursive/inherited annotations and full runtime
behavior remain outside these comparisons.

An unchanged DLL emitted against the genuine WPF references runs on Linux against
RPF in an isolated load context. Its application-defined paragraph, marker and
source exercise default properties, callbacks and pixel-scale storage. The host
checks the framework base type's PresentationCore identity against the unchanged
library's assembly reference. The caller has no direct WindowsBase reference;
this receipt does not claim to verify one. The emitted DLL hash is recorded.

All 220 selected presentation/geometry/drawing cases pass without failures/skips,
including nine new paragraph/source cases. Two managed native-platform tests and
three Rust tests also pass. Product assemblies compile successfully; final core
and platform test builds have zero warnings/errors. Initial logs retain the real
analyzer findings and subsequent corrections: required null collection defaults
use scoped SST2306 suppressions, explicit accessors use SST1420 suppressions, and
ordinary formatting/style issues are corrected. Nullable warnings remain enabled.

Eight isolated-process C# cases verify both text-source and run-property defaults:
non-default scale, late initialization, NaN, zero, negative, infinite, wrong-type
and unavailable data. Per-instance explicit setters continue to store caller
values. Separate isolated bootstrap probes verify graceful fallback with an actual
older native asset lacking the export, and a controlled missing-library loader.
These do not mutate the shared test-process defaults.

A release-native regression uses a private Xvfb server with Xft.dpi=144. The same
process first queries the absent display (-4), constructs an early source at scale
1, then queries the newly available display successfully and bootstraps again.
The native result and newly constructed source both report 1.5; the early source
retains 1. This proves real native non-default DPI and that the initial headless
query did not consume winit's event-loop allowance. The fixture server is stopped
after the check. Only this isolated fixture display is changed. Xvfb's nonfatal
keyboard-map warnings are retained in the fixture diagnostic log.

The rebuilt Linux native query reports an available scale of 1 without calling
application-window creation. A separate probe queries scale, then creates and
closes a native window, proving that early querying leaves the existing event loop
usable. An isolated process with display variables removed reports unavailable
(-4) and preserves the output sentinel. Linux startup preflights display transport
before winit consumes its single-loop allowance. The native tests also cover
invalid scales, null output, windowless querying and unchanged failure output.

The Linux release native asset is rebuilt and installed in the ignored local
native-artifact directory; the managed platform tests also pass against that
release payload. Generated native binaries are not included in the source commit.

Build/run the adjacent C# harnesses outside repository imports. The declaration
auditor accepts framework reference directory, candidate-path list, WPF-path list,
type-name list and optional output DLL; the nullable auditor accepts the first four
arguments. BinaryCallerHost accepts RPF output directory and emitted DLL.
The isolated DPI probe project points at this machine's Core project; adjust that
path when reproducing elsewhere. BootstrapProbe accepts dependency directory,
isolated platform-assembly directory, WPF-reference DLL and legacy/missing mode.
NativeSystemScaleProbe accepts a native library path and optional lifecycle flag.
LateDisplayProbe accepts the dependency directory, WPF-reference DLL and an unused
X display name; start its process with DISPLAY set to that name, Wayland variables
and WINIT_X11_SCALE_FACTOR unset. It manages its own Xvfb/xrdb fixture.

See [implementation, pinned sources and boundaries](../../text-paragraph-source.md).
The lexical/hyphenator public conditional API is absent from the pinned reference
pack and is not exposed. TextFormatter shaping/layout, arbitrary WPF binary
compatibility, pre-bootstrap display discovery and native Windows/macOS execution
remain outstanding. This is not 100% WPF or cross-platform certification.
