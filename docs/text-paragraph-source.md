# Paragraph, marker and text source contracts

RPF now provides TextParagraphProperties, TextMarkerProperties and TextSource with
the WPF 10.0.13 public/protected declarations and nullable-oblivious reference
annotations. Applications can derive these classes to supply runs, preceding text,
effect-index mappings, paragraph properties and marker sources. Callback inputs
and application results are not normalized or validated by these abstract contracts.

The paragraph defaults are AlwaysCollapsible=false, null paragraph decorations,
zero paragraph indentation, null explicit tabs and a default tab interval of four
times the current run-properties font rendering em size. All five remain virtual.
The tab calculation reads current properties on each call. Scoped SST2306
suppressions preserve the required null defaults; SST1420 suppressions preserve
explicit accessor metadata. Nullable warnings remain enabled.

TextSource.PixelsPerDip and TextRunProperties.PixelsPerDip capture the platform's
system-default display scale at construction. Their public setters retain caller
values, including zero, negative numbers, NaN and infinities. Applications remain
responsible for updating existing objects when their target display DPI changes.

The existing SDK desktop bootstrap now queries Rust's window-independent system
scale before installing text services. Linux uses the existing winit worker and
event loop: the primary monitor, or the first advertised monitor on Wayland.
Wayland has no single primary/system scale; this is RPF's default selection policy.
A transport preflight avoids spending winit's event-loop allowance on an absent
display. macOS uses a main-thread AppKit screen query; Windows resolves
GetDpiForSystem. The native query validates finite positive results and reports
unavailability separately. No display, missing/older native assets, or construction
before platform bootstrap uses scale 1. Future objects observe a later bootstrap;
already-created objects retain their values. The AppContext bridge is an internal
implementation detail, not an application configuration requirement. Assembly
signing/identities and SDK/settings-only migration are unchanged.

Pinned sources:
[TextParagraphProperties](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextParagraphProperties.cs),
[TextMarkerProperties](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextMarkerProperties.cs),
[TextSource](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextSource.cs).
The conditional hyphenation API is absent from the genuine public reference pack,
so this section does not expose extra public lexical types or a Hyphenator property.

See the [Linux validation receipt](validation/text-paragraph-source-2026-10-22/README.md).
This supplies extensible contracts and actual paragraph defaults, not a completed
TextFormatter engine. Shaping, line layout, native Windows/macOS execution,
pre-bootstrap display discovery and broader binary/platform parity remain open.
